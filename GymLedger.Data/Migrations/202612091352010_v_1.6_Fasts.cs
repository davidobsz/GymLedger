namespace GymLedger.Data.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class v_16_Fasts : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.Fasts",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        UserId = c.Int(nullable: false),
                        UniqueId = c.String(),
                        Name = c.String(),
                        TargetHours = c.Int(nullable: false),
                        StartTime = c.DateTime(nullable: false),
                        EndTime = c.DateTime(),
                        DateAdded = c.DateTime(),
                        DateModified = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Users", t => t.UserId, cascadeDelete: true)
                .Index(t => t.UserId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.Fasts", "UserId", "dbo.Users");
            DropIndex("dbo.Fasts", new[] { "UserId" });
            DropTable("dbo.Fasts");
        }
    }
}
