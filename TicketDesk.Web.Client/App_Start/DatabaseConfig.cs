// TicketDesk - Attribution notice
// Contributor(s):
//
//      Stephen Redd (https://github.com/stephenredd)
//
// This file is distributed under the terms of the Microsoft Public
// License (Ms-PL). See http://opensource.org/licenses/MS-PL
// for the complete terms of use.
//
// For any distribution that contains code from this file, this notice of
// attribution must remain intact, and a copy of the license must be
// provided to the recipient.

using System;
using System.Configuration;
using System.Data.Entity;
using System.Linq;
using System.Web.Hosting;
using System.Web.Mvc;
using TicketDesk.Domain;
using TicketDesk.Domain.Migrations;
using TicketDesk.Domain.Model;
using TicketDesk.Search.Common;
using Configuration = TicketDesk.Domain.Migrations.Configuration;

namespace TicketDesk.Web.Client
{
    public static class DatabaseConfig
    {
        public static void RegisterDatabase()
        {
            var setupEnabled = ConfigurationManager.AppSettings["ticketdesk:SetupEnabled"];
            var firstRunEnabled = !string.IsNullOrEmpty(setupEnabled) &&
                setupEnabled.Equals("true", StringComparison.InvariantCultureIgnoreCase);

            if (firstRunEnabled && !IsDatabaseReady)
            {
                //add a global filter to send requests to the database managment first run functions
                GlobalFilters.Filters.Add(new DbSetupFilter());
            }
            else
            {
                // Existing TicketDesk databases may predate EF migration history. Do not
                // replay the original schema migrations against those databases.
                Database.SetInitializer<TdDomainContext>(null);

                using (var ctx = new TdDomainContext(null))
                {
                    EnsureLeaveSchema(ctx);

                    try
                    {
                        //disable  ctx.Database.Initialize(!ctx.Database.CompatibleWithModel(true));
                    }
                    catch (Exception)//no metadata in DB, force run initializer anyway
                    {
                        ctx.Database.Initialize(true);
                    }
                    if (IsFirstRunDemoRefreshEnabled())
                    {
                        DemoDataManager.SetupDemoData(ctx);

                        //TODO: duplicated in FirstRunSetup controller, should refactor extension method or something... just not sure what the most appropriate place is
                        HostingEnvironment.QueueBackgroundWorkItem(async (ct) =>
                        {
                            using (var dctx = new TdDomainContext(null))
                            {
                                await TdSearchContext.Current.IndexManager.RunIndexMaintenanceAsync();
                                var searchItems = dctx.Tickets.Include("TicketEvents").ToSeachIndexItems();
                                await TdSearchContext.Current.IndexManager.AddItemsToIndexAsync(searchItems);
                            }
                        });
                    }
                }
            }
        }

