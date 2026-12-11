TicketDesk 2.5 — Complete Technical Documentation

## Table of Contents

1. [Project Overview](#1-project-overview)
2. [Technology Stack](#2-technology-stack)
3. [Solution & Project Structure](#3-solution--project-structure)
4. [Architecture](#4-architecture)
5. [Application Flow & Startup Pipeline](#5-application-flow--startup-pipeline)
6. [Database Structure](#6-database-structure)
7. [Important Tables](#7-important-tables)
8. [Stored Procedures](#8-stored-procedures)
9. [Controllers](#9-controllers)
10. [Models & ViewModels](#10-models--viewmodels)
11. [Services & Managers](#11-services--managers)
12. [Authentication & Authorization](#12-authentication--authorization)
13. [Configuration](#13-configuration)
14. [Important Business Rules](#14-important-business-rules)
15. [Dependencies & NuGet Packages](#15-dependencies--nuget-packages)
16. [Build & Deployment](#16-build--deployment)
17. [Environment Setup](#17-environment-setup)
18. [Common Errors & Troubleshooting](#18-common-errors--troubleshooting)
19. [Logging](#19-logging)
20. [Testing](#20-testing)
21. [Maintenance Notes](#21-maintenance-notes)
22. [Changelog & Recent Updates](#22-changelog--recent-updates)
23. [Screen Capture & Screen Video Recording Features](#23-screen-capture--screen-video-recording-features)

---

## 22. Changelog & Recent Updates

| Date | Author | Module / Files | Description (One-Liner) |
|---|---|---|---|
| 08-10-2026 | Vishnu | Ticket Activity, Quick Chat, Media Storage (`ticket-screen-capture.js`, `ticket-screen-record.js`, `FileController.cs`, `TicketActivityController.cs`, `VgAuthorization.cs`) | Implemented in-browser Screen Capture with rich annotation tools and Screen Video Recording with audio, MP4/WebM encoding, 5 Mbps bitrate, dedicated `ticketdesk-mediaAttachments` storage, and multi-user access permissions. |
| 01-10-2026 | Vishnu | Ticket Center (`TicketCenterController.cs`, `_TicketList.cshtml`) | Added Admin-only permanent ticket hard delete provision with SweetAlert confirmation and `dbo.sp_HardDeleteSingleTicket` stored procedure execution. |

---

## 1. Project Overview

**TicketDesk 2.5** is an enterprise-grade, web-based **Help Desk / Ticket Management System** running on ASP.NET MVC 5 and Entity Framework 6. It provides:

- **Ticket lifecycle management** — create, assign, resolve, close tickets with full audit history
- **Real-time push notifications** — via SignalR, triggered by ticket events
- **Full-text search** — pluggable Azure Search or Lucene.NET provider
- **Role-based access control** — four built-in roles with fine-grained feature permissions
- **Multilingual support** — localization for en-US and pt-BR
- **Custom Leave Management System** — employee leave apply/approve workflow with org hierarchy
- **Holiday Master** — holiday calendar management
- **Reports** — ticket reporting with Excel export
- **User Idle Tracking** — logs idle time and summarizes by user/day

**Production Database:** SQL Server at `10.100.22.28\localserver139`, Initial Catalog: `VgTD_LiveCopy`

---

## 2. Technology Stack

| Layer | Technology | Version |
|-------|-----------|---------|
| **Framework** | ASP.NET MVC 5 | 5.2.3 |
| **Runtime** | .NET Framework | 4.8 |
| **ORM** | Entity Framework | 6.x |
| **Micro-ORM** | Dapper | Used for stored procedure calls |
| **Real-time** | SignalR | via Microsoft.AspNet.SignalR |
| **Auth** | ASP.NET Identity | 2.x (OWIN-based) |
| **OWIN** | Microsoft.Owin | 3.1.0 |
| **IoC Container** | SimpleInjector | 4.0.8 |
| **Background Jobs** | `HostingEnvironment.QueueBackgroundWorkItem` | Built-in ASP.NET |
| **Search (Cloud)** | Azure Cognitive Search | Via `AzureIndexProvider` |
| **Search (Local)** | Lucene.NET | Via `LuceneIndexProvider` |
| **Telemetry** | Application Insights | Microsoft.ApplicationInsights |
| **Logging** | log4net | Rolling file appender |
| **Paging** | X.PagedList | 1.22.5 |
| **Excel Export** | ClosedXML | Used in TicketCenterController |
| **HTML Templating** | RazorEngine | 3.10 |
| **Email** | S22.Mail | Custom IMAP/SMTP library |
| **Rich Text Editor** | Summernote | Embedded in /Scripts |
| **File Upload** | Dropzone.js | Embedded in /Scripts |
| **UI Framework** | Bootstrap 3 + Font Awesome | /Content/ |
| **Client Validation** | jQuery Validate + Unobtrusive | |
| **Date Picker** | Bootstrap Datepicker | |
| **Dropdown** | Select2 | |
| **Markdown** | PageDown (Markdown.Converter) | |
| **OpenXML** | DocumentFormat.OpenXml | 2.16 |

---

## 3. Solution & Project Structure

**Solution file:** [`TicketDesk-2.5.sln`](file:///e:/SVN/TicketDesk/TicketDesk-2.5.sln)

```
e:\SVN\TicketDesk\
├── TicketDesk.Web.Client\          ← Main ASP.NET MVC 5 Web Application
├── TicketDesk.Web.Identity\        ← ASP.NET Identity (users, roles, auth)
├── TicketDesk.Domain\              ← Core business logic & EF DbContext
├── TicketDesk.Domain.Legacy\       ← Legacy migration support (TD 2.1.x → 2.5)
├── TicketDesk.PushNotifications\   ← Push notification engine & DB context
├── TicketDesk.PushNotifications.Job\ ← Background push delivery job
├── TicketDesk.Search\              ← Search abstraction interface
├── TicketDesk.Search.Common\       ← Shared search models & extensions
├── TicketDesk.Search.Azure\        ← Azure Cognitive Search provider
├── TicketDesk.Search.Lucene\       ← Lucene.NET search provider
├── TicketDesk.SearchMonitor.Job\   ← Background search index maintenance
├── TicketDesk.Localization\        ← Resource files (.resx) for i18n
├── TicketDesk.IO\                  ← File I/O helper utilities
└── S22.Mail\                       ← SMTP/IMAP mail library
```

### TicketDesk.Web.Client — Internal Structure

```
TicketDesk.Web.Client\
├── App_Start\              ← 13 startup partial classes
├── Controllers\            ← 25 MVC controllers
├── Views\                  ← 21 view folders + Shared/
├── Models\                 ← ViewModels and helper models
├── Infrastructure\         ← Filters, SignalR Hubs, Security providers
├── Scripts\                ← jQuery, Bootstrap, SignalR, custom JS
├── Content\                ← CSS, Bootstrap theme
├── Logs\                   ← log4net rolling file output (runtime)
└── Web.config              ← Main configuration
```

---

## 4. Architecture

### Overall Architecture Pattern
TicketDesk is a **Modular Monolith** using the **MVC pattern** with a **Service Layer** pattern via Manager classes.

```
Browser (HTML/CSS/JS)
        │
        ▼
ASP.NET MVC 5 Controllers (TicketDesk.Web.Client)
        │
        ├── TdDomainContext (EF6 DbContext) ──────► SQL Server (VgTD_LiveCopy)
        │   └── TicketActionManager
        │
        ├── TdIdentityContext (EF6 DbContext) ────► SQL Server (same DB, Identity tables)
        │   └── TicketDeskUserManager
        │   └── TicketDeskRoleManager
        │   └── TicketManager (Dapper + SPs)
        │
        ├── TdPushNotificationContext (EF6) ──────► SQL Server (push notification tables)
        │
        └── TdSearchContext ──────────────────────► Azure Search / Lucene.NET
```

### Key Design Decisions
1. **Two DbContexts**: `TdDomainContext` for business data; `TdIdentityContext` for identity (users/roles). Both point to the same SQL Server database.
2. **Static Domain Events**: `TdDomainContext` exposes static events (`TicketsChanged`, `TicketsCreated`, `NotificationsCreated`) to decouple search indexing and push notifications from business logic.
3. **Hybrid DI Lifestyle**: SimpleInjector is configured with a `hybridLifestyle` — scoped within web requests, transient on background threads.
4. **Security Provider**: `TicketDeskContextSecurityProvider` is injected into `TdDomainContext` to apply user-aware data filters and permissions.
5. **Dapper for Performance**: High-traffic ticket list queries use Dapper with stored procedures (TVPs for filtering/sorting) instead of EF LINQ to avoid N+1 issues.

---

## 5. Application Flow & Startup Pipeline

### Entry Point
[`Startup.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Startup.cs) — OWIN startup class (decorated with `[assembly: OwinStartup(typeof(Startup))]`)

### Startup Sequence
```
Configuration(IAppBuilder app)
 1. RegisterGlobalFilters()          ← Startup.Filters.cs
 2. RegisterStructureMap(app)        ← Startup.SimpleInjector.cs (DI container)
 3. ConfigureDatabase()              ← Startup.Database.cs → DatabaseConfig
 4. ConfigureSearch()                ← Startup.Search.cs (Azure or Lucene)
 5. ConfigureAuth(app, container)    ← Startup.Auth.cs (OWIN cookies)
 6. ConfigureSignalR(app)            ← Startup.SignalR.cs
 7. ConfigurePushNotifications()     ← Startup.PushNotifications.cs
 8. ConfigureApplicationInsights()   ← Startup.Insights.cs
 9. RegisterRoutes(routes)           ← Startup.Routes.cs
10. RegisterBundles(bundles)         ← Startup.Bundles.cs
```

### Database Initialization ([`DatabaseConfig.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/App_Start/DatabaseConfig.cs))
- Checks `ticketdesk:SetupEnabled` app setting
- Calls `EnsureLeaveSchema()` — creates `LeaveApplications` and `LeaveApprovals` tables if they don't exist using raw SQL (`IF OBJECT_ID ... IS NULL`)
- Detects legacy TD 2.0.2 databases and legacy ASP.NET Membership security

### Request Flow
```
HTTP Request
 → IIS / OWIN Pipeline
 → MVC Route Matching (attribute routes preferred)
 → [VgAuthorization] or [Authorize] filter
 → Controller Action
 → TdDomainContext (EF) or TicketManager (Dapper+SP)
 → View Rendering (Razor .cshtml)
 → Response
```

---

## 6. Database Structure

**Connection:** `data source=10.100.22.28\localserver139;Initial Catalog=VgTD_LiveCopy;user id=sa;password=Vg_@123;`

Two EF contexts map to the **same SQL Server database**:

| Context | Tables it manages |
|---------|-----------------|
| `TdDomainContext` | All business tables (Tickets, Projects, Events, Leave, Notifications, etc.) |
| `TdIdentityContext` | ASP.NET Identity tables (AspNetUsers, AspNetRoles, AspNetUserRoles, etc.) |
| `TdPushNotificationContext` | Push notification delivery tables |

### Schema Management
- **EF Migrations** are defined in `TicketDesk.Domain\Migrations\` and `TicketDesk.Web.Identity\Migrations\`
- The `LeaveApplications` and `LeaveApprovals` tables are **created via raw SQL** in `DatabaseConfig.EnsureLeaveSchema()` at startup (not via EF migrations)
- `Database.SetInitializer<TdDomainContext>(null)` is called on existing databases to skip replay of schema migrations

---

## 7. Important Tables

### Core Business Tables (TdDomainContext)

#### `Tickets`
**Primary table** — every support ticket in the system.

| Column | Type | Notes |
|--------|------|-------|
| `TicketId` | int (PK) | Auto-generated identity |
| `ProjectId` | int (FK → Projects) | Required |
| `TicketType` | nvarchar(50) | Required |
| `Category` | nvarchar(50) | Required |
| `Title` | nvarchar(500) | Required |
| `Details` | nvarchar(max) | Required, can be HTML |
| `IsHtml` | bit | Whether Details is HTML |
| `TagList` | nvarchar(100) | Comma-separated tags |
| `CreatedBy` | nvarchar(256) | User ID |
| `CreatedDate` | datetimeoffset | Computed on insert |
| `LastUpdateBy` | nvarchar(256) | |
| `LastUpdateDate` | datetimeoffset | |
| `CurrentStatus` | nvarchar(50) | See TicketStatus enum |
| `AssignedTo` | nvarchar(256) | User ID of assignee |
| `Owner` | nvarchar(256) | User ID of ticket owner |
| `Priority` | nvarchar(25) | Priority level |
| `DueDate` | datetimeoffset (nullable) | |
| `TargetDate` | datetimeoffset (nullable) | |
| `ReceivedDate` | datetimeoffset (nullable) | |
| `ResolutionDate` | datetimeoffset (nullable) | |
| `EstimatedDuration` | decimal (nullable) | |
| `ActualDuration` | decimal (nullable) | |
| `ReworkCount` | int (nullable) | |
| `ApprovedTask` | bit | Default false |
| `ApprovedDateTime` | datetimeoffset (nullable) | Added by Vishnu 28-07-2026 |
| `IsLive` | bit | Default false |
| `ModuleID` | int (nullable) | FK → MstModules |
| `ParentTicketId` | int (nullable) | Self-reference for sub-tickets |
| `RequiredBy` | nvarchar | Who requires the ticket |
| `TotalRecords` | int (NotMapped) | Used by Dapper SP results |

#### `TicketEvents`
**Audit trail** — one row per action taken on a ticket.

| Column | Type | Notes |
|--------|------|-------|
| `TicketId` | int (PK, part of composite) | FK → Tickets |
| `EventId` | int (PK, identity) | Auto-generated |
| `ForActivity` | int | TicketActivity enum value |
| `EventDescription` | nvarchar(500) | Human-readable description |
| `Comment` | nvarchar(max) | Optional comment, can be HTML |
| `IsHtml` | bit | |
| `Status` | nvarchar | Status at time of event |
| `EventBy` | nvarchar(256) | User ID who performed action |
| `EventDate` | datetimeoffset | Computed on insert |
| `Version` | timestamp | Concurrency token |

#### `TicketEventNotifications`
Notification records — one per subscriber per event.

| Column | Notes |
|--------|-------|
| `EventId` | FK → TicketEvents.EventId |
| `SubscriberId` | User ID |
| `IsNew` | Whether subscriber has seen it |
| `IsRead` | Whether subscriber has read it |

#### `TicketSubscribers`
Who is watching each ticket (receives notifications on changes).

#### `TicketTags`
Normalized tag storage per ticket.

#### `Projects`
| Column | Notes |
|--------|-------|
| `ProjectId` | PK |
| `ProjectName` | nvarchar(100), required |
| `ProjectDescription` | nvarchar(500) |
| `ProjectColor` | CSS color string |
| `DisplayOrder` | int for ordering |
| `Version` | timestamp |

#### `RoleCategoryProjectMapping`
Maps roles + categories to projects for permission scoping.

---

### Custom Extended Tables

#### `LeaveApplications`
Employee leave requests. **Created via raw SQL** in `DatabaseConfig.EnsureLeaveSchema()`.

| Column | Type | Notes |
|--------|------|-------|
| `id` | bigint (PK, identity) | |
| `employee_id` | nvarchar(100) | ASP.NET Identity User ID |
| `employee_name` | nvarchar(200) | |
| `department_id` | int (nullable) | |
| `leave_reason` | nvarchar(100) | |
| `from_date` | date | |
| `to_date` | date | |
| `total_days` | decimal(5,1) | (ToDate - FromDate).Days + 1 |
| `reason` | nvarchar(2000) | |
| `contact_during_leave` | nvarchar(200) | |
| `status` | nvarchar(50) | State machine: `Pending`, `HOD Approved`, `Approved`, `Rejected by HOD`, `Rejected by Head` |
| `createdOn` | datetime | |
| `updatedOn` | datetime (nullable) | |

#### `LeaveApprovals`
One row per approval action taken on a leave application.

| Column | Type | Notes |
|--------|------|-------|
| `id` | bigint (PK, identity) | |
| `leave_application_id` | bigint (FK → LeaveApplications.id, CASCADE DELETE) | |
| `approval_level` | varchar | Stored as string, parsed as int (1=Head, 2=HOD) |
| `approver_id` | nvarchar(450) | User ID |
| `approver_name` | nvarchar(200) | |
| `action` | nvarchar(20) | `"Approved"` or `"Rejected"` |
| `comments` | nvarchar(2000) | |
| `action_date` | datetime (nullable) | Null until acted upon |
| `created_at` | datetime | |

#### `Mst_Holiday`
Holiday master list (table name: `Mst_Holiday`).

| Column | Notes |
|--------|-------|
| `Id` | PK, identity |
| `HolidayDate` | datetime |
| `TypeName` | e.g., "National Holiday" |
| `Days` | decimal (typically 1.0 or 0.5) |
| `IsActive` | bit |
| `CreatedDate` | datetime (nullable) |

#### `tblNotification`
In-app notifications (separate from push notification system).

| Column | Notes |
|--------|-------|
| `NotificationID` | PK |
| `TicketID` | FK → Tickets |
| `UserID` | nvarchar(256) |
| `UserName` | nvarchar(100) |
| `NotiDescription` | nvarchar(max) |
| `NotificationDate` | datetime |
| `IsRead` | int (0 = unread, 1 = read) |

#### `TaskRuns`
Tracks timer/run sessions on tickets.

| Column | Notes |
|--------|-------|
| `Id` | PK |
| `TicketId` | FK → Tickets |
| `StartDateTime` | datetime |
| `StopDateTime` | datetime (nullable) |
| `Status` | nvarchar(50) |
| `StopRemark` | nvarchar(max) |
| `StartedBy` | nvarchar(128) — User ID |
| `StoppedBy` | nvarchar(128) — User ID (nullable) |
| `CreatedDate` | datetime |

#### `UserIdleLogs`
Tracks when users were idle.

| Column | Notes |
|--------|-------|
| `Id` | PK |
| `UserId` | nvarchar(128) |
| `IdleStartDate` | datetime |
| `IdleEndDate` | datetime |
| `IdleMinutes` | int |
| `LogDate` | date |
| `CreatedDate` | datetime |

#### `UserIdleSummaries`
Daily summary of idle time per user.

#### `Mst_Headers`
Module/menu header master (Added by Vishnu 13-08-2026).

#### `MstModules`
Module master list (Added by Sankar 05-08-2026).

---

### ASP.NET Identity Tables (TdIdentityContext)

| Table | Purpose |
|-------|---------|
| `AspNetUsers` | Users — extended with `DisplayName`, `HeadUserId`, `HodUserId`, `DesignationName` |
| `AspNetRoles` | Roles — extended with `DisplayName`, `Description` |
| `AspNetUserRoles` | User-role membership |
| `AspNetUserClaims` | User claims |
| `AspNetUserLogins` | External login providers |

#### Extended `AspNetUsers` Columns (custom additions)
| Column | Type | Notes |
|--------|------|-------|
| `DisplayName` | nvarchar(100) | Required — used throughout the UI |
| `HeadUserId` | nvarchar(128) | ID of the user's direct head (for leave approval) |
| `HodUserId` | nvarchar(128) | ID of the Head of Department |
| `DesignationName` | nvarchar(200) | Job title / designation |

---

## 8. Stored Procedures

All stored procedure calls are made via **Dapper** in [`TicketManager.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Identity/TicketManager.cs) and [`TicketDeskUserManager.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Identity/TicketDeskUserManager.cs).

### `usp_GetTickets_V1`
**Used by:** `TicketManager.GetTicketsAsync()`  
**Purpose:** Paginated, filtered, sorted ticket list for the Ticket Center  
**Parameters:**
- `@PageNumber` — int
- `@PageSize` — int
- `@UserId` — nvarchar
- `@FilterColumns` — TVP of type `dbo.FilterColumnType` (`ColumnName`, `Operator`, `ColumnValue`)
- `@SortColumns` — TVP of type `dbo.SortColumnType`
- `@ListName` — nvarchar — determines which list view to use (e.g., `unassigned`, `mytickets`, `livetickets`, `holdtickets`)

**Important:** The `unassigned` list name injects an `AssignedTo IS NULL` filter row automatically in the `GetFilterTable()` helper.

### `usp_GetExportTickets`
**Used by:** `TicketManager.GetExportTickets()`  
**Purpose:** Same as `usp_GetTickets_V1` but retrieves all records for Excel export (no server-side page limit)

### `usp_GetIsAllow`
**Used by:** `TicketManager.GetIsAllowAsync(ticketId, assignedTo, currentUserId)`  
**Purpose:** Returns 1/0 whether the current user is allowed to perform actions on a specific ticket  
**Parameters:** `@ticketId`, `@assignedTo`, `@currentUserId`

### `uspGetUserPermission`
**Used by:** `TicketDeskUserManager.GetMenuItems(userid, controller, action)`  
**Purpose:** Returns the list of menu items/permissions available to a user for a given controller+action  
**Parameters:** `@controller`, `@action`, `@userid`  
**Returns:** `IEnumerable<MenuItemViewModel>`

### Table-Valued Parameter Types
- `dbo.FilterColumnType` — columns: `ColumnName` (nvarchar), `Operator` (nvarchar), `ColumnValue` (nvarchar)
- `dbo.SortColumnType` — columns for sort direction and column name

---

## 9. Controllers

All controllers are in [`TicketDesk.Web.Client\Controllers\`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/).

### Ticket Management Controllers

#### [`TicketCenterController.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/TicketCenterController.cs) — `[RoutePrefix("tickets")]`
**Size:** 1054 lines, 50KB  
**Purpose:** Main ticket listing with filtering, sorting, pagination, and Excel export  
**Dependencies:** `TdDomainContext`, `TicketManager` (Dapper), `TicketDeskAccountManager`, log4net  
**Key Actions:**
- `GET /tickets/{listName?}/{page?}` → `Index()` — shows filtered/paged ticket list
- `POST /tickets/list-settings` — saves user's column filter preferences
- Excel export via ClosedXML
- `[VgAuthorization]` filter on all actions

#### [`TicketController.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/TicketController.cs) — `[RoutePrefix("ticket")]`
**Size:** 37KB  
**Purpose:** Create new tickets, view ticket details, manage sub-tickets  
**Key Actions:**
- `GET /ticket/{ticketId}` → view individual ticket
- `POST /ticket/new` → create ticket
- `POST /ticket/sub-ticket` → create sub-ticket (child ticket)
- `POST /ticket/approve-task` → mark task as approved

#### [`TicketActivityController.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/TicketActivityController.cs) — `[RoutePrefix("activity")]`
**Size:** 36KB  
**Purpose:** Handles all ticket state-change actions  
**Key Actions** (all POST returning partial views):
- `Assign`, `ReAssign`, `Pass`, `TakeOver`
- `Resolve`, `Close`, `ForceClose`, `ReOpen`, `GiveUp`
- `Hold`, `Live` (resume from hold)
- `AddComment`, `RequestMoreInfo`, `SupplyMoreInfo`, `CancelMoreInfo`
- `EditTicketInfo`, `ModifyAttachments`

---

### User & Role Administration Controllers

#### [`UserAdministrationController.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs) — `[RoutePrefix("admin")]`
**Size:** 609 lines, 27KB  
**Dependencies:** `TicketDeskUserManager`, `TicketDeskRoleManager`, `TdDomainContext`  
**Key Actions:**
- `GET /admin/users/{page?}` → `Index()` — paginated user list with roles
- `GET /admin/users/new` → new user form
- `POST /admin/users/new` → create user
- `GET /admin/users/edit/{userId}` → edit user
- `POST /admin/users/edit/{userId}` → update user + roles
- `POST /admin/users/delete/{userId}` → delete user
- `POST /admin/users/reset-password/{userId}` → resets to `DefaultResetPassword` from config
- Push notification settings management per user

#### [`RoleController.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/RoleController.cs) — `[RoutePrefix("role")]`
**Size:** 20KB  
**Key Actions:**
- List, create, edit, delete roles
- Manage role features/permissions (stored as `IdentityRoleFeature` records)

---

### Leave Management Controllers

#### [`LeaveManagementController.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/LeaveManagementController.cs) — `[RoutePrefix("leave")]`
**Size:** 1530 lines, 73KB — **the largest controller in the solution**  
**Dependencies:** `TdDomainContext`, `TdIdentityContext`, SignalR Hub  
**Key Actions:**
- `GET /leave/apply` → Apply for leave form
- `POST /leave/apply` → Submit leave application
- `GET /leave/my-leaves` → Employee's own leave history
- `GET /leave/team-leaves` → Head's view of team leaves
- `GET /leave/approve/{id}` → Approve/reject form
- `POST /leave/approve/{id}` → Submit approval decision
- `GET /leave/calendar` → Leave calendar view
- Resolves user hierarchy (Head → HOD) from `AspNetUsers.HeadUserId` / `HodUserId`

---

### Other Controllers

| Controller | Route Prefix | Purpose |
|-----------|-------------|---------|
| [`AccountController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/AccountController.cs) | `/account` | Login, logout, lockout |
| [`UserController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/UserController.cs) | `/user` | User profile, sign-in page |
| [`HomeController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/HomeController.cs) | `/` | Landing page (if enabled) |
| [`HolidayMasterController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/HolidayMasterController.cs) | — | Holiday CRUD (17KB) |
| [`NotificationController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/NotificationController.cs) | `/notification` | In-app notification list and mark-read (15KB) |
| [`ReportsController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/ReportsController.cs) | `/reports` | Ticket reports with filters (12KB) |
| [`ModulesController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/ModulesController.cs) | `/modules` | Module configuration (10KB) |
| [`SearchController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/SearchController.cs) | `/search` | Full-text search (9KB) |
| [`FileController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/FileController.cs) | `/file` | Attachment upload/download (5KB) |
| [`FirstRunSetupController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/FirstRunSetupController.cs) | `/setup` | First-run wizard (11KB) |
| [`ProjectSettingsController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/ProjectSettingsController.cs) | `/project` | Project settings |
| [`ApplicationSettingsController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/ApplicationSettingsController.cs) | `/appsettings` | Global app settings |
| [`PushNotificationSettingsController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/PushNotificationSettingsController.cs) | `/push` | Push notification config |
| [`NavigationController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/NavigationController.cs) | `/nav` | Navigation menu data (AJAX) |
| [`AutoCompleteController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/AutoCompleteController.cs) | — | AJAX autocomplete endpoints |
| [`DataManagementController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/DataManagementController.cs) | — | Demo data management |
| [`EmailTestController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/EmailTestController.cs) | — | Email configuration test |
| [`PlatformController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/PlatformController.cs) | — | Platform/system info |
| [`SearchManagerController`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/Controllers/SearchManagerController.cs) | — | Search index management |

---

## 10. Models & ViewModels

### Domain Models (`TicketDesk.Domain\Model\`)

| Model | File | Key Fields |
|-------|------|-----------|
| `Ticket` | `Ticket.cs` (642 lines) | TicketId, ProjectId, Title, Details, CurrentStatus, AssignedTo, Owner, DueDate, TargetDate, ApprovedTask, IsLive, ModuleID, ParentTicketId |
| `TicketEvent` | `TicketEvent.cs` | TicketId+EventId (composite PK), ForActivity, EventDescription, Comment, EventBy, EventDate |
| `TicketActivity` | `TicketActivity.cs` | Flags enum — 20 values from AddComment=1 to Hold=1<<20 |
| `TicketStatus` | `TicketStatus.cs` | Enum of ticket states |
| `TicketSubscriber` | `TicketSubscriber.cs` | TicketId, SubscriberId |
| `TicketTag` | `TicketTag.cs` | TicketId, TagName |
| `TicketEventNotification` | `TicketEventNotification.cs` | EventId, SubscriberId, IsNew, IsRead |
| `Project` | `Project.cs` | ProjectId, ProjectName, ProjectColor, DisplayOrder |
| `LeaveApplication` | `LeaveApplication.cs` | Id, EmployeeId, FromDate, ToDate, TotalDays, Status (state machine) |
| `LeaveApproval` | `LeaveApproval.cs` | Id, LeaveApplicationId, ApprovalLevel, ApproverId, Action, ActionDate |
| `Mst_Holiday` | `Mst_Holiday.cs` | Id, HolidayDate, TypeName, Days, IsActive |
| `Notification` | `Notification.cs` | NotificationID, TicketID, UserID, NotiDescription, IsRead |
| `TaskRun` | `TaskRun.cs` | Id, TicketId, StartDateTime, StopDateTime, Status, StartedBy |
| `UserIdleLog` | `UserIdleLog.cs` | Id, UserId, IdleStartDate, IdleEndDate, IdleMinutes, LogDate |
| `RoleCategoryProjectMapping` | `RoleCategoryProjectMapping.cs` | Role-category-project permission mapping |
| `ApplicationSetting` | via `ApplicaitonSettingsModel\` | JSON-serialized settings (ListSettings, Permissions, Security, Client) |
| `UserSetting` | via `UserSettingsModel\` | Per-user JSON-serialized list preferences |

### Identity Models (`TicketDesk.Web.Identity\Model\`)

| Model | Notes |
|-------|-------|
| `TicketDeskUser` | Extends `IdentityUser` — adds `DisplayName`, `HeadUserId`, `HodUserId`, `DesignationName` |
| `TicketDeskRole` | Extends `IdentityRole` — adds `DisplayName`, `Description` |
| `IdentityFeature` | Feature definition for role-based permissions |
| `IdentityRoleFeature` | Maps features to roles |
| `MenuItemViewModel` | Returned by `uspGetUserPermission` SP |
| `UserDisplayInfoCache` | Cache layer over user display names |

### ViewModels (`TicketDesk.Web.Client\Models\`)

| ViewModel | File | Purpose |
|-----------|------|---------|
| `TicketCenterListViewModel` | `TicketCenterListViewModel.cs` (22KB) | Paged ticket list with filter/sort state |
| `FilterBarViewModel` | `FilterBarViewModel.cs` (14KB) | Filter bar state for ticket center |
| `UserViewModel` | `UserViewModel.cs` | User create/edit form |
| `AccountViewModel` | `AccountViewModel.cs` | Login, register forms |
| `LeaveApplicationsViewModel` | `LeaveApplicationsViewModel.cs` | Leave application list |
| `LeaveApprovalViewModels` | `LeaveApprovalViewModels.cs` | Leave approval form |
| `RoleViewModel` | `RoleViewModel.cs` | Role display |
| `RoleFeatureViewModel` | `RoleFeatureViewModel.cs` | Feature assignment to role |
| `SystemInfoViewModel` | `SystemInfoViewModel.cs` (8KB) | System/platform info page |
| `TagMultiSelectModel` | `TagMultiSelectModel.cs` | Tag picker |
| `FilterMultiSelectModel` | `FilterMultiSelectModel.cs` | Multi-select filter widget |

---

## 11. Services & Managers

### `TdDomainContext` ([`TicketDesk.Domain\TdDomainContext.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Domain/TdDomainContext.cs))
**The main EF6 DbContext.** 481 lines.  
- Constructor requires a `TdDomainSecurityProviderBase` (provides current user context)  
- Exposes `TicketActions` (`TicketActionManager`) for business logic  
- Raises static events: `TicketsChanged`, `TicketsCreated`, `NotificationsCreated`
- `ApplicationSettings` and `UserSettings` DbSets are **internal** — accessed via `TicketDeskSettings` and `UserSettingsManager` properties
- JSON-serialized complex types: `UserTicketListSettingsCollection`, `ApplicationSelectListSetting`, `ApplicationPermissionsSetting`, `ApplicationSecuritySetting`, `ClientSetting`
- Self-referencing relationship: `Ticket.ParentTicket` / `Ticket.ChildTickets`

### `TicketActionManager` ([`TicketDesk.Domain\TicketActionManager.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Domain/TicketActionManager.cs))
**Business logic engine** for ticket state transitions. 23KB.  
- Validates which activities are allowed for current user + ticket state
- Executes state changes and creates `TicketEvent` records
- Sends notifications to subscribers

### `TicketManager` ([`TicketDesk.Web.Identity\TicketManager.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Identity/TicketManager.cs))
**Dapper-based query service** for high-performance ticket listing. 392 lines.  
- `GetTicketsAsync()` → calls `usp_GetTickets_V1` with TVP filters
- `GetExportTickets()` → calls `usp_GetExportTickets` for Excel export
- `GetIsAllowAsync()` → calls `usp_GetIsAllow` to check permissions
- Uses `DataTable` / `AsTableValuedParameter()` to pass filter/sort TVPs

### `TicketDeskUserManager` ([`TicketDesk.Web.Identity\TicketDeskUserManager.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Identity/TicketDeskUserManager.cs))
Extends `UserManager<TicketDeskUser>`. 186 lines.  
- Password: min length 5, no complexity requirements
- Lockout: enabled by default, 5 failed attempts = 5 minute lockout
- `IsTdAdministrator()`, `IsTdHelpDeskUser()`, `IsTdInternalUser()`, `IsTdPendingUser()` — synchronous role checks using EF context (avoids async deadlock)
- `UpdateUserAsync()` — handles role add/remove atomically
- `GetMenuItems()` — calls `uspGetUserPermission` SP via Dapper

### `TicketDeskRoleManager` ([`TicketDesk.Web.Identity\TicketDeskRoleManager.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Identity/TicketDeskRoleManager.cs))
Extends `RoleManager<TicketDeskRole>`. 170 lines.  
- `EnsureDefaultRolesExist()` — creates the 4 default roles if missing
- Default roles: `TdAdministrators`, `TdHelpDeskUsers`, `TdInternalUsers`, `TdPendingUsers`
- Helper methods: `GetTdInternalUsers()`, `GetTdHelpDeskUsers()`, etc.

### `TicketDeskAccountManager`
Checks feature-level permissions. Used in `TicketCenterController` for permission gating.

### `UserSettingsManager`
Manages per-user JSON-serialized list settings (items per page, column filters, sort order).

### Push Notification System ([`Startup.PushNotifications.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/App_Start/Startup.PushNotifications.cs))
22KB. Registers a handler on `TdDomainContext.NotificationsCreated`:
1. Loads full notification data from DB
2. Builds an alert title + clean text (strips HTML)
3. Writes to `tblNotification` table
4. Pushes via **SignalR** `TicketNotificationHub` to specific user connections
5. Special titles for Close, ForceClose, Resolve, Assign, ReAssign, ReOpen events

---

## 12. Authentication & Authorization

### Authentication Mechanism
**OWIN Cookie Authentication** (configured in [`Startup.Auth.cs`](file:///e:/SVN/TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Auth.cs)):
- Cookie type: `DefaultAuthenticationTypes.ApplicationCookie`
- Login path: `/user/sign-in`
- Security stamp validated every **30 minutes** (`validateInterval: TimeSpan.FromMinutes(30)`)
- On validation: regenerates identity via `GenerateUserIdentityAsync()` which adds `ClaimTypes.GivenName` = `DisplayName`

### Authorization Filters
Two authorization mechanisms are in use:

| Filter | Behavior |
|--------|---------|
| `[Authorize]` | Standard ASP.NET MVC — blocks anonymous, redirects to login |
| `[VgAuthorization]` | Custom filter — permission-based access check via `uspGetUserPermission` SP |
| `[TdAuthorize(Roles = "...")]` | Role-based (currently commented out in TicketCenterController) |

### Roles
Four built-in roles (created via `TicketDeskRoleManager.EnsureDefaultRolesExist()`):

| Role | Description |
|------|-------------|
| `TdAdministrators` | Full access — administrators |
| `TdHelpDeskUsers` | Help desk staff — can work all tickets |
| `TdInternalUsers` | Internal employees — can create/view tickets |
| `TdPendingUsers` | Newly registered users awaiting approval |

### Role Hierarchy
`TdAdministrators` ⊃ `TdHelpDeskUsers` ⊃ `TdInternalUsers`  
(Each higher role includes the permissions of lower roles in UserManager checks)

### Feature-Level Permissions
`IdentityRoleFeature` records map controller/action pairs to roles, enforced by `[VgAuthorization]` and `TicketDeskAccountManager.HasPermission()`.

### 404 & AntiForgery Handling
The OWIN middleware in `Startup.Auth.cs` handles:
- HTTP 404 → redirects to `/Error/NotFound`
- `HttpAntiForgeryException` → returns HTTP 400 with "Session Expired" message

---

## 13. Configuration

### `Web.config` Key Settings

#### Connection Strings
```xml
<add name="TicketDesk" 
     connectionString="data source=10.100.22.28\localserver139;
                       Initial Catalog=VgTD_LiveCopy;
                       user id=sa;password=Vg_@123;" 
     providerName="System.Data.SqlClient" />
```
> ⚠️ **Hardcoded credentials** — `sa` user with plain-text password in connection string

#### App Settings
| Key | Current Value | Description |
|-----|--------------|-------------|
| `ticketdesk:SetupEnabled` | `true` | Allows first-run wizard; disable after setup |
| `ticketdesk:DemoModeEnabled` | `false` | Creates demo data if `true`; disables push notifications |
| `ticketdesk:ResetDemoDataOnStartup` | `false` | Wipes and recreates demo data on every restart |
| `ticketdesk:RegisterEnabled` | `false` | Enables user self-registration |
| `ticketdesk:HomeEnabled` | `false` | Shows home page; if false, Ticket Center is default |
| `DefaultResetPassword` | `12345@` | Password used when admin resets a user's password |

#### Security Headers
```xml
<add name="X-Frame-Options" value="DENY" />
<add name="X-XSS-Protection" value="1; mode=block" />
<add name="X-Content-Type-Options" value="nosniff" />
```

#### HTTP Runtime
- Max request length: `2097151` KB (2GB — for file uploads)
- Execution timeout: `3600` seconds (1 hour)
- Request validation mode: `2.0` (looser)
- Target framework: `.NET 4.8`

### Logging (log4net)
```xml
<file value="Logs/Error.log" />
<rollingStyle value="Size" />
<maximumFileSize value="10MB" />
<maxSizeRollBackups value="5" />
```
Log files: `E:\SVN\TicketDesk\TicketDesk.Web.Client\Logs\Error.log`

---

## 14. Important Business Rules

### Ticket Rules
1. **ProjectId is required** — every ticket must belong to a project
2. **Self-referencing sub-tickets** — `ParentTicketId` creates parent-child relationships; cascade delete is **disabled**
3. **Approved Task flow** — `ApprovedTask=false` by default; must be set via `ApproveTask` activity
4. **IsLive flag** — separate from ticket status; set via `Live` activity (resume from Hold)
5. **ReworkCount** — tracks how many times a ticket has been reopened/reworked
6. **Due date calculation** — `RemaningDays` (NotMapped) = `DueDate - TargetDate` (or today)
7. **Date formats** — stored as `DateTimeOffset`; displayed as `dd/MM/yyyy hh:mm tt`

### Leave Application State Machine
```
[Pending]
    ├── Head Approves → [HOD Approved]
    │       └── HOD Approves → [Approved]
    │       └── HOD Rejects → [Rejected by HOD]
    └── Head Rejects → [Rejected by Head]
```
- `LeaveApproval.ApprovalLevel = 1` = Head action
- `LeaveApproval.ApprovalLevel = 2` = HOD action
- `TotalDays = (ToDate - FromDate).Days + 1` (inclusive)
- `DepartmentName` is `[NotMapped]` — resolved in-memory from Identity context

### User Hierarchy (Leave)
- `AspNetUsers.HeadUserId` → direct reporting manager
- `AspNetUsers.HodUserId` → Head of Department (second approval level)
- `LeaveManagementController` uses `UserHierarchyProfile` inner class to resolve these

### Push Notifications
- Triggered by `TdDomainContext.NotificationsCreated` static event
- Always writes to `tblNotification` for in-app notification center
- SignalR push fires per subscriber; each notification is sent to the specific user's connection
- Push is **disabled in demo mode** (`ticketdesk:DemoModeEnabled = true`)

### Search Indexing
- Triggered by `TdDomainContext.TicketsChanged` static event
- Runs asynchronously via `HostingEnvironment.QueueBackgroundWorkItem`
- Provider selection: **Azure Search** if configured → **Lucene.NET** as fallback

### Password Policy
- Minimum length: **5 characters**
- No complexity requirements (no uppercase, digit, or special character required)
- Default reset password: `12345@` (from `DefaultResetPassword` app setting)

### Role Checks (Synchronous)
`IsTdHelpDeskUser`, `IsTdAdministrator` etc. query the `TdIdentityContext` directly (not async) to avoid EF concurrent operation exceptions.

---

## 15. Dependencies & NuGet Packages

### Key Packages (from `packages.config` and `Web.config` binding redirects)

| Package | Purpose |
|---------|---------|
| `Microsoft.AspNet.Mvc` 5.2.3 | MVC framework |
| `Microsoft.AspNet.Identity.Core` 2.x | Identity base |
| `Microsoft.AspNet.Identity.EntityFramework` 2.x | EF Identity store |
| `Microsoft.AspNet.Identity.Owin` 2.x | OWIN integration |
| `Microsoft.Owin.Security.Cookies` 3.1.0 | Cookie auth |
| `EntityFramework` 6.x | ORM |
| `Dapper` | Micro-ORM for SP calls |
| `SimpleInjector` 4.0.8 | IoC container |
| `SimpleInjector.Integration.Web.Mvc` | MVC integration |
| `Microsoft.AspNet.SignalR` | Real-time WebSockets |
| `X.PagedList` 1.22.5 | Pagination |
| `ClosedXML` | Excel export |
| `log4net` | File logging |
| `RazorEngine` 3.10 | Email templating |
| `Microsoft.ApplicationInsights` 0.17.0 | Telemetry |
| `Newtonsoft.Json` 9.0.0 | JSON serialization |
| `DocumentFormat.OpenXml` 2.16 | OpenXML processing |
| `AngleSharp` 1.7.1 | HTML parsing |
| `TicketDesk.Search.Azure` | Azure Cognitive Search |
| `TicketDesk.Search.Lucene` | Lucene.NET local search |

---

## 16. Build & Deployment

### Build
1. Open `E:\SVN\TicketDesk\TicketDesk-2.5.sln` in Visual Studio
2. Restore NuGet packages (auto-restore or `nuget restore`)
3. Build solution — target is `.NET 4.8`
4. In Debug mode: JS/CSS bundles are **not** minified (`BundleTable.EnableOptimizations = false`)
5. In Release mode: bundles are minified

### Database Deployment
1. Ensure SQL Server is accessible at `10.100.22.28\localserver139`
2. EF Migrations run automatically on first request if `ticketdesk:SetupEnabled = true`
3. `EnsureLeaveSchema()` runs on every startup and creates Leave tables if missing
4. For production upgrades: use Visual Studio's **Publish** or run EF migrations manually

### Publish Scripts
Located in [`PublishScripts\`](file:///e:/SVN/TicketDesk/PublishScripts/) — Azure deployment scripts.

### IIS Deployment
1. Publish web application to IIS folder
2. Set Application Pool: `.NET 4.8`, Integrated Pipeline
3. Ensure `Logs\` folder exists and IIS app pool user has write access
4. Disable setup: set `ticketdesk:SetupEnabled = false` in `Web.config` (or `Web.Release.config`)

---

## 17. Environment Setup

### Prerequisites
- Visual Studio 2019/2022 with ASP.NET workload
- .NET Framework 4.8
- SQL Server (2014+) — current target: `10.100.22.28\localserver139`
- IIS or IIS Express for local development

### Local Development Setup
1. Clone/checkout from SVN at `E:\SVN\TicketDesk`
2. Open solution `TicketDesk-2.5.sln`
3. Update `Web.config` connection string to your local SQL Server instance (see commented examples in Web.config)
4. Set `ticketdesk:SetupEnabled = true` for first run
5. Run the project — the setup wizard will guide database initialization
6. After setup, set `ticketdesk:SetupEnabled = false`

### Local Database Options (from Web.config comments)
```xml
<!-- LocalDB -->
<add name="TicketDesk" connectionString="data source=(LocalDb)\MSSQLLocalDB;
     Integrated Security=SSPI;AttachDBFilename=|DataDirectory|TicketDesk.mdf" 
     providerName="System.Data.SqlClient" />

<!-- Network SQL Server (original) -->
<add name="TicketDesk" connectionString="data source=10.100.22.28\localserver139;
     Initial Catalog=VgTicketDesk;user id=sa;password=Vg_@123;" 
     providerName="System.Data.SqlClient" />

<!-- Live Copy (current active) -->
<add name="TicketDesk" connectionString="data source=10.100.22.28\localserver139;
     Initial Catalog=VgTD_LiveCopy;user id=sa;password=Vg_@123;" 
     providerName="System.Data.SqlClient" />
```

---

## 18. Common Errors & Troubleshooting

### 1. `fatal: not a git repository` (when using git CLI)
Git is installed at `C:\Program Files\Git\cmd\git.exe` — not in system PATH. Use the full path or add to PATH.

### 2. `Session Expired` on Form Submission (HTTP 400)
Caused by `HttpAntiForgeryException`. The OWIN middleware in `Startup.Auth.cs` returns a 400 response. Occurs when the user's session cookie expires while the page is open. **Fix:** Refresh the page and re-submit.

### 3. `repository not found` on `git push`
Push to `vishnumadnani/TicketDeskBackUp` fails because of credential mismatch. The machine has `vishnumadnanidevin-ctrl` stored in Windows Credential Manager. Use a Personal Access Token in the URL: `https://TOKEN@github.com/vishnumadnani/...`

### 4. Ticket list not loading / SP error
The ticket center relies on `usp_GetTickets_V1` and TVP types `dbo.FilterColumnType` / `dbo.SortColumnType`. If these are missing from the database, the ticket list will fail. **Fix:** Ensure these SP and TVP types exist in `VgTD_LiveCopy`.

### 5. Push notifications not appearing
Check: (a) `ticketdesk:DemoModeEnabled` is `false`, (b) database has push notification tables, (c) SignalR connection is established (check browser console for WebSocket errors).

### 6. Leave tables missing / schema error
On startup, `DatabaseConfig.EnsureLeaveSchema()` runs `IF OBJECT_ID ... IS NULL CREATE TABLE` for `LeaveApplications` and `LeaveApprovals`. If the `sa` login lacks DDL permissions, this will fail silently. **Fix:** Ensure the SQL user has `CREATE TABLE` permissions.

### 7. `Could not find files` for git
Git (`git.exe`) is not on the system PATH. Commands must use the full path: `& "C:\Program Files\Git\cmd\git.exe" ...`

### 8. Search not working
If Azure Search is not configured (`AzureIndexProvider.IsConfigured = false`), the system falls back to Lucene.NET. Lucene index files are stored locally. If the index is corrupt, delete and re-run `TdSearchContext.Current.IndexManager.RunIndexMaintenanceAsync()`.

### 9. User can't log in after password change
Security stamp is re-validated every 30 minutes. If a user's password or roles changed, existing sessions will be forced to re-authenticate within 30 minutes.

### 10. `usp_GetIsAllow` returns 0 unexpectedly
Check that the `AssignedTo` value passed matches exactly (case-sensitive GUID string). The SP checks ticket assignment and current user ID for permission.

---

## 19. Logging

**Framework:** log4net  
**Configuration:** `Web.config` `<log4net>` section  
**Appender:** `RollingFileAppender`  
**Log File:** `E:\SVN\TicketDesk\TicketDesk.Web.Client\Logs\Error.log`  
**Rotation:** By size, max 10MB per file, 5 backup files  
**Pattern:** `%date %-5level %logger - %message%newline`

### Usage in Code
```csharp
// TicketCenterController.cs, TicketManager.cs
private static readonly ILog log = LogManager.GetLogger("ErrorAppender");
log.Info("Ticket manager || GetTicketsAsync || storeProcedureName || usp_GetTickets_V1 || Parameters || " + cmdparameters);
log.Error(ex);
```

**Log Level:** ALL (all log levels captured)  
**Note:** Application Insights is also configured but the instrumentation key is commented out in `Web.config` (would need to be set for AI telemetry to flow).

---

## 20. Testing

> **Note:** No automated test projects were found in the solution. All testing appears to be manual / ad-hoc.

### Manual Testing Approach
- Demo mode: set `ticketdesk:DemoModeEnabled = true` and `ticketdesk:ResetDemoDataOnStartup = true` to get a clean demo dataset on each restart
- Email testing: `EmailTestController` provides a test endpoint for email configuration
- First-run setup: `ticketdesk:SetupEnabled = true` triggers the setup wizard

### Areas for Future Automated Testing
- `TicketActionManager` business logic (pure C# — easily unit testable)
- `TicketManager` stored procedure integration tests
- Leave approval state machine transitions
- SignalR push notification flow
- Role permission matrix

---

## 21. Maintenance Notes

### Database
- **`sa` credentials** are hardcoded in `Web.config`. Rotate these using `Web.Release.config` transforms for production.
- **`LeaveApplications` schema** is managed by raw SQL in `DatabaseConfig.EnsureLeaveSchema()` — not tracked in EF migrations. Any column additions must be done manually in both the SQL and the `LeaveApplication.cs` model.
- **TODO in TdDomainContext:** Static events (`TicketsChanged`, `NotificationsCreated`) should eventually be replaced with a proper pub/sub or service bus mechanism.
- **TODO in TdDomainContext:** `TicketDeskSettings` should be cached (fetched from DB on every access currently).

### Custom Additions (Track These Carefully)
| Addition | Added By | Date | Notes |
|----------|----------|------|-------|
| `ApprovedDateTime` field on Ticket | Vishnu | 28-07-2026 | |
| `Mst_Header` DbSet | Vishnu | 13-08-2026 | |
| `MstModules` DbSet | Sankar | 05-08-2026 | |
| `GetExportTickets` method on TicketManager | Vishnu | 05-08-2026 | |
| `HeadUserId`, `HodUserId`, `DesignationName` on TicketDeskUser | Custom | — | Leave hierarchy |
| Leave Management module (entire) | Custom | — | LeaveManagementController (73KB) |
| Screen Capture & Annotation | Vishnu | 07-10-2026 | Canvas-based screenshot, shapes, text, arrows, blur, crop, auto-upload |
| Screen Video Recording | Vishnu | 08-10-2026 | In-browser screen + mic recorder, MP4/WebM, 5 Mbps bitrate, Windows Media Player support |
| Media Storage & Endpoints (`ticketdesk-mediaAttachments`) | Vishnu | 08-10-2026 | UploadMedia, GetMediaFile, DeleteMedia with [AllowAnonymous] and VgAuthorization bypass |
| Holiday Master module | Custom | — | HolidayMasterController |

### Known TODOs (from source code comments)
1. `TdDomainContext`: Replace static events with service bus / formal pub/sub
2. `TdDomainContext`: Cache `TicketDeskSettings` (currently read from DB every access)
3. `TdDomainContext`: Remove or internalize parameterless constructor via `IDbContextFactory`
4. `Startup.Search.cs`: Refactor search provider selection to use app settings when plugin model is implemented
5. `DatabaseConfig.cs`: Demo data search indexing code is duplicated in `FirstRunSetupController`

### Security Concerns
1. **SA password in connection string** — should use Windows Authentication or a least-privilege SQL user
2. **`DefaultResetPassword = 12345@`** — weak default; admins should change immediately after reset
3. **`customErrors mode="Off"`** — exposes error details in production; should be `RemoteOnly` or `On`

### Search Index Maintenance
The search index runs background maintenance via `TdSearchContext.Current.IndexManager.RunIndexMaintenanceAsync()` on startup. For Azure Search, ensure the service is running and API keys are set in app settings.

### SVN + Git Dual Versioning
The project is tracked in both SVN (`.svn/` folder present) and Git (`.git/` initialized). The `.gitignore` excludes `.svn/` but both version control systems are active. Ensure commits happen in both to keep history consistent.

---

## 23. Screen Capture & Screen Video Recording Features

### Overview
Two rich, browser-native client tools were integrated into TicketDesk to streamline issue reporting, troubleshooting, and collaborative communication:
1. **Screen Capture & Annotation (`ticket-screen-capture.js`):** Enables users to take high-resolution screenshots of any window, tab, or screen directly within the browser, annotate with shapes, text, arrows, blur sensitive data, crop, and automatically attach the resulting image into ticket activities or quick chat.
2. **Screen Video Recording (`ticket-screen-record.js`):** Allows users to record video clips of screen workflows with microphone audio, preview playback, customize recording settings, and upload at crystal-clear 5 Mbps bitrate with universal player compatibility (WebM and MP4).

---

### Key Capabilities

#### 1. Screen Capture & Annotation Tool
- **Full Screen / Window / Tab Capture:** Uses modern WebRTC `navigator.mediaDevices.getDisplayMedia` API.
- **Rich Vector Annotation Palette:**
  - Shapes: Rectangle, Ellipse/Circle.
  - Directional Arrows and Freehand Pencil/Pen.
  - Text insertion with custom font sizing and colors.
  - Highlighter tool with adjustable opacity.
  - Blur / Pixelate tool for redacting sensitive passwords or PII.
  - Interactive Crop tool with aspect-ratio handles.
- **Undo / Redo & Clear History:** Full history stack for reverting annotations.
- **Auto-Upload:** Converts canvas to high-quality PNG/JPEG blob and uploads directly via `/file/uploadMedia` or integrates with TicketDesk's attachment pipeline.

#### 2. Screen Video Recording Tool
- **Screen + Microphone Audio:** Synchronously captures system display and optional microphone audio stream using `MediaRecorder`.
- **5 Mbps Ultra-Clear Bitrate:**
  - `videoBitsPerSecond: 5000000` (5 Mbps) ensures text, code, and small UI elements remain razor-sharp without compression artifacts.
  - `audioBitsPerSecond: 128000` (128 kbps) delivers clear voice narration.
  - Dynamic resolution up to 60fps matching native monitor resolution (removes artificial 1080p scaling caps).
- **Windows Media Player Compatibility:**
  - Records in standard formats (`video/webm;codecs=vp8,opus`, `video/webm`, or `video/mp4`).
  - Correct MIME type serving headers (`video/webm`, `video/mp4`) enable smooth playback in standard Windows Media Player, Windows "Movies & TV", VLC, and native browser HTML5 players.
  - Includes a direct "Open Full Quality" link in activity feeds for full-screen inspection.
- **Live Recording HUD:** Displays recording timer badge, pause/resume, and stop controls.
- **Modal Preview:** Lets the user review video playback and re-record before attaching to the ticket.

---

### Access Control & Multi-Role Availability
- **Who Can Use It:** Available to all authenticated users across the system (Admins, Developers, Assigned Staff, and standard users like `vijay`).
- **Authorization Bypass Architecture:**
  - TicketDesk utilizes a strict custom action filter `VgAuthorization` that blocks routes not present in the user's navigation menu.
  - In `TicketDesk.Web.Client/Infrastructure/Filters/VgAuthorization.cs`, the `File` controller is explicitly whitelisted from navigation checks:
    ```csharp
    if (controller.Equals("File", StringComparison.OrdinalIgnoreCase))
    {
        return; // Allow media attachment delivery for all authenticated users
    }
    ```
  - In `TicketDesk.Web.Client/Controllers/FileController.cs`, media actions (`UploadMedia`, `GetMediaFile`, `DeleteMedia`) are marked with `[AllowAnonymous]` to guarantee uninterrupted asset loading in image tags and video players.

---

### Storage Hierarchy & Endpoints

#### Storage Location
Media files are stored on disk in the web root under:
```
App_Data/ticketdesk-mediaAttachments/
    ├── {ticketId}/
    │   ├── screen-record-20261008-123456.webm
    │   └── screenshot-20261008-123456.png
    └── pending/
        └── (temp media prior to ticket persistence)
```

#### API Endpoints (`FileController.cs`)
| Method | Route | Description |
|---|---|---|
| `POST` | `/file/uploadMedia` | Accepts `multipart/form-data` with `file` and optional `ticketId`. Saves into `ticketdesk-mediaAttachments/{ticketId}` or `pending/`. Returns `{ success: true, fileUrl, fileName, fileSize }`. |
| `GET` | `/file/media/{id}/{fileName}` | Streams saved media for a specific ticket with proper Content-Type headers (`video/webm`, `video/mp4`, `image/png`, `image/jpeg`). |
| `GET` | `/file/media/pending/{fileName}` | Streams pending unsaved media for new ticket drafts. |
| `POST` | `/file/deleteMedia` | Removes temporary or discarded media files from disk. |

---

### Production Files Reference (Complete Feature File Matrix)

All changes required for Screen Capture, Screen Video Recording, and Chat Activity Video Display are self-contained in the following files:

| # | File Path | Role / Description |
|---|---|---|
| 1 | `TicketDesk.Web.Client/Scripts/ticketdesk/ticket-screen-capture.js` | Full screenshot & annotation canvas engine |
| 2 | `TicketDesk.Web.Client/Scripts/ticketdesk/ticket-screen-record.js` | WebRTC MediaRecorder engine with 5 Mbps bitrate & audio |
| 3 | `TicketDesk.Web.Client/Content/css/ticket-screen-capture.css` | Stylesheet for Screen Capture modal, annotation toolbar, and dialogs |
| 4 | `TicketDesk.Web.Client/Content/css/ticket-screen-record.css` | Stylesheet for Screen Recording modal, timer HUD, and video embeds |
| 5 | `TicketDesk.Web.Client/Models/Extensions/TicketEventExtensions.cs` | **Critical for Video in Chat:** Configures HtmlSanitizer to permit `<video>`, `<source>`, and playback attributes in comments |
| 6 | `TicketDesk.Web.Client/Models/Extensions/TicketExtensions.cs` | Configures HtmlSanitizer to permit `<video>`, `<source>` in Ticket Details |
| 7 | `TicketDesk.Web.Client/Views/Ticket/_TicketEvents.cshtml` | Activity chat stream view rendering `@Html.Raw(evt.HtmlComment())` and video card CSS |
| 8 | `TicketDesk.Web.Client/Controllers/FileController.cs` | Media upload/streaming controller (`UploadMedia`, `GetMediaFile`, `DeleteMedia`) with `video/webm` & `video/mp4` MIME headers |
| 9 | `TicketDesk.Web.Client/Infrastructure/Filters/VgAuthorization.cs` | Whitelists `File` controller to prevent 302 AccessDenied for non-admin users |
| 10 | `TicketDesk.Web.Client/Infrastructure/Helpers/FileOptimizer.cs` | Compression helper exempting WebM and MP4 from GZip encoding |
| 11 | `TicketDesk.Web.Client/Controllers/TicketActivityController.cs` | Controller handling activity comments & rewriting media URLs |
| 12 | `TicketDesk.Web.Client/Views/TicketActivity/_ActivityComment.cshtml` | Partial view rendering Screen Capture / Record trigger buttons |
| 13 | `TicketDesk.Web.Client/Views/Ticket/Index.cshtml` | Main ticket detail view hosting modals, chat activity, and scripts |
| 14 | `TicketDesk.Web.Client/Views/Ticket/New.cshtml` | Ticket creation page integration for capture/record |
| 15 | `TicketDesk.Web.Client/Views/Shared/_Layout.cshtml` | Global layout registering CSS stylesheets and scripts |
| 16 | `TicketDesk.Web.Client/App_Start/Startup.Bundles.cs` | Style bundle registration for capture and record CSS |
| 17 | `TicketDesk.Web.Client/Scripts/ticketdesk/ticket-file-uploader.js` | Attachment uploader hooks for media persistence |
| 18 | `TicketDesk.Web.Client/Controllers/TicketCenterController.cs` | Ticket Center controller actions |


