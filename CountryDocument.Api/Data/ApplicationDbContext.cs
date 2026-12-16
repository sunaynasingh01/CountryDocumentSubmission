
using Microsoft.EntityFrameworkCore;
using CountryDocument.Api.Models;

namespace CountryDocument.Api.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Country> Countries { get; set; }

        public DbSet<User> Users { get; set; }

        public DbSet<Submission> Submissions { get; set; }

        public DbSet<DocumentSnapShot> DocumentSnapShots { get; set; }

        public DbSet<AuditLog> AuditLogs { get; set; }

        public DbSet<Distribution> Distributions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Country - User
            modelBuilder.Entity<User>()
                .HasOne(u => u.Country)
                .WithMany(c => c.Users)
                .HasForeignKey(u => u.CountryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Country - Submission
            modelBuilder.Entity<Submission>()
                .HasOne(s => s.Country)
                .WithMany(c => c.Submissions)
                .HasForeignKey(s => s.CountryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Submission - Created By User
            modelBuilder.Entity<Submission>()
                .HasOne(s => s.CreatedByUser)
                .WithMany()
                .HasForeignKey(s => s.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Submission - Assigned Reviewer
            modelBuilder.Entity<Submission>()
                .HasOne(s => s.AssignedReviewer)
                .WithMany()
                .HasForeignKey(s => s.AssignedReviewerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Submission - Document Snapshots
            modelBuilder.Entity<DocumentSnapShot>()
                .HasOne(d => d.Submission)
                .WithMany(s => s.DocumentSnapshots)
                .HasForeignKey(d => d.SubmissionId)
                .OnDelete(DeleteBehavior.Restrict);

            // Audit Log - User
            modelBuilder.Entity<AuditLog>()
                .HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Audit Log - Submission
            modelBuilder.Entity<AuditLog>()
                .HasOne(a => a.Submission)
                .WithMany()
                .HasForeignKey(a => a.SubmissionId)
                .OnDelete(DeleteBehavior.Restrict);

            // Distribution - Submission
            modelBuilder.Entity<Distribution>()
                .HasOne(d => d.Submission)
                .WithOne()
                .HasForeignKey<Distribution>(d => d.SubmissionId)
                .OnDelete(DeleteBehavior.Restrict);

            // Distribution - Distributed By User
            modelBuilder.Entity<Distribution>()
                .HasOne(d => d.DistributedByUser)
                .WithMany()
                .HasForeignKey(d => d.DistributedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

           
            // Document Snapshot - Uploaded By User
            modelBuilder.Entity<DocumentSnapShot>()
                .HasOne(d => d.UploadedByUser)
                .WithMany()
                .HasForeignKey(d => d.UploadedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Unique constraints
            modelBuilder.Entity<Country>()
                .HasIndex(c => c.Code)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<DocumentSnapShot>()
                .HasIndex(d => new { d.SubmissionId, d.VersionNumber })
                .IsUnique();

            modelBuilder.Entity<Distribution>()
                .HasIndex(d => d.SubmissionId)
                .IsUnique();
        }
    }

   

    }