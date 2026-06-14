using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TestFlow.Domain.Entities;

namespace TestFlow.Infrastructure.Persistence
{
    public class TestFlowDbContext : DbContext
    {
        public TestFlowDbContext(DbContextOptions options) : base(options)
        {
        }
        public DbSet<Assignment> Assignments { get; set; }
        public DbSet<AssignmentTest> AssignmentTests { get; set; }
        public DbSet<Submission> Submissions { get; set; }
        public DbSet<User> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Burada gerekirse Fluent API ile tablo kısıtlamaları eklenebilir
            modelBuilder.Entity<Assignment>().Property(a => a.Title).IsRequired().HasMaxLength(200);
            modelBuilder.Entity<Submission>().Property(s => s.StudentName).IsRequired();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Submission>()
                .HasOne(s => s.StudentUser)
                .WithMany()
                .HasForeignKey(s => s.StudentUserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Assignment>()
                .HasOne(a => a.TeacherUser)
                .WithMany()
                .HasForeignKey(a => a.TeacherUserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<AssignmentTest>(entity =>
            {
                entity.Property(x => x.TestCode).IsRequired();
                entity.Property(x => x.UpdatedAt).IsRequired();

                entity.HasIndex(x => x.AssignmentId).IsUnique();

                entity.HasOne(x => x.Assignment)
                    .WithOne(a => a.AssignmentTest)
                    .HasForeignKey<AssignmentTest>(x => x.AssignmentId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure DateTime properties to be read as UTC
            var utcConverter = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
                v => v,
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

            var nullableUtcConverter = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime?, DateTime?>(
                v => v,
                v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : null);

            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.ClrType == typeof(DateTime))
                    {
                        property.SetValueConverter(utcConverter);
                    }
                    else if (property.ClrType == typeof(DateTime?))
                    {
                        property.SetValueConverter(nullableUtcConverter);
                    }
                }
            }
        }
    }
}
