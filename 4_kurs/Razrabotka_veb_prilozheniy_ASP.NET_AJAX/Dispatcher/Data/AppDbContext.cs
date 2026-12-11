using Dispatcher.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Data;

public class AppDbContext : IdentityDbContext<AppUser, IdentityRole, string>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Service> Services => Set<Service>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<IncidentComment> IncidentComments => Set<IncidentComment>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<IncidentTag> IncidentTags => Set<IncidentTag>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(b =>
        {
            b.Property(u => u.FullName).HasMaxLength(100).IsRequired();
            b.Property(u => u.AvatarUrl).HasMaxLength(300);
            b.HasIndex(u => u.Email);
        });

        builder.Entity<Service>(b =>
        {
            b.Property(s => s.Name).HasMaxLength(100).IsRequired();
            b.Property(s => s.Description).HasMaxLength(500);
            b.HasIndex(s => s.Name).IsUnique();

            b.HasOne(s => s.Owner)
                .WithMany()
                .HasForeignKey(s => s.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Incident>(b =>
        {
            b.Property(i => i.Title).HasMaxLength(150).IsRequired();
            b.Property(i => i.Description).HasMaxLength(2000);

            b.HasIndex(i => i.Status);
            b.HasIndex(i => i.CreatedAt);

            b.HasOne(i => i.Service)
                .WithMany(s => s.Incidents)
                .HasForeignKey(i => i.ServiceId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(i => i.CreatedBy)
                .WithMany(u => u.CreatedIncidents)
                .HasForeignKey(i => i.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<IncidentComment>(b =>
        {
            b.Property(c => c.Content).HasMaxLength(1000).IsRequired();
            b.HasIndex(c => c.CreatedAt);

            b.HasOne(c => c.Incident)
                .WithMany(i => i.Comments)
                .HasForeignKey(c => c.IncidentId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(c => c.Author)
                .WithMany(u => u.Comments)
                .HasForeignKey(c => c.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Tag>(b =>
        {
            b.Property(t => t.Name).HasMaxLength(40).IsRequired();
            b.HasIndex(t => t.Name).IsUnique();
        });

        builder.Entity<IncidentTag>(b =>
        {
            b.HasKey(it => new { it.IncidentId, it.TagId });

            b.HasOne(it => it.Incident)
                .WithMany(i => i.IncidentTags)
                .HasForeignKey(it => it.IncidentId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(it => it.Tag)
                .WithMany(t => t.IncidentTags)
                .HasForeignKey(it => it.TagId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Notification>(b =>
        {
            b.Property(n => n.Message).HasMaxLength(200).IsRequired();
            b.HasIndex(n => n.CreatedAt);
            b.HasIndex(n => new { n.UserId, n.IsRead });

            b.HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(n => n.Incident)
                .WithMany()
                .HasForeignKey(n => n.IncidentId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
