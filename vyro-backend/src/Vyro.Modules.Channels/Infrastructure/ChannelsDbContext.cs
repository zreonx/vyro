using Microsoft.EntityFrameworkCore;
using Vyro.BuildingBlocks.Persistence;
using Vyro.Modules.Channels.Domain;

namespace Vyro.Modules.Channels.Infrastructure;

public sealed class ChannelsDbContext(DbContextOptions<ChannelsDbContext> options)
    : ModuleDbContext(options)
{
    public const string SchemaName = "channels";

    protected override string Schema => SchemaName;

    public DbSet<Channel> Channels => Set<Channel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Channel>(entity =>
        {
            entity.ToTable("channels");
            entity.HasKey(c => c.Id);

            entity.Property(c => c.Handle).HasMaxLength(60).IsRequired();
            entity.Property(c => c.NormalizedHandle).HasMaxLength(60).IsRequired();
            entity.Property(c => c.Name).HasMaxLength(100).IsRequired();
            entity.Property(c => c.Description).HasMaxLength(2000);
            entity.Property(c => c.AvatarUrl).HasMaxLength(500);
            entity.Property(c => c.BannerUrl).HasMaxLength(500);

            entity.HasIndex(c => c.NormalizedHandle).IsUnique();
            entity.HasIndex(c => c.OwnerUserId);
        });
    }
}
