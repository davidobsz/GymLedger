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
    }
}
