using Microsoft.EntityFrameworkCore;
using Vyro.BuildingBlocks.Persistence;
using Vyro.Modules.Moderation.Domain;

namespace Vyro.Modules.Moderation.Infrastructure;

public sealed class ModerationDbContext(DbContextOptions<ModerationDbContext> options)
    : ModuleDbContext(options)
{
    public const string SchemaName = "moderation";

    protected override string Schema => SchemaName;

    public DbSet<ContentReport> Reports => Set<ContentReport>();
    public DbSet<ModerationAction> Actions => Set<ModerationAction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ContentReport>(e =>
        {
            e.ToTable("content_reports");
            e.HasKey(x => x.Id);
            e.Property(x => x.TargetType).HasMaxLength(20).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(80).IsRequired();
            e.Property(x => x.Details).HasMaxLength(1000);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.HasIndex(x => new { x.Status, x.CreatedAtUtc });
        });

        modelBuilder.Entity<ModerationAction>(e =>
        {
            e.ToTable("moderation_actions");
            e.HasKey(x => x.Id);
            e.Property(x => x.TargetType).HasMaxLength(20).IsRequired();
            e.Property(x => x.Action).HasMaxLength(30).IsRequired();
            e.Property(x => x.Note).HasMaxLength(1000);
            e.HasIndex(x => x.TargetId);
        });
    }
}
