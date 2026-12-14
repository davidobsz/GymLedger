namespace GymLedger.Data.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class v_14_Goals : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.Goals",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        UserId = c.Int(nullable: false),
                        UniqueId = c.String(),
                        GoalType = c.Int(nullable: false),
                        ExerciseId = c.Int(),
                        TargetSets = c.Int(nullable: false),
                        TargetReps = c.Int(nullable: false),
                        TargetWeight = c.Double(nullable: false),
                        StartValue = c.Double(),
                        CurrentValue = c.Double(),
                        CurrentValueDate = c.DateTime(),
                        TargetDate = c.DateTime(),
                        AchievedDate = c.DateTime(),
                        DateAdded = c.DateTime(),
                        DateModified = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Users", t => t.UserId, cascadeDelete: true)
                .Index(t => t.UserId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.Goals", "UserId", "dbo.Users");
            DropIndex("dbo.Goals", new[] { "UserId" });
            DropTable("dbo.Goals");
        }
    }
}
