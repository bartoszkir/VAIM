using Marketplace.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Persistence.EntityTypeConfiguration;

public class BundleArtifactConfiguration : IEntityTypeConfiguration<BundleArtifactEntity>
{
    public void Configure(EntityTypeBuilder<BundleArtifactEntity> builder)
    {
        builder.ToTable("BundleArtifacts");

        builder.HasKey(x => new { x.BundleId, x.PromptId });

        builder.HasOne(x => x.Bundle)
               .WithMany(x => x.BundleArtifacts)
               .HasForeignKey(x => x.BundleId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Prompt)
               .WithMany()
               .HasForeignKey(x => x.PromptId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
