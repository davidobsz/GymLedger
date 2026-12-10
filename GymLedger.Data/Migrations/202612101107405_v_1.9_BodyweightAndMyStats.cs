namespace GymLedger.Data.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class v_19_BodyweightAndMyStats : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.UserStats",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        UserId = c.Int(nullable: false),
                        HeightCm = c.Double(),
                        WeightKg = c.Double(),
                        WeightDate = c.DateTime(),
                        BirthYear = c.Int(),
                        Sex = c.Int(nullable: false),
                        TrainingDaysPerWeek = c.Int(),
                        ActivityLevel = c.Int(nullable: false),
                        DateAdded = c.DateTime(),
                        DateModified = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Users", t => t.UserId, cascadeDelete: true)
                .Index(t => t.UserId, unique: true);
            
            AddColumn("dbo.Sets", "BodyweightKg", c => c.Int());
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.UserStats", "UserId", "dbo.Users");
            DropIndex("dbo.UserStats", new[] { "UserId" });
            DropColumn("dbo.Sets", "BodyweightKg");
            DropTable("dbo.UserStats");
        }
    }
}
