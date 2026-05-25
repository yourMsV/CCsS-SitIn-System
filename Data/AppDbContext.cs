using Microsoft.EntityFrameworkCore;
using SitIn.Models;

namespace SitIn.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        public DbSet<Student> Students { get; set; }
        public DbSet<SitInRecord> SitInRecords { get; set; }
        public DbSet<Announcement> Announcements { get; set; }
        public DbSet<LabRule> LabRules { get; set; }
        public DbSet<Feedback> Feedbacks { get; set; }
        public DbSet<PointRecord> PointRecords { get; set; }
        public DbSet<Reservation> Reservations { get; set; }
        public DbSet<PcOverride> PcOverrides { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Admin seed account
            modelBuilder.Entity<Student>().HasData(new Student
            {
                IdNumber = "admin",
                FirstName = "Admin",
                LastName = "CCS",
                Email = "admin@ccs.edu",
                Course = "Admin",
                YearLevel = "0",
                Password = "admin123",
                SitInCredits = 999,
            });

            // FK: SitInRecord -> Student
            modelBuilder.Entity<SitInRecord>()
                .HasOne(r => r.Student)
                .WithMany()
                .HasForeignKey(r => r.IdNumber)
                .OnDelete(DeleteBehavior.Cascade);

            // FK: Feedback -> SitInRecord
            modelBuilder.Entity<Feedback>()
                .HasOne(f => f.SitInRecord)
                .WithMany()
                .HasForeignKey(f => f.SitInRecordId)
                .OnDelete(DeleteBehavior.Cascade);

            // FK: PointRecord -> Student
            modelBuilder.Entity<PointRecord>()
                .HasOne(p => p.Student)
                .WithMany()
                .HasForeignKey(p => p.IdNumber)
                .OnDelete(DeleteBehavior.Cascade);

            // FK: PointRecord -> SitInRecord (no cascade to avoid multi-path issue)
            modelBuilder.Entity<PointRecord>()
                .HasOne(p => p.SitInRecord)
                .WithMany()
                .HasForeignKey(p => p.SitInRecordId)
                .OnDelete(DeleteBehavior.NoAction);

            // FK: Reservation -> Student
            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.Student)
                .WithMany()
                .HasForeignKey(r => r.IdNumber)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
