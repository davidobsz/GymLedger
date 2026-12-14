namespace GymLedger.Data.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class v_18_SecurityAndSocial : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.BlockedUsers",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        BlockerId = c.Int(nullable: false),
                        BlockedId = c.Int(nullable: false),
                        DateAdded = c.DateTime(),
                        DateModified = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => new { t.BlockerId, t.BlockedId }, unique: true);
            
            CreateTable(
                "dbo.Kudos",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        SessionId = c.Int(nullable: false),
                        UserId = c.Int(nullable: false),
                        Reaction = c.String(nullable: false, maxLength: 16),
                        DateAdded = c.DateTime(),
                        DateModified = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Sessions", t => t.SessionId, cascadeDelete: true)
                .Index(t => new { t.SessionId, t.UserId }, unique: true)
                .Index(t => t.UserId);
            
            CreateTable(
                "dbo.RefreshTokens",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        UserId = c.Int(nullable: false),
                        TokenHash = c.String(nullable: false, maxLength: 64),
                        ExpiresUtc = c.DateTime(nullable: false),
                        RevokedUtc = c.DateTime(),
                        ReplacedByHash = c.String(maxLength: 64),
                        Stamp = c.String(maxLength: 64),
                        CreatedByIp = c.String(maxLength: 64),
                        DateAdded = c.DateTime(),
                        DateModified = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Users", t => t.UserId, cascadeDelete: true)
                .Index(t => t.UserId)
                .Index(t => t.TokenHash, unique: true);
            
            AddColumn("dbo.Users", "SecurityVersion", c => c.Int(nullable: false));
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.RefreshTokens", "UserId", "dbo.Users");
            DropForeignKey("dbo.Kudos", "SessionId", "dbo.Sessions");
            DropIndex("dbo.RefreshTokens", new[] { "TokenHash" });
            DropIndex("dbo.RefreshTokens", new[] { "UserId" });
            DropIndex("dbo.Kudos", new[] { "UserId" });
            DropIndex("dbo.Kudos", new[] { "SessionId", "UserId" });
            DropIndex("dbo.BlockedUsers", new[] { "BlockerId", "BlockedId" });
            DropColumn("dbo.Users", "SecurityVersion");
            DropTable("dbo.RefreshTokens");
            DropTable("dbo.Kudos");
            DropTable("dbo.BlockedUsers");
        }
    }
}
