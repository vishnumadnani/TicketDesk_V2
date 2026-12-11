# System Design Document: TicketDesk 2.5 (Enterprise Edition)

## Document Metadata
- **Project Name:** TicketDesk 2.5 (Internal Extended Edition)
- **Architecture Pattern:** Modular Monolith (Layered MVC + CQRS-Lite / Hybrid ORM)
- **Primary Framework:** ASP.NET MVC 5, .NET Framework 4.8, OWIN
- **Database Engine:** Microsoft SQL Server 2012+ (`VgTD_LiveCopy`)
- **Key Paradigms:** Dual-DbContext (Domain + Identity), Static Event-Driven Dispatch, TVP-Optimized Stored Procedures (Dapper), Real-Time WebSockets (SignalR), Pluggable Search Indexers.

---

## 1. High-Level Architecture Overview

TicketDesk is designed as an on-premise, enterprise-grade issue tracking, workflow resolution, and employee management portal (including custom extensions like Leave Management, Holiday Calendar, and User Activity Tracking).

```mermaid
graph TB
    subgraph ClientLayer ["Client Presentation Tier (Browser)"]
        BrowserUI["Modern Web Browser<br/>(Bootstrap 3, jQuery, DataTables, Summernote)"]
        SignalRClient["SignalR WebSocket / SSE Client"]
    end

    subgraph SecurityPipeline ["OWIN HTTP Request & Security Pipeline"]
        OWIN["OWIN Pipeline<br/>(Cookie Authentication, External Logins)"]
        Filter["Action Filters<br/>([Authorize], [TdAuthorize], [VgAuthorization])"]
    end

    subgraph PresentationLayer ["Application & Presentation Layer (TicketDesk.Web.Client)"]
        MVC_Controllers["MVC Controllers<br/>(TicketCenter, Ticket, LeaveManagement, etc.)"]
        Hubs["SignalR Hubs<br/>(TicketNotificationHub)"]
        DI["IoC Container<br/>(SimpleInjector - WebRequestLifestyle & Hybrid)"]
    end

    subgraph DomainLayer ["Domain & Business Layer"]
        DomainContext["TdDomainContext (EF6)<br/>Domain Entity Management"]
        ActionManager["TicketActionManager<br/>State Machine & Event Triggers"]
        IdentityManager["TicketDeskUserManager & RoleManager<br/>(ASP.NET Identity 2.0)"]
        EventBus["In-Memory Domain Event Bus<br/>(TicketsCreated, TicketsChanged, NotificationsCreated)"]
    end

    subgraph QueryLayer ["High-Performance Read Tier (CQRS-Lite)"]
        DapperRepo["TicketManager / Direct Repositories<br/>(Dapper Execution)"]
    end

    subgraph SearchLayer ["Search & Background Services"]
        SearchManager["SearchManager<br/>(Azure Cognitive Search / Lucene.NET)"]
        PushEngine["PushNotificationEngine<br/>(HostingEnvironment.QueueBackgroundWorkItem)"]
    end

    subgraph DataTier ["Persistence Tier (SQL Server)"]
        SqlDb[(SQL Server 2012+<br/>VgTD_LiveCopy)]
        StoredProcs["Stored Procedures & TVPs<br/>(usp_GetTickets_V1, uspGetUserPermission, etc.)"]
    end

    %% Connections
    BrowserUI -->|HTTP POST/GET| OWIN
    SignalRClient <-->|Bi-directional WebSockets/Long Poll| Hubs
    OWIN --> Filter
    Filter --> MVC_Controllers
    MVC_Controllers --> DI
    MVC_Controllers --> DomainContext
    MVC_Controllers --> ActionManager
    MVC_Controllers --> DapperRepo
    MVC_Controllers --> IdentityManager

    ActionManager --> DomainContext
    DomainContext -->|On SaveChanges / Event Hooks| EventBus
    EventBus -->|Decoupled Dispatch| SearchManager
    EventBus -->|Decoupled Dispatch| PushEngine
    PushEngine --> Hubs

    DomainContext -->|EF6 LINQ / ORM| SqlDb
    IdentityManager -->|EF6 Identity| SqlDb
    DapperRepo -->|Dapper Query / TVPs| StoredProcs
    StoredProcs --> SqlDb
```

---

## 2. Component Structure & Assembly Dependencies

