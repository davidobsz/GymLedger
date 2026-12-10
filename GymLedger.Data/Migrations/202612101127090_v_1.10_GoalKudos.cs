namespace GymLedger.Data.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class v_110_GoalKudos : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.GoalKudos",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        GoalId = c.Int(nullable: false),
                        UserId = c.Int(nullable: false),
                        Reaction = c.String(nullable: false, maxLength: 16),
                        DateAdded = c.DateTime(),
                        DateModified = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Goals", t => t.GoalId, cascadeDelete: true)
                .Index(t => new { t.GoalId, t.UserId }, unique: true)
                .Index(t => t.UserId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.GoalKudos", "GoalId", "dbo.Goals");
            DropIndex("dbo.GoalKudos", new[] { "UserId" });
            DropIndex("dbo.GoalKudos", new[] { "GoalId", "UserId" });
            DropTable("dbo.GoalKudos");
        }
    }
}
