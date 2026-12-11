USE [VgTD_LiveCopy]
GO

/****** Object:  Table [dbo].[ApplicationSettings]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[ApplicationSettings](
	[ApplicationName] [nvarchar](128) NOT NULL,
	[PermissionsSettingsJson] [nvarchar](max) NULL,
	[SelectListSettingsJson] [nvarchar](max) NULL,
	[SecuritySettingsJson] [nvarchar](max) NULL,
	[ClientSettingsJson] [nvarchar](max) NULL,
 CONSTRAINT [PK_dbo.ApplicationSettings] PRIMARY KEY CLUSTERED 
(
	[ApplicationName] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

/****** Object:  Table [dbo].[IdentityFeature]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[IdentityFeature](
	[Id] [uniqueidentifier] NOT NULL,
	[Name] [nvarchar](max) NULL,
	[ParentFeatureId] [uniqueidentifier] NULL,
	[Area] [nvarchar](max) NULL,
	[ControllerName] [nvarchar](max) NULL,
	[ActionName] [nvarchar](max) NULL,
	[IsExternal] [bit] NOT NULL,
	[ExternalUrl] [nvarchar](max) NULL,
	[DisplayOrder] [int] NOT NULL,
 CONSTRAINT [PK_IdentityFeature] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

/****** Object:  Table [dbo].[IdentityRoleFeature]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[IdentityRoleFeature](
	[RoleId] [varchar](50) NOT NULL,
	[IdentityFeatureId] [uniqueidentifier] NOT NULL,
	[Visible] [bit] NOT NULL,
	[Add] [bit] NOT NULL,
	[Edit] [bit] NOT NULL,
	[Delete] [bit] NOT NULL,
 CONSTRAINT [PK_IdentityRoleFeature] PRIMARY KEY CLUSTERED 
(
	[RoleId] ASC,
	[IdentityFeatureId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

/****** Object:  Table [dbo].[IdentityRoles]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[IdentityRoles](
	[Id] [nvarchar](128) NOT NULL,
	[Name] [nvarchar](256) NOT NULL,
	[DisplayName] [nvarchar](100) NULL,
	[Description] [nvarchar](500) NULL,
	[Discriminator] [nvarchar](128) NOT NULL,
	[IsDefault] [bit] NOT NULL,
 CONSTRAINT [PK_dbo.IdentityRoles] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

/****** Object:  Table [dbo].[IdentityUserClaims]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[IdentityUserClaims](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [nvarchar](128) NOT NULL,
	[ClaimType] [nvarchar](max) NULL,
	[ClaimValue] [nvarchar](max) NULL,
 CONSTRAINT [PK_dbo.IdentityUserClaims] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

/****** Object:  Table [dbo].[IdentityUserLogins]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[IdentityUserLogins](
	[LoginProvider] [nvarchar](128) NOT NULL,
	[ProviderKey] [nvarchar](128) NOT NULL,
	[UserId] [nvarchar](128) NOT NULL,
 CONSTRAINT [PK_dbo.IdentityUserLogins] PRIMARY KEY CLUSTERED 
(
	[LoginProvider] ASC,
	[ProviderKey] ASC,
	[UserId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

/****** Object:  Table [dbo].[IdentityUserRoles]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[IdentityUserRoles](
	[UserId] [nvarchar](128) NOT NULL,
	[RoleId] [nvarchar](128) NOT NULL,
 CONSTRAINT [PK_dbo.IdentityUserRoles] PRIMARY KEY CLUSTERED 
(
	[UserId] ASC,
	[RoleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

/****** Object:  Table [dbo].[IdentityUsers]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[IdentityUsers](
	[Id] [nvarchar](128) NOT NULL,
	[DisplayName] [nvarchar](100) NOT NULL,
	[Email] [nvarchar](256) NULL,
	[EmailConfirmed] [bit] NOT NULL,
	[PasswordHash] [nvarchar](max) NULL,
	[SecurityStamp] [nvarchar](max) NULL,
	[PhoneNumber] [nvarchar](max) NULL,
	[PhoneNumberConfirmed] [bit] NOT NULL,
	[TwoFactorEnabled] [bit] NOT NULL,
	[LockoutEndDateUtc] [datetime] NULL,
	[LockoutEnabled] [bit] NOT NULL,
	[AccessFailedCount] [int] NOT NULL,
	[UserName] [nvarchar](256) NOT NULL,
	[DesignationName] [varchar](100) NULL,
	[HeadUserId] [nvarchar](128) NULL,
	[HodUserId] [nvarchar](128) NULL,
 CONSTRAINT [PK_dbo.IdentityUsers] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

/****** Object:  Table [dbo].[LeaveApplications]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[LeaveApplications](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[employee_id] [nvarchar](100) NOT NULL,
	[employee_name] [varchar](150) NOT NULL,
	[department_id] [bigint] NULL,
	[leave_reason] [varchar](50) NOT NULL,
	[from_date] [date] NOT NULL,
	[to_date] [date] NOT NULL,
	[total_days] [decimal](5, 2) NOT NULL,
	[reason] [varchar](max) NULL,
	[contact_during_leave] [varchar](100) NULL,
	[status] [varchar](30) NOT NULL,
	[createdOn] [datetime2](7) NOT NULL,
	[updatedOn] [datetime2](7) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

/****** Object:  Table [dbo].[LeaveApprovals]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[LeaveApprovals](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[leave_application_id] [bigint] NOT NULL,
	[approval_level] [varchar](20) NOT NULL,
	[approver_id] [nvarchar](100) NOT NULL,
	[approver_name] [varchar](150) NULL,
	[action] [varchar](20) NOT NULL,
	[comments] [varchar](max) NULL,
	[action_date] [datetime2](7) NULL,
	[created_at] [datetime2](7) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

/****** Object:  Table [dbo].[Mst_Header]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[Mst_Header](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[HeaderName] [varchar](200) NOT NULL,
 CONSTRAINT [PK_mst_Header] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

/****** Object:  Table [dbo].[Mst_Holiday]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[Mst_Holiday](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[HolidayDate] [datetime] NOT NULL,
	[TypeName] [nvarchar](50) NOT NULL,
	[Days] [decimal](5, 2) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedDate] [datetime] NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

/****** Object:  Table [dbo].[Mst_Module]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[Mst_Module](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[HeadGroup] [int] NULL,
	[ProjectID] [int] NULL,
	[DisplayOrder] [int] NULL,
	[Name] [nvarchar](250) NULL,
 CONSTRAINT [PK__Mst_Modu__3214EC27A222D951] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

/****** Object:  Table [dbo].[OldTicketEventNotifications]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[OldTicketEventNotifications](
	[TicketId] [int] NOT NULL,
	[EventId] [int] NOT NULL,
	[SubscriberId] [nvarchar](256) NOT NULL,
	[IsNew] [bit] NOT NULL,
	[IsRead] [bit] NOT NULL,
	[Version] [timestamp] NOT NULL
) ON [PRIMARY]
GO

/****** Object:  Table [dbo].[OldTicketEvents]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[OldTicketEvents](
	[TicketId] [int] NOT NULL,
	[EventId] [int] IDENTITY(1,1) NOT NULL,
	[EventDescription] [nvarchar](500) NULL,
	[Comment] [nvarchar](max) NULL,
	[IsHtml] [bit] NOT NULL,
	[EventBy] [nvarchar](256) NOT NULL,
	[EventDate] [datetimeoffset](7) NOT NULL,
	[Version] [timestamp] NOT NULL,
	[ForActivity] [int] NOT NULL
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

/****** Object:  Table [dbo].[OldTickets]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[OldTickets](
	[TicketId] [int] IDENTITY(1,1) NOT NULL,
	[TicketType] [nvarchar](50) NOT NULL,
	[Category] [nvarchar](50) NOT NULL,
	[Title] [nvarchar](500) NOT NULL,
	[Details] [nvarchar](max) NOT NULL,
	[IsHtml] [bit] NOT NULL,
	[TagList] [nvarchar](100) NULL,
	[CreatedBy] [nvarchar](256) NOT NULL,
	[CreatedDate] [datetimeoffset](7) NOT NULL,
	[Owner] [nvarchar](256) NOT NULL,
	[AssignedTo] [nvarchar](256) NULL,
	[TicketStatus] [int] NOT NULL,
	[CurrentStatusDate] [datetimeoffset](7) NOT NULL,
	[CurrentStatusSetBy] [nvarchar](256) NOT NULL,
	[LastUpdateBy] [nvarchar](256) NOT NULL,
	[LastUpdateDate] [datetimeoffset](7) NOT NULL,
	[Priority] [nvarchar](25) NULL,
	[AffectsCustomer] [bit] NOT NULL,
	[Version] [timestamp] NOT NULL,
	[ProjectId] [int] NOT NULL,
	[DueDate] [datetimeoffset](7) NULL,
	[EstimatedDuration] [decimal](18, 2) NULL,
	[ActualDuration] [decimal](18, 2) NULL,
	[TargetDate] [datetimeoffset](7) NULL,
	[ResolutionDate] [datetimeoffset](7) NULL,
	[ParentTicketId] [int] NULL,
	[ReworkCount] [int] NOT NULL,
	[ApprovedTask] [bit] NOT NULL,
	[ApprovedDateTime] [datetimeoffset](7) NULL
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

/****** Object:  Table [dbo].[OldTicketSubscribers]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[OldTicketSubscribers](
	[TicketId] [int] NOT NULL,
	[SubscriberId] [nvarchar](256) NOT NULL
) ON [PRIMARY]
GO

/****** Object:  Table [dbo].[Projects]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[Projects](
	[ProjectId] [int] IDENTITY(1,1) NOT NULL,
	[ProjectName] [nvarchar](100) NOT NULL,
	[ProjectDescription] [nvarchar](500) NULL,
	[Version] [timestamp] NOT NULL,
	[ProjectColor] [nvarchar](150) NULL,
	[DisplayOrder] [int] NOT NULL,
 CONSTRAINT [PK_dbo.Projects] PRIMARY KEY CLUSTERED 
(
	[ProjectId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

/****** Object:  Table [dbo].[RoleCategoryProjectMapping]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[RoleCategoryProjectMapping](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[RoleId] [nvarchar](128) NOT NULL,
	[CategoryName] [nvarchar](100) NULL,
	[ProjectId] [nvarchar](500) NULL,
	[ProjectName] [nvarchar](max) NULL,
	[TicketType] [nvarchar](500) NULL,
	[Priority] [nvarchar](50) NULL,
 CONSTRAINT [PK__RoleCate__3214EC07CD8E9C39] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

/****** Object:  Table [dbo].[TaskRuns]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[TaskRuns](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[TicketId] [int] NOT NULL,
	[StartDateTime] [datetime] NOT NULL,
	[StopDateTime] [datetime] NULL,
	[Status] [varchar](50) NOT NULL,
	[StopRemark] [nvarchar](max) NULL,
	[StartedBy] [nvarchar](128) NOT NULL,
	[StoppedBy] [nvarchar](128) NULL,
	[CreatedDate] [datetime] NOT NULL,
 CONSTRAINT [PK_TaskRuns] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

/****** Object:  Table [dbo].[tblNotification]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[tblNotification](
	[NotificationID] [int] IDENTITY(1,1) NOT NULL,
	[TicketID] [int] NOT NULL,
	[UserID] [nvarchar](128) NOT NULL,
	[UserName] [nvarchar](256) NOT NULL,
	[NotiDescription] [nvarchar](max) NOT NULL,
	[NotificationDate] [datetime] NOT NULL,
	[IsRead] [int] NOT NULL,
 CONSTRAINT [PK_tblNotification] PRIMARY KEY CLUSTERED 
(
	[NotificationID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

/****** Object:  Table [dbo].[TicketEventNotifications]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[TicketEventNotifications](
	[TicketId] [int] NOT NULL,
	[EventId] [int] NOT NULL,
	[SubscriberId] [nvarchar](256) NOT NULL,
	[IsNew] [bit] NOT NULL,
	[IsRead] [bit] NOT NULL,
	[Version] [timestamp] NOT NULL,
 CONSTRAINT [PK_dbo.TicketEventNotifications] PRIMARY KEY CLUSTERED 
(
	[TicketId] ASC,
	[EventId] ASC,
	[SubscriberId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

/****** Object:  Table [dbo].[TicketEvents]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[TicketEvents](
	[TicketId] [int] NOT NULL,
	[EventId] [int] IDENTITY(1,1) NOT NULL,
	[EventDescription] [nvarchar](500) NULL,
	[Comment] [nvarchar](max) NULL,
	[IsHtml] [bit] NOT NULL,
	[EventBy] [nvarchar](256) NOT NULL,
	[EventDate] [datetimeoffset](7) NOT NULL,
	[Version] [timestamp] NOT NULL,
	[ForActivity] [int] NOT NULL,
	[Status] [varchar](100) NULL,
 CONSTRAINT [PK_dbo.TicketEvents] PRIMARY KEY CLUSTERED 
(
	[TicketId] ASC,
	[EventId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

/****** Object:  Table [dbo].[Tickets]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[Tickets](
	[TicketId] [int] IDENTITY(1,1) NOT NULL,
	[TicketType] [nvarchar](50) NOT NULL,
	[Category] [nvarchar](50) NOT NULL,
	[Title] [nvarchar](500) NOT NULL,
	[Details] [nvarchar](max) NOT NULL,
	[IsHtml] [bit] NOT NULL,
	[TagList] [nvarchar](100) NULL,
	[CreatedBy] [nvarchar](256) NOT NULL,
	[CreatedDate] [datetimeoffset](7) NOT NULL,
	[Owner] [nvarchar](256) NOT NULL,
	[AssignedTo] [nvarchar](256) NULL,
	[TicketStatus] [int] NOT NULL,
	[CurrentStatusDate] [datetimeoffset](7) NOT NULL,
	[CurrentStatusSetBy] [nvarchar](256) NOT NULL,
	[LastUpdateBy] [nvarchar](256) NOT NULL,
	[LastUpdateDate] [datetimeoffset](7) NOT NULL,
	[Priority] [nvarchar](25) NULL,
	[AffectsCustomer] [bit] NOT NULL,
	[Version] [timestamp] NOT NULL,
	[ProjectId] [int] NOT NULL,
	[DueDate] [datetimeoffset](7) NULL,
	[EstimatedDuration] [decimal](18, 2) NULL,
	[ActualDuration] [decimal](18, 2) NULL,
	[TargetDate] [datetimeoffset](7) NULL,
	[ResolutionDate] [datetimeoffset](7) NULL,
	[ParentTicketId] [int] NULL,
	[ReworkCount] [int] NOT NULL,
	[ApprovedTask] [bit] NOT NULL,
	[ApprovedDateTime] [datetimeoffset](7) NULL,
	[ModuleID] [int] NULL,
	[IsLive] [bit] NULL,
	[RequiredBy] [nvarchar](100) NULL,
	[TaskReceivedDate] [datetimeoffset](7) NULL,
	[ReceivedDate] [datetimeoffset](7) NULL,
 CONSTRAINT [PK_dbo.Tickets] PRIMARY KEY CLUSTERED 
(
	[TicketId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

/****** Object:  Table [dbo].[TicketSubscribers]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[TicketSubscribers](
	[TicketId] [int] NOT NULL,
	[SubscriberId] [nvarchar](256) NOT NULL,
 CONSTRAINT [PK_dbo.TicketSubscribers] PRIMARY KEY CLUSTERED 
(
	[TicketId] ASC,
	[SubscriberId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

/****** Object:  Table [dbo].[TicketTags]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[TicketTags](
	[TicketTagId] [int] IDENTITY(1,1) NOT NULL,
	[TagName] [nvarchar](100) NOT NULL,
	[TicketId] [int] NOT NULL,
 CONSTRAINT [PK_dbo.TicketTags] PRIMARY KEY CLUSTERED 
(
	[TicketTagId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

/****** Object:  Table [dbo].[UserIdleLogs]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[UserIdleLogs](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [nvarchar](128) NOT NULL,
	[IdleStartDate] [datetime] NOT NULL,
	[IdleEndDate] [datetime] NOT NULL,
	[IdleMinutes] [int] NOT NULL,
	[LogDate] [date] NOT NULL,
	[CreatedDate] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

/****** Object:  Table [dbo].[UserIdleSummaries]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[UserIdleSummaries](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [nvarchar](128) NOT NULL,
	[SummaryDate] [date] NOT NULL,
	[TotalWorkingMinutes] [int] NOT NULL,
	[TotalTaskMinutes] [int] NOT NULL,
	[TotalIdleMinutes] [int] NOT NULL,
	[LastUpdated] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UK_UserIdleSummaries_UserDate] UNIQUE NONCLUSTERED 
(
	[UserId] ASC,
	[SummaryDate] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

/****** Object:  Table [dbo].[UserSettings]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[UserSettings](
	[UserId] [nvarchar](256) NOT NULL,
	[ListSettingsJson] [nvarchar](max) NULL,
	[SelectedProjectId] [int] NULL,
	[SelectedProjectIds] [varchar](500) NULL,
	[SatOffMode] [tinyint] NULL,
 CONSTRAINT [PK_dbo.UserSettings] PRIMARY KEY CLUSTERED 
(
	[UserId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

/****** Object:  Table [notifications].[ApplicationPushNotificationSettings]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [notifications].[ApplicationPushNotificationSettings](
	[ApplicationName] [nvarchar](128) NOT NULL,
	[PushNotificationSettingsJson] [nvarchar](max) NULL,
 CONSTRAINT [PK_notifications.ApplicationPushNotificationSettings] PRIMARY KEY CLUSTERED 
(
	[ApplicationName] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

/****** Object:  Table [notifications].[PushNotificationDestinations]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [notifications].[PushNotificationDestinations](
	[DestinationId] [int] IDENTITY(1,1) NOT NULL,
	[SubscriberName] [nvarchar](100) NULL,
	[DestinationAddress] [nvarchar](256) NULL,
	[DestinationType] [nvarchar](50) NULL,
	[SubscriberId] [nvarchar](256) NULL,
 CONSTRAINT [PK_notifications.PushNotificationDestinations] PRIMARY KEY CLUSTERED 
(
	[DestinationId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

/****** Object:  Table [notifications].[PushNotificationItems]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [notifications].[PushNotificationItems](
	[ContentSourceId] [int] NOT NULL,
	[PushNotificationItemId] [int] IDENTITY(1,1) NOT NULL,
	[ContentSourceType] [nvarchar](100) NOT NULL,
	[SubscriberId] [nvarchar](256) NOT NULL,
	[DestinationId] [int] NOT NULL,
	[CreatedDate] [datetimeoffset](7) NOT NULL,
	[ScheduledSendDate] [datetimeoffset](7) NULL,
	[DeliveryStatus] [int] NOT NULL,
	[RetryCount] [int] NOT NULL,
	[MessageContent] [nvarchar](max) NULL,
 CONSTRAINT [PK_notifications.PushNotificationItems] PRIMARY KEY CLUSTERED 
(
	[PushNotificationItemId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

/****** Object:  Table [notifications].[SubscriberPushNotificationSettings]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [notifications].[SubscriberPushNotificationSettings](
	[SubscriberId] [nvarchar](256) NOT NULL,
	[IsEnabled] [bit] NOT NULL,
 CONSTRAINT [PK_notifications.SubscriberPushNotificationSettings] PRIMARY KEY CLUSTERED 
(
	[SubscriberId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

/****** Object:  Table [notifications].[TicketPushNotificationItems]    Script Date: 28-09-2026 16:59:35 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [notifications].[TicketPushNotificationItems](
	[PushNotificationItemId] [int] NOT NULL,
	[TicketEventsList] [nvarchar](max) NULL,
	[CanceledEventsList] [nvarchar](max) NULL,
 CONSTRAINT [PK_notifications.TicketPushNotificationItems] PRIMARY KEY CLUSTERED 
(
	[PushNotificationItemId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

ALTER TABLE [dbo].[IdentityRoles] ADD  DEFAULT ((0)) FOR [IsDefault]
GO

ALTER TABLE [dbo].[LeaveApplications] ADD  CONSTRAINT [DF_LeaveApplications_Status]  DEFAULT ('PENDING_HEAD') FOR [status]
GO

ALTER TABLE [dbo].[LeaveApplications] ADD  CONSTRAINT [DF_LeaveApplications_CreatedOn]  DEFAULT (sysdatetime()) FOR [createdOn]
GO

ALTER TABLE [dbo].[LeaveApplications] ADD  CONSTRAINT [DF_LeaveApplications_UpdatedOn]  DEFAULT (sysdatetime()) FOR [updatedOn]
GO

ALTER TABLE [dbo].[LeaveApprovals] ADD  CONSTRAINT [DF_LeaveApprovals_CreatedAt]  DEFAULT (sysdatetime()) FOR [created_at]
GO

ALTER TABLE [dbo].[Mst_Holiday] ADD  DEFAULT ('Fullday') FOR [TypeName]
GO

ALTER TABLE [dbo].[Mst_Holiday] ADD  DEFAULT ((1.00)) FOR [Days]
GO

ALTER TABLE [dbo].[Mst_Holiday] ADD  DEFAULT ((1)) FOR [IsActive]
GO

ALTER TABLE [dbo].[Mst_Holiday] ADD  DEFAULT (getdate()) FOR [CreatedDate]
GO

ALTER TABLE [dbo].[Projects] ADD  CONSTRAINT [DF_Projects_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO

ALTER TABLE [dbo].[tblNotification] ADD  DEFAULT ((0)) FOR [IsRead]
GO

ALTER TABLE [dbo].[TicketEvents] ADD  DEFAULT (sysdatetimeoffset()) FOR [EventDate]
GO

ALTER TABLE [dbo].[TicketEvents] ADD  DEFAULT ((16384)) FOR [ForActivity]
GO

ALTER TABLE [dbo].[Tickets] ADD  CONSTRAINT [DF__Tickets__Created__3A81B327]  DEFAULT (sysdatetimeoffset()) FOR [CreatedDate]
GO

ALTER TABLE [dbo].[Tickets] ADD  CONSTRAINT [DF_Tickets_AffectsCustomer]  DEFAULT ((0)) FOR [AffectsCustomer]
GO

ALTER TABLE [dbo].[Tickets] ADD  CONSTRAINT [DF__Tickets__Project__59FA5E80]  DEFAULT ((1)) FOR [ProjectId]
GO

ALTER TABLE [dbo].[Tickets] ADD  CONSTRAINT [DF__Tickets__ReworkC__52E34C9D]  DEFAULT ((0)) FOR [ReworkCount]
GO

ALTER TABLE [dbo].[Tickets] ADD  CONSTRAINT [DF_Tickets_ApprovedTask]  DEFAULT ((0)) FOR [ApprovedTask]
GO

ALTER TABLE [dbo].[TicketSubscribers] ADD  DEFAULT ('') FOR [SubscriberId]
GO

ALTER TABLE [dbo].[UserIdleLogs] ADD  DEFAULT (getdate()) FOR [CreatedDate]
GO

ALTER TABLE [dbo].[UserIdleSummaries] ADD  DEFAULT ((540)) FOR [TotalWorkingMinutes]
GO

ALTER TABLE [dbo].[UserIdleSummaries] ADD  DEFAULT ((0)) FOR [TotalTaskMinutes]
GO

ALTER TABLE [dbo].[UserIdleSummaries] ADD  DEFAULT ((0)) FOR [TotalIdleMinutes]
GO

ALTER TABLE [dbo].[UserIdleSummaries] ADD  DEFAULT (getdate()) FOR [LastUpdated]
GO

ALTER TABLE [dbo].[IdentityFeature]  WITH CHECK ADD  CONSTRAINT [FK_IdentityFeature_IdentityFeature_ParentFeatureId] FOREIGN KEY([ParentFeatureId])
REFERENCES [dbo].[IdentityFeature] ([Id])
GO

ALTER TABLE [dbo].[IdentityFeature] CHECK CONSTRAINT [FK_IdentityFeature_IdentityFeature_ParentFeatureId]
GO

ALTER TABLE [dbo].[IdentityRoleFeature]  WITH CHECK ADD  CONSTRAINT [FK_IdentityRoleFeature_IdentityFeature_IdentityFeatureId] FOREIGN KEY([IdentityFeatureId])
REFERENCES [dbo].[IdentityFeature] ([Id])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[IdentityRoleFeature] CHECK CONSTRAINT [FK_IdentityRoleFeature_IdentityFeature_IdentityFeatureId]
GO

ALTER TABLE [dbo].[IdentityUserClaims]  WITH CHECK ADD  CONSTRAINT [FK_dbo.IdentityUserClaims_dbo.IdentityUsers_UserId] FOREIGN KEY([UserId])
REFERENCES [dbo].[IdentityUsers] ([Id])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[IdentityUserClaims] CHECK CONSTRAINT [FK_dbo.IdentityUserClaims_dbo.IdentityUsers_UserId]
GO

ALTER TABLE [dbo].[IdentityUserLogins]  WITH CHECK ADD  CONSTRAINT [FK_dbo.IdentityUserLogins_dbo.IdentityUsers_UserId] FOREIGN KEY([UserId])
REFERENCES [dbo].[IdentityUsers] ([Id])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[IdentityUserLogins] CHECK CONSTRAINT [FK_dbo.IdentityUserLogins_dbo.IdentityUsers_UserId]
GO

ALTER TABLE [dbo].[IdentityUserRoles]  WITH CHECK ADD  CONSTRAINT [FK_dbo.IdentityUserRoles_dbo.IdentityRoles_RoleId] FOREIGN KEY([RoleId])
REFERENCES [dbo].[IdentityRoles] ([Id])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[IdentityUserRoles] CHECK CONSTRAINT [FK_dbo.IdentityUserRoles_dbo.IdentityRoles_RoleId]
GO

ALTER TABLE [dbo].[IdentityUserRoles]  WITH CHECK ADD  CONSTRAINT [FK_dbo.IdentityUserRoles_dbo.IdentityUsers_UserId] FOREIGN KEY([UserId])
REFERENCES [dbo].[IdentityUsers] ([Id])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[IdentityUserRoles] CHECK CONSTRAINT [FK_dbo.IdentityUserRoles_dbo.IdentityUsers_UserId]
GO

ALTER TABLE [dbo].[IdentityUsers]  WITH CHECK ADD  CONSTRAINT [FK_IdentityUsers_Head] FOREIGN KEY([HeadUserId])
REFERENCES [dbo].[IdentityUsers] ([Id])
GO

ALTER TABLE [dbo].[IdentityUsers] CHECK CONSTRAINT [FK_IdentityUsers_Head]
GO

ALTER TABLE [dbo].[IdentityUsers]  WITH CHECK ADD  CONSTRAINT [FK_IdentityUsers_HOD] FOREIGN KEY([HodUserId])
REFERENCES [dbo].[IdentityUsers] ([Id])
GO

ALTER TABLE [dbo].[IdentityUsers] CHECK CONSTRAINT [FK_IdentityUsers_HOD]
GO

ALTER TABLE [dbo].[LeaveApprovals]  WITH CHECK ADD  CONSTRAINT [FK_LeaveApprovals_LeaveApplications] FOREIGN KEY([leave_application_id])
REFERENCES [dbo].[LeaveApplications] ([id])
GO

ALTER TABLE [dbo].[LeaveApprovals] CHECK CONSTRAINT [FK_LeaveApprovals_LeaveApplications]
GO

ALTER TABLE [dbo].[TaskRuns]  WITH CHECK ADD  CONSTRAINT [FK_TaskRuns_StartedBy] FOREIGN KEY([StartedBy])
REFERENCES [dbo].[IdentityUsers] ([Id])
GO

ALTER TABLE [dbo].[TaskRuns] CHECK CONSTRAINT [FK_TaskRuns_StartedBy]
GO

ALTER TABLE [dbo].[TaskRuns]  WITH CHECK ADD  CONSTRAINT [FK_TaskRuns_StoppedBy] FOREIGN KEY([StoppedBy])
REFERENCES [dbo].[IdentityUsers] ([Id])
GO

ALTER TABLE [dbo].[TaskRuns] CHECK CONSTRAINT [FK_TaskRuns_StoppedBy]
GO

ALTER TABLE [dbo].[TaskRuns]  WITH CHECK ADD  CONSTRAINT [FK_TaskRuns_Tickets] FOREIGN KEY([TicketId])
REFERENCES [dbo].[Tickets] ([TicketId])
GO

ALTER TABLE [dbo].[TaskRuns] CHECK CONSTRAINT [FK_TaskRuns_Tickets]
GO

ALTER TABLE [dbo].[tblNotification]  WITH CHECK ADD  CONSTRAINT [FK_tblNotification_Tickets] FOREIGN KEY([TicketID])
REFERENCES [dbo].[Tickets] ([TicketId])
GO

ALTER TABLE [dbo].[tblNotification] CHECK CONSTRAINT [FK_tblNotification_Tickets]
GO

ALTER TABLE [dbo].[TicketEventNotifications]  WITH CHECK ADD  CONSTRAINT [FK_dbo.TicketEventNotifications_dbo.TicketEvents_TicketId_EventId] FOREIGN KEY([TicketId], [EventId])
REFERENCES [dbo].[TicketEvents] ([TicketId], [EventId])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[TicketEventNotifications] CHECK CONSTRAINT [FK_dbo.TicketEventNotifications_dbo.TicketEvents_TicketId_EventId]
GO

ALTER TABLE [dbo].[TicketEventNotifications]  WITH CHECK ADD  CONSTRAINT [FK_dbo.TicketEventNotifications_dbo.TicketSubscribers_TicketId_SubscriberId] FOREIGN KEY([TicketId], [SubscriberId])
REFERENCES [dbo].[TicketSubscribers] ([TicketId], [SubscriberId])
GO

ALTER TABLE [dbo].[TicketEventNotifications] CHECK CONSTRAINT [FK_dbo.TicketEventNotifications_dbo.TicketSubscribers_TicketId_SubscriberId]
GO

ALTER TABLE [dbo].[TicketEvents]  WITH CHECK ADD  CONSTRAINT [FK_dbo.TicketComments_dbo.Tickets_TicketId] FOREIGN KEY([TicketId])
REFERENCES [dbo].[Tickets] ([TicketId])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[TicketEvents] CHECK CONSTRAINT [FK_dbo.TicketComments_dbo.Tickets_TicketId]
GO

ALTER TABLE [dbo].[Tickets]  WITH CHECK ADD  CONSTRAINT [FK_dbo.Tickets_dbo.Projects_ProjectId] FOREIGN KEY([ProjectId])
REFERENCES [dbo].[Projects] ([ProjectId])
GO

ALTER TABLE [dbo].[Tickets] CHECK CONSTRAINT [FK_dbo.Tickets_dbo.Projects_ProjectId]
GO

ALTER TABLE [dbo].[Tickets]  WITH CHECK ADD  CONSTRAINT [FK_Tickets_ParentTicket] FOREIGN KEY([ParentTicketId])
REFERENCES [dbo].[Tickets] ([TicketId])
GO

ALTER TABLE [dbo].[Tickets] CHECK CONSTRAINT [FK_Tickets_ParentTicket]
GO

ALTER TABLE [dbo].[TicketSubscribers]  WITH CHECK ADD  CONSTRAINT [FK_dbo.TicketSubscribers_dbo.Tickets_TicketId] FOREIGN KEY([TicketId])
REFERENCES [dbo].[Tickets] ([TicketId])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[TicketSubscribers] CHECK CONSTRAINT [FK_dbo.TicketSubscribers_dbo.Tickets_TicketId]
GO

ALTER TABLE [dbo].[TicketTags]  WITH CHECK ADD  CONSTRAINT [FK_dbo.TicketTags_dbo.Tickets_TicketId] FOREIGN KEY([TicketId])
REFERENCES [dbo].[Tickets] ([TicketId])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[TicketTags] CHECK CONSTRAINT [FK_dbo.TicketTags_dbo.Tickets_TicketId]
GO

ALTER TABLE [notifications].[PushNotificationDestinations]  WITH CHECK ADD  CONSTRAINT [FK_notifications.PushNotificationDestinations_notifications.SubscriberPushNotificationSettings_SubscriberId] FOREIGN KEY([SubscriberId])
REFERENCES [notifications].[SubscriberPushNotificationSettings] ([SubscriberId])
GO

ALTER TABLE [notifications].[PushNotificationDestinations] CHECK CONSTRAINT [FK_notifications.PushNotificationDestinations_notifications.SubscriberPushNotificationSettings_SubscriberId]
GO

ALTER TABLE [notifications].[PushNotificationItems]  WITH CHECK ADD  CONSTRAINT [FK_notifications.PushNotificationItems_notifications.PushNotificationDestinations_DestinationId] FOREIGN KEY([DestinationId])
REFERENCES [notifications].[PushNotificationDestinations] ([DestinationId])
ON DELETE CASCADE
GO

ALTER TABLE [notifications].[PushNotificationItems] CHECK CONSTRAINT [FK_notifications.PushNotificationItems_notifications.PushNotificationDestinations_DestinationId]
GO

ALTER TABLE [notifications].[TicketPushNotificationItems]  WITH CHECK ADD  CONSTRAINT [FK_notifications.TicketPushNotificationItems_notifications.PushNotificationItems_PushNotificationItemId] FOREIGN KEY([PushNotificationItemId])
REFERENCES [notifications].[PushNotificationItems] ([PushNotificationItemId])
GO

ALTER TABLE [notifications].[TicketPushNotificationItems] CHECK CONSTRAINT [FK_notifications.TicketPushNotificationItems_notifications.PushNotificationItems_PushNotificationItemId]
GO


