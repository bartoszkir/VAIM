using Marketplace.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Persistence.EntityTypeConfiguration;

public class BundleConfiguration : IEntityTypeConfiguration<BundleEntity>
{
    public void Configure(EntityTypeBuilder<BundleEntity> builder)
    {
        builder.ToTable("Bundles");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
               .HasMaxLength(200);

        builder.Property(x => x.Description)
               .HasMaxLength(1000);

        builder.Property(x => x.AuthorId)
               .IsRequired();

        builder.Property(x => x.CreatedAt)
               .IsRequired();

        builder.Property(x => x.IsDynamic)
               .IsRequired();

        builder.PrimitiveCollection(x => x.ToolTypes)
               .ElementType()
               .HasConversion<string>()
               .HasMaxLength(50);

        builder.HasIndex(x => x.AuthorId);
        builder.HasIndex(x => x.CreatedAt);
    }
}
