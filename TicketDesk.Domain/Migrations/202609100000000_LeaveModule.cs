namespace TicketDesk.Domain.Migrations
{
    using System;
    using System.Data.Entity.Migrations;

    /// <summary>
    /// Migration: Creates LeaveApplications and LeaveApprovals tables for the Leave module.
    /// Added: 2026-09-10
    /// </summary>
    public partial class LeaveModule : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.LeaveApplications",
                c => new
                {
                    Id = c.Long(nullable: false, identity: true),
                    EmployeeId = c.String(nullable: false, maxLength: 100),
                    EmployeeName = c.String(nullable: false, maxLength: 200),
                    DepartmentId = c.Int(),
                    DepartmentName = c.String(maxLength: 200),
                    LeaveType = c.String(nullable: false, maxLength: 100),
                    FromDate = c.DateTime(nullable: false, storeType: "date"),
                    ToDate = c.DateTime(nullable: false, storeType: "date"),
                    TotalDays = c.Decimal(nullable: false, precision: 5, scale: 1),
                    Reason = c.String(maxLength: 2000),
                    ContactDuringLeave = c.String(maxLength: 200),
                    Status = c.String(nullable: false, maxLength: 50),
                    CreatedOn = c.DateTime(nullable: false),
                    UpdatedOn = c.DateTime(),
                })
                .PrimaryKey(t => t.Id);

            CreateTable(
                "dbo.LeaveApprovals",
                c => new
                {
                    Id = c.Long(nullable: false, identity: true),
                    LeaveApplicationId = c.Long(nullable: false),
                    ApprovalLevel = c.Int(nullable: false),
                    ApproverId = c.String(nullable: false, maxLength: 450),
                    ApproverName = c.String(nullable: false, maxLength: 200),
                    Action = c.String(nullable: false, maxLength: 20),
                    Comments = c.String(maxLength: 2000),
                    ActionDate = c.DateTime(),
                    CreatedAt = c.DateTime(nullable: false),
                })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.LeaveApplications", t => t.LeaveApplicationId, cascadeDelete: true)
                .Index(t => t.LeaveApplicationId);
        }

        public override void Down()
        {
            DropIndex("dbo.LeaveApprovals", new[] { "LeaveApplicationId" });
            DropForeignKey("dbo.LeaveApprovals", "LeaveApplicationId", "dbo.LeaveApplications");
            DropTable("dbo.LeaveApprovals");
            DropTable("dbo.LeaveApplications");
        }
    }
}
