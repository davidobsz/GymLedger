using GymLedger.Models;
using GymLedger.Models.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Data
{
    public class DataContext : DbContext
    {
        public DataContext() : base("GymLedger") 
        {
            
        }

        // public DbSet<Model> TableName { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Set> Sets { get; set; }
        public DbSet<Session> Sessions { get; set; }
        public DbSet<Exercise> Exercises { get; set; }
        public DbSet<PreviousLogin> PreviousLogins { get; set; }
        public DbSet<PreviousPassword> PreviousPasswords { get; set; }
        public DbSet<OneRepMax> OneRepMaxes { get; set; }
        public DbSet<Goal> Goals { get; set; }
        public DbSet<Fast> Fasts { get; set; }
        public DbSet<Friendship> Friendships { get; set; }
        public DbSet<FriendSettings> FriendSettings { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<BlockedUser> BlockedUsers { get; set; }
        public DbSet<Kudos> Kudos { get; set; }
        public DbSet<GoalKudos> GoalKudos { get; set; }
        public DbSet<UserStats> UserStats { get; set; }
        public DbSet<CardioActivity> CardioActivities { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Looked up by hash on every refresh
            modelBuilder.Entity<RefreshToken>().Property(t => t.TokenHash).IsRequired().HasMaxLength(64);
            modelBuilder.Entity<RefreshToken>().Property(t => t.ReplacedByHash).HasMaxLength(64);
            modelBuilder.Entity<RefreshToken>().Property(t => t.Stamp).HasMaxLength(64);
            modelBuilder.Entity<RefreshToken>().Property(t => t.CreatedByIp).HasMaxLength(64);
            modelBuilder.Entity<RefreshToken>().HasIndex(t => t.TokenHash).IsUnique();

            modelBuilder.Entity<BlockedUser>().HasIndex(b => new { b.BlockerId, b.BlockedId }).IsUnique();

            // One reaction per friend per session
            modelBuilder.Entity<Kudos>().Property(k => k.Reaction).IsRequired().HasMaxLength(16);
            modelBuilder.Entity<Kudos>().HasIndex(k => new { k.SessionId, k.UserId }).IsUnique();
            modelBuilder.Entity<Kudos>().HasIndex(k => k.UserId);

            // And per friend per goal
            modelBuilder.Entity<GoalKudos>().Property(k => k.Reaction).IsRequired().HasMaxLength(16);
            modelBuilder.Entity<GoalKudos>().HasIndex(k => new { k.GoalId, k.UserId }).IsUnique();
            modelBuilder.Entity<GoalKudos>().HasIndex(k => k.UserId);

            // My Stats: one row per user
            modelBuilder.Entity<UserStats>().HasIndex(s => s.UserId).IsUnique();

            // Cardio: listed per user, newest first
            modelBuilder.Entity<CardioActivity>().Property(c => c.UniqueId).HasMaxLength(32);
            modelBuilder.Entity<CardioActivity>().Property(c => c.Name).HasMaxLength(60);
            modelBuilder.Entity<CardioActivity>().Property(c => c.Notes).HasMaxLength(1000);
            modelBuilder.Entity<CardioActivity>().Property(c => c.BestEfforts).HasMaxLength(400);
            modelBuilder.Entity<CardioActivity>().HasIndex(c => new { c.UserId, c.StartTime });
            modelBuilder.Entity<CardioActivity>().HasIndex(c => c.UniqueId);

            // Every signed-in request looks the user up by name. nvarchar(max) can't be indexed, so cap it
            // (new names are 3 to 30 characters and the login form already refuses anything over 100).
            modelBuilder.Entity<User>().Property(u => u.Username).HasMaxLength(100);
            modelBuilder.Entity<User>().HasIndex(u => u.Username);

            // Lists and charts read one user's rows by date
            modelBuilder.Entity<Session>().HasIndex(s => new { s.UserId, s.Date });
            modelBuilder.Entity<OneRepMax>().HasIndex(o => new { o.UserId, o.Date });
            modelBuilder.Entity<PreviousLogin>().HasIndex(l => new { l.UserId, l.LoginDate });
            modelBuilder.Entity<Fast>().HasIndex(f => new { f.UserId, f.StartTime });

            // Friend lists look up both sides of a friendship
            modelBuilder.Entity<Friendship>().HasIndex(f => f.RequesterId);
            modelBuilder.Entity<Friendship>().HasIndex(f => f.AddresseeId);
        }
    }
}
