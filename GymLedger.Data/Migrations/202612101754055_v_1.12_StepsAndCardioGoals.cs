namespace GymLedger.Data.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class v_112_StepsAndCardioGoals : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.CardioActivities", "Steps", c => c.Int());
            AddColumn("dbo.Goals", "CardioType", c => c.Int());
            AddColumn("dbo.Goals", "TargetMeters", c => c.Int());
        }
        
        public override void Down()
        {
            DropColumn("dbo.Goals", "TargetMeters");
            DropColumn("dbo.Goals", "CardioType");
            DropColumn("dbo.CardioActivities", "Steps");
        }
    }
}
