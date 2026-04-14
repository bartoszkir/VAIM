using Marketplace.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Marketplace.Persistence.EntityTypeConfiguration;

namespace Marketplace.Persistence;

public class MarketplaceContext : DbContext
{
    public const string Schema = "VAIMDB";
    public const string MigrationHistoryTableSchema = "__VAIMMigrationHistory";

    public MarketplaceContext(DbContextOptions<MarketplaceContext> options) : base(options)
    {
    }

    public DbSet<PromptEntity> Prompts => Set<PromptEntity>();
    public DbSet<PromptLikeEntity> PromptLikes => Set<PromptLikeEntity>();
    public DbSet<TagEntity> Tags => Set<TagEntity>();
    public DbSet<PromptTagEntity> PromptTags => Set<PromptTagEntity>();
    public DbSet<BundleEntity> Bundles => Set<BundleEntity>();
    public DbSet<BundleArtifactEntity> BundleArtifacts => Set<BundleArtifactEntity>();
    public DbSet<BundleTagEntity> BundleTags => Set<BundleTagEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.ApplyConfiguration(new PromptConfiguration());
        modelBuilder.ApplyConfiguration(new PromptLikeConfiguration());
        modelBuilder.ApplyConfiguration(new PromptTagConfiguration());
        modelBuilder.ApplyConfiguration(new TagConfiguration());
        modelBuilder.ApplyConfiguration(new BundleConfiguration());
        modelBuilder.ApplyConfiguration(new BundleArtifactConfiguration());
        modelBuilder.ApplyConfiguration(new BundleTagConfiguration());

        base.OnModelCreating(modelBuilder);
    }
}