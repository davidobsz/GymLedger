namespace GymLedger.Data.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class v_17_Friends : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.FriendSettings",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        UserId = c.Int(nullable: false),
                        ShareActivity = c.Boolean(nullable: false),
                        ShareStrength = c.Boolean(nullable: false),
                        ShareGoals = c.Boolean(nullable: false),
                        ShareBodyweight = c.Boolean(nullable: false),
                        ShareFasting = c.Boolean(nullable: false),
                        DateAdded = c.DateTime(),
                        DateModified = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Users", t => t.UserId, cascadeDelete: true)
                .Index(t => t.UserId);
            
            CreateTable(
                "dbo.Friendships",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        UniqueId = c.String(),
                        RequesterId = c.Int(nullable: false),
                        AddresseeId = c.Int(nullable: false),
                        Status = c.Int(nullable: false),
                        AcceptedDate = c.DateTime(),
                        DateAdded = c.DateTime(),
                        DateModified = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.FriendSettings", "UserId", "dbo.Users");
            DropIndex("dbo.FriendSettings", new[] { "UserId" });
            DropTable("dbo.Friendships");
            DropTable("dbo.FriendSettings");
        }
    }
}
