using Marketplace.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Persistence.EntityTypeConfiguration;

public class BundleTagConfiguration : IEntityTypeConfiguration<BundleTagEntity>
{
    public void Configure(EntityTypeBuilder<BundleTagEntity> builder)
    {
        builder.ToTable("BundleTags");

        builder.HasKey(x => new { x.BundleId, x.TagId });

        builder.HasOne(x => x.Bundle)
               .WithMany(x => x.BundleTags)
               .HasForeignKey(x => x.BundleId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Tag)
               .WithMany()
               .HasForeignKey(x => x.TagId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
