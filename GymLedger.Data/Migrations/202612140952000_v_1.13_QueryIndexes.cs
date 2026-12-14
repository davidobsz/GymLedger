namespace GymLedger.Data.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class v_113_QueryIndexes : DbMigration
    {
        public override void Up()
        {
            DropIndex("dbo.OneRepMaxes", new[] { "UserId" });
            DropIndex("dbo.PreviousLogins", new[] { "UserId" });
            DropIndex("dbo.Sessions", new[] { "UserId" });
            DropIndex("dbo.Fasts", new[] { "UserId" });
            AlterColumn("dbo.Users", "Username", c => c.String(nullable: false, maxLength: 100));
            CreateIndex("dbo.Users", "Username");
            CreateIndex("dbo.OneRepMaxes", new[] { "UserId", "Date" });
            CreateIndex("dbo.PreviousLogins", new[] { "UserId", "LoginDate" });
            CreateIndex("dbo.Sessions", new[] { "UserId", "Date" });
            CreateIndex("dbo.Fasts", new[] { "UserId", "StartTime" });
            CreateIndex("dbo.Friendships", "RequesterId");
            CreateIndex("dbo.Friendships", "AddresseeId");
        }
        
        public override void Down()
        {
            DropIndex("dbo.Friendships", new[] { "AddresseeId" });
            DropIndex("dbo.Friendships", new[] { "RequesterId" });
            DropIndex("dbo.Fasts", new[] { "UserId", "StartTime" });
            DropIndex("dbo.Sessions", new[] { "UserId", "Date" });
            DropIndex("dbo.PreviousLogins", new[] { "UserId", "LoginDate" });
            DropIndex("dbo.OneRepMaxes", new[] { "UserId", "Date" });
            DropIndex("dbo.Users", new[] { "Username" });
            AlterColumn("dbo.Users", "Username", c => c.String(nullable: false));
            CreateIndex("dbo.Fasts", "UserId");
            CreateIndex("dbo.Sessions", "UserId");
            CreateIndex("dbo.PreviousLogins", "UserId");
            CreateIndex("dbo.OneRepMaxes", "UserId");
        }
    }
}