        private static void EnsureLeaveSchema(TdDomainContext context)
        {
            context.Database.ExecuteSqlCommand(@"
IF OBJECT_ID(N'dbo.LeaveApplications', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LeaveApplications] (
                [Id] bigint IDENTITY(1,1) NOT NULL,
                [EmployeeId] nvarchar(100) NOT NULL,
                [EmployeeName] nvarchar(200) NOT NULL,
                [DepartmentId] int NULL,
                [DepartmentName] nvarchar(200) NULL,
                [LeaveReason] nvarchar(100) NOT NULL,
                [FromDate] date NOT NULL,
                [ToDate] date NOT NULL,
                [TotalDays] decimal(5,1) NOT NULL,
                [Reason] nvarchar(2000) NULL,
                [ContactDuringLeave] nvarchar(200) NULL,
                [Status] nvarchar(50) NOT NULL,
                [CreatedOn] datetime NOT NULL,
                [UpdatedOn] datetime NULL,
                CONSTRAINT [PK_LeaveApplications] PRIMARY KEY ([Id])
    );
END;

IF OBJECT_ID(N'dbo.LeaveApprovals', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LeaveApprovals] (
                [Id] bigint IDENTITY(1,1) NOT NULL,
                [LeaveApplicationId] bigint NOT NULL,
                [ApprovalLevel] int NOT NULL,
                [ApproverId] nvarchar(450) NOT NULL,
                [ApproverName] nvarchar(200) NOT NULL,
                [Action] nvarchar(20) NOT NULL,
                [Comments] nvarchar(2000) NULL,
                [ActionDate] datetime NULL,
                [CreatedAt] datetime NOT NULL,
                CONSTRAINT [PK_LeaveApprovals] PRIMARY KEY ([Id]),
                CONSTRAINT [FK_LeaveApprovals_LeaveApplications]
                    FOREIGN KEY ([LeaveApplicationId])
                    REFERENCES [dbo].[LeaveApplications] ([Id])
                    ON DELETE CASCADE
    );
    CREATE INDEX [IX_LeaveApprovals_LeaveApplicationId]
                ON [dbo].[LeaveApprovals] ([LeaveApplicationId]);
END;");
        }

        public static bool IsDatabaseReady
        {
            get
            {
                bool result;
                using (var ctx = new TdDomainContext(null))
                {
                    //result = (ctx.Database.Exists() && !IsEmptyDatabase(ctx)) && !IsLegacyDatabase(ctx);
                    result = true;
                }
                return result;
            }
        }

        public static bool IsEmptyDatabase()
        {
            using (var ctx = new TdDomainContext(null))
            {
                return IsEmptyDatabase(ctx);
            }
        }

        public static bool IsLegacyDatabase()
        {
            using (var ctx = new TdDomainContext(null))
            {
                return IsLegacyDatabase(ctx);
            }
        }

        public static bool HasLegacySecurity()
        {
            using (var ctx = new TdDomainContext(null))
            {
                return HasLegacySecurity(ctx);
            }
        }

        public static bool IsFirstRunDemoRefreshEnabled()
        {
            var demoRefresh = ConfigurationManager.AppSettings["ticketdesk:ResetDemoDataOnStartup"];
            var firstRunDemoRefresh = !string.IsNullOrEmpty(demoRefresh) &&
                                      demoRefresh.Equals("true", StringComparison.InvariantCultureIgnoreCase) &&
                                      IsDatabaseReady;
            //only do this if database was ready on startup, otherwise migrator will take care of it
            return firstRunDemoRefresh;
        }

        private static bool IsEmptyDatabase(DbContext context)
        {
            if (context == null) throw new ArgumentNullException("context");
            var numTables = context.Database.SqlQuery<int>(
                "SELECT count(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE='BASE TABLE'");
            bool hasTables = numTables.First() > 0;

            return !hasTables;
        }

        private static bool HasLegacySecurity(DbContext context)
        {
            if (context == null) throw new ArgumentNullException("context");
            var hasLegacy = false;
            try
            {
                var numMembers = context.Database.SqlQuery<int>("select count(*) from aspnet_Membership").First();
                hasLegacy = numMembers > 0;
            }
            // ReSharper disable once EmptyGeneralCatchClause
            catch
            {
                //eat any exception
            }
            return hasLegacy;
        }

        private static bool IsLegacyDatabase(DbContext context)
        {
            if (context == null) throw new ArgumentNullException("context");
            var isLegacy = false;
            try
            {
                var isTable = context.Database.SqlQuery<int>(@"(SELECT COUNT(TABLE_NAME)
                                                                  FROM INFORMATION_SCHEMA.TABLES
                                                                  WHERE TABLE_SCHEMA = 'dbo'
                                                                  AND TABLE_NAME = 'Settings')");
                if (isTable.Any())
                {
                    var it = isTable.First();
                    if (it > 0)
                    {
                        var oldVersion =
                            context.Database.SqlQuery<string>(
                                "select SettingValue from Settings where SettingName = 'Version'");
                        isLegacy = (oldVersion.Any() && oldVersion.First().Equals("2.0.2"));
                    }
                }
            }
            // ReSharper disable once EmptyGeneralCatchClause
            catch
            {
                //eat any exception, we'll assume that if the db exists, but we can't read the settings, then it is an just empty new db
            }
            return isLegacy;
        }
    }
}