using Microsoft.EntityFrameworkCore;
using SentimentFeedbackApi.Models;

namespace SentimentFeedbackApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<FeedbackForm> FeedbackForms { get; set; }

    public DbSet<FeedbackEntry> FeedbackEntries { get; set; }

    public DbSet<AuditLog> AuditLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FeedbackForm>()
            .HasMany(f => f.Entries)
            .WithOne(e => e.Form)
            .HasForeignKey(e => e.FormId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
