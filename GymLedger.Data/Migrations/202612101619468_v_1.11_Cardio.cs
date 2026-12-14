namespace GymLedger.Data.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class v_111_Cardio : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.CardioActivities",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        UserId = c.Int(nullable: false),
                        UniqueId = c.String(maxLength: 32),
                        Type = c.Int(nullable: false),
                        Name = c.String(maxLength: 60),
                        StartTime = c.DateTime(nullable: false),
                        DurationSeconds = c.Int(nullable: false),
                        DistanceKm = c.Double(),
                        AvgHeartRate = c.Int(),
                        MaxHeartRate = c.Int(),
                        ElevationGainM = c.Int(),
                        Notes = c.String(maxLength: 1000),
                        IsGpsTracked = c.Boolean(nullable: false),
                        RouteJson = c.String(),
                        BestEfforts = c.String(maxLength: 400),
                        DateAdded = c.DateTime(),
                        DateModified = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Users", t => t.UserId, cascadeDelete: true)
                .Index(t => new { t.UserId, t.StartTime })
                .Index(t => t.UniqueId);
            
            // Existing friends keep sharing by default, like the other switches (a plain bool column would start everyone at false)
            AddColumn("dbo.FriendSettings", "ShareCardio", c => c.Boolean(nullable: false, defaultValue: true));
            AddColumn("dbo.UserStats", "RestingHeartRate", c => c.Int());
            AddColumn("dbo.UserStats", "MaxHeartRate", c => c.Int());
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.CardioActivities", "UserId", "dbo.Users");
            DropIndex("dbo.CardioActivities", new[] { "UniqueId" });
            DropIndex("dbo.CardioActivities", new[] { "UserId", "StartTime" });
            DropColumn("dbo.UserStats", "MaxHeartRate");
            DropColumn("dbo.UserStats", "RestingHeartRate");
            DropColumn("dbo.FriendSettings", "ShareCardio");
            DropTable("dbo.CardioActivities");
        }
    }
}
