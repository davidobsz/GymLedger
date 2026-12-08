namespace GymLedger.Data.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class v_15_OneRepMaxIncludeInGoals : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.OneRepMaxes", "IncludeInGoals", c => c.Boolean(nullable: false));
        }
        
        public override void Down()
        {
            DropColumn("dbo.OneRepMaxes", "IncludeInGoals");
        }
    }
}