The solution is divided into cohesive, decoupled project assemblies separating Domain Logic, Infrastructure, Search, and Presentation:

```mermaid
graph TD
    Web["TicketDesk.Web.Client<br/>(ASP.NET MVC 5 App Root)"]
    Domain["TicketDesk.Domain<br/>(Entities, Contexts, Business Logic)"]
    Identity["TicketDesk.Web.Identity<br/>(Identity Context, User & Role Managers)"]
    SearchAzure["TicketDesk.Search.Azure<br/>(Azure Cognitive Search Provider)"]
    SearchLucene["TicketDesk.Search.Lucene<br/>(Local Lucene.NET Provider)"]
    SearchJob["TicketDesk.Search.Job<br/>(Command-line Indexing Utility)"]
    Localization["TicketDesk.Localization<br/>(Multi-language Resource Strings)"]

    Web --> Domain
    Web --> Identity
    Web --> SearchAzure
    Web --> SearchLucene
    Web --> Localization

    SearchAzure --> Domain
    SearchLucene --> Domain
    SearchJob --> Domain
    SearchJob --> SearchAzure
    SearchJob --> SearchLucene

    Identity --> Domain
```

### Module Responsibilities:
1. **TicketDesk.Domain**:
   - Houses entity definitions (`Ticket`, `TicketEvent`, `TicketSubscriber`, `LeaveApplication`, `LeaveApproval`, etc.).
   - Contains `TdDomainContext` (EF6 Code-First with migrations and custom SQL initialization).
   - Manages state machine mutations via `TicketActionManager`.
2. **TicketDesk.Web.Identity**:
   - Concrete implementation of ASP.NET Identity 2.0 with custom claims, permission features (`IdentityRoleFeature`), and user profiling (`TicketDeskUser`).
3. **TicketDesk.Search.***:
   - Abstraction allowing seamless runtime toggling between cloud search (Azure Search) and fully local disk-based search (Lucene.NET).
4. **TicketDesk.Web.Client**:
   - Web application entry point containing UI components, SimpleInjector composition root, SignalR hubs, and MVC controllers.

---

## 3. Core Data Flow & Sequence Diagrams

### 3.1 Ticket Creation & Async Event Dispatch

TicketDesk utilizes a hybrid synchronous persistence and asynchronous side-effect execution model. Writes are transactionally committed to SQL Server, followed by static domain events dispatched to background tasks for search indexing and real-time push notifications.

```mermaid
sequenceDiagram
    autonumber
    actor User as Client Browser
    participant TC as TicketController
    participant AM as TicketActionManager
    participant DB as TdDomainContext (EF6)
    participant EB as Domain Event Bus (Static)
    participant QW as HostingEnvironment.QueueBackgroundWorkItem
    participant SI as SearchManager (Azure/Lucene)
    participant HUB as TicketNotificationHub (SignalR)
    participant SQL as SQL Server Database

    User->>TC: POST /Ticket/New (TicketDTO + Attachments)
    TC->>AM: AddTicket(ticket, files, user)
    AM->>DB: Tickets.Add(ticket) & TicketEvents.Add(createdEvent)
    AM->>DB: SaveChanges()
    DB->>SQL: INSERT into Tickets, TicketEvents, TicketSubscribers
    SQL-->>DB: Success (Identity assigned)
    DB->>EB: Fire static event: TicketsCreated([ticket])
    
    par Async Search Indexing
        EB->>QW: QueueBackgroundWorkItem(UpdateIndex)
        QW->>SI: IndexTicket(ticket.TicketId)
    and Async Real-time Push Notification
        EB->>QW: QueueBackgroundWorkItem(PushNotification)
        QW->>HUB: Clients.Group("Subscribers").ticketUpdated(ticket.TicketId)
        HUB-->>User: WebSocket Broadcast Notification
    end

    TC-->>User: 302 Redirect to /Ticket/Index/{id}
```

---

### 3.2 High-Performance Ticket Center Query (CQRS-Lite / Dapper & TVP)

Instead of relying on heavy Entity Framework queries for filtering thousands of tickets across multiple columns and complex sort orders, TicketDesk implements a CQRS read-path using Dapper with SQL Server Table-Valued Parameters (`TVP`).

```mermaid
sequenceDiagram
    autonumber
    actor User as Client Browser
    participant TCC as TicketCenterController
    participant TM as TicketManager
    participant DAP as Dapper (Micro-ORM)
    participant SQL as SQL Server (usp_GetTickets_V1)

    User->>TCC: GET /TicketCenter/PageList (Filter/Sort params)
    TCC->>TM: GetTickets(pageIndex, pageSize, filters, sorts)
    TM->>TM: Construct DataTable for FilterColumnType & SortColumnType
    TM->>DAP: QueryMultipleAsync("usp_GetTickets_V1", CommandType.StoredProcedure)
    DAP->>SQL: EXEC usp_GetTickets_V1 @FilterColumns=TVP, @SortColumns=TVP
    Note over SQL: SQL executes indexed joins, role permissions,<br/>and pagination over CTE
    SQL-->>DAP: Multi-result (Tickets records + Total count)
    DAP-->>TM: Map to TicketCenterListViewModel
    TM-->>TCC: Return model
    TCC-->>User: Render partial view HTML / JSON
```

---

### 3.3 Dynamic Role & Feature Authorization Pipeline

In addition to standard ASP.NET Identity roles (`TdAdministrators`, `TdHelpDeskUsers`), the platform enforces granular feature-level access using a custom authorization attribute (`[VgAuthorization]`) verified via stored procedure:

```mermaid
sequenceDiagram
    autonumber
    actor User as Client Browser
    participant OWIN as OWIN Cookie Middleware
    participant Filter as [VgAuthorization] Filter
    participant SP as uspGetUserPermission (Stored Proc)
    participant Ctrl as Target Controller Action

    User->>OWIN: Request protected URL (/LeaveManagement/Approve)
    OWIN->>OWIN: Validate auth cookie, decrypt claims identity
    OWIN->>Filter: OnActionExecuting(filterContext)
    
    alt User is in "TdAdministrators"
        Filter->>Ctrl: Authorized (Superuser bypass)
    else Standard / Helpdesk User
        Filter->>SP: EXEC uspGetUserPermission @UserId, @Controller, @Action
        SP-->>Filter: Result: (IsAllowed = 1 or 0)
        alt IsAllowed == 1
            Filter->>Ctrl: Authorized -> Proceed with execution
            Ctrl-->>User: Return HTTP 200 View
        else IsAllowed == 0
            Filter-->>User: Redirect to /AccessDenied or 403 Forbidden
        end
    end
```

---

## 4. State Machines & Business Lifecycles

### 4.1 Ticket Resolution State Machine

Tickets progress through a state machine driven by role permissions and required actions:

```mermaid
stateDiagram-v2
    [*] --> Active: User Creates Ticket
    
    Active --> Resolved: Helpdesk/Staff resolves ticket
    Active --> Closed: User or Admin closes ticket directly
    
    Resolved --> Active: User rejects resolution (Reopen)
    Resolved --> Closed: User accepts resolution or auto-closes
    
    Closed --> Active: Admin/Staff reopens ticket
    
    note right of Active
        - Open for comments
        - Reassignable
        - Priority/Category editable
    end note

    note right of Resolved
        - Awaiting submitter confirmation
        - Resolution comments recorded
    end note

    note right of Closed
        - Read-only historical record
    end note
```

---

### 4.2 Leave Management State Machine (Custom Subsystem)

The Leave Management subsystem implements a multi-tier hierarchy approval workflow:

```mermaid
stateDiagram-v2
    [*] --> Pending: Employee submits leave request
    
    Pending --> HOD_Approved: Head of Department (HOD) approves
    Pending --> Rejected: HOD rejects request
    
    HOD_Approved --> Approved: Department Head / HR approves
    HOD_Approved --> Rejected: Department Head / HR rejects
    
    Approved --> Cancelled: Employee requests cancellation (prior to leave date)
    
    Rejected --> [*]
    Approved --> [*]
    Cancelled --> [*]
```

---

## 5. Database Architecture & Key Entity Relationships

The data model cleanly segregates application data into Core Ticketing, Identity & Security, System Master/Lookups, and Workflow Extensions:

```mermaid
erDiagram
    %% Core Ticketing
    Tickets ||--o{ TicketEvents : "has historical logs"
    Tickets ||--o{ TicketAttachments : "contains"
    Tickets ||--o{ TicketSubscribers : "notifies"
    Tickets ||--o{ TicketTags : "categorized by"

    Tickets {
        int TicketId PK
        string Title
        string Details
        string TicketType
        string Category
        string Priority
        string Owner
        string AssignedTo
        string TicketStatus
        datetime CreatedDate
        datetime LastUpdateDate
    }

    TicketEvents {
        int EventId PK
        int TicketId FK
        string Comment
        string EventType
        string EventBy
        datetime EventDate
    }

    TicketSubscribers {
        int TicketId FK
        string SubscriberId
    }

    %% Identity & Security
    AspNetUsers ||--o{ AspNetUserRoles : "belongs to"
    AspNetRoles ||--o{ AspNetUserRoles : "assigned"
    AspNetRoles ||--o{ IdentityRoleFeatures : "has permissions"

    AspNetUsers {
        string Id PK
        string UserName
        string Email
        string DisplayName
        bool IsDisabled
    }

    IdentityRoleFeatures {
        int FeatureId PK
        string RoleId FK
        string ControllerName
        string ActionName
        bool IsAllowed
    }

    %% Leave Management System
    AspNetUsers ||--o{ LeaveApplications : "submits"
    LeaveApplications ||--o{ LeaveApprovals : "undergoes"

    LeaveApplications {
        int LeaveId PK
        string UserId FK
        string LeaveType
        datetime StartDate
        datetime EndDate
        decimal TotalDays
        string Reason
        string Status
    }

    LeaveApprovals {
        int ApprovalId PK
        int LeaveId FK
        string ApprovedBy
        string ApprovalStage
        string Status
        datetime ActionDate
        string Comments
    }
```

---

## 6. Key Design Patterns & Engineering Practices

| Design Pattern | Implementation Location | Engineering Rationale |
| :--- | :--- | :--- |
| **Modular Monolith** | Entire Visual Studio Solution | Clean boundary separation across domain, identity, search, and UI while deploying as a unified, zero-latency unit. |
| **CQRS-Lite / Dual ORM** | `TdDomainContext` (EF6) for Writes<br/>`TicketManager` (Dapper) for Reads | Combines the strong consistency and lifecycle validation of EF6 for updates with the raw execution speed and TVP filtering capability of Dapper for complex grids. |
| **In-Memory Event Bus** | `TdDomainContext` Static Delegates (`TicketsCreated`, etc.) | Prevents transactional bottlenecks by decoupling non-essential side-effects (push notifications, search indexing) from the database commit path. |
| **Hybrid IoC Lifestyle** | SimpleInjector Container Root (`Startup.SimpleInjector.cs`) | Ensures single `DbContext` lifetime per web request (`WebRequestLifestyle`), while safely facilitating transient lifetimes for background work items (`ExecutionContextScope`). |
| **Pluggable Strategy** | `ISearchIndexManager` (`AzureSearch` vs `LuceneSearch`) | Allows deployment to pure cloud infrastructure (Azure Search) or isolated, on-premise air-gapped intranet servers (Lucene.NET) without code alterations. |
| **Role-Based Claim Decorator** | Custom `[VgAuthorization]` + `TicketDeskUserManager` | Adds an enterprise permission matrix over standard ASP.NET Identity 2.0 without modifying the core identity provider schema. |

---

## 7. Operational & Deployment Topology

### Deployment Architecture
- **Web Application**: Hosted on IIS 8.5+ with .NET CLR v4.0 Application Pool in Integrated Mode.
- **WebSocket Gateway**: Uses IIS WebSockets Module to facilitate real-time notifications via SignalR.
- **Database Server**: Dedicated Microsoft SQL Server cluster running `VgTD_LiveCopy` with Full-Text search and TVP support.
- **Search Engine**:
  - *Mode A (Local)*: File-system Lucene directory located in `App_Data/SearchIndex` with read/write locks managed by the ASP.NET worker process.
  - *Mode B (Cloud)*: Azure Cognitive Search endpoint over HTTPS REST.

---

## 8. Summary & Cross References
For comprehensive implementation details, individual controller listings, stored procedure signatures, and setup instructions, refer to:
- [TicketDesk Technical Documentation](file:///C:/Users/admin/.gemini/antigravity-ide/brain/6db25081-a183-4565-8836-236e5f5d00b8/TicketDesk_Technical_Documentation.md)
- [Project Exploration Notes](file:///C:/Users/admin/.gemini/antigravity-ide/brain/6db25081-a183-4565-8836-236e5f5d00b8/project_exploration.md)
