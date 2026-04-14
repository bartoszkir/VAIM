using Marketplace.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Persistence.EntityTypeConfiguration;

public class PromptConfiguration : IEntityTypeConfiguration<PromptEntity>
{
    public void Configure(EntityTypeBuilder<PromptEntity> builder)
    {
        builder.ToTable("Prompts");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
               .IsRequired()
               .HasMaxLength(200);

        builder.Property(x => x.Description)
               .HasMaxLength(1000);

        builder.Property(x => x.Content)
               .IsRequired()
               .HasColumnType("nvarchar(max)");

        builder.Property(x => x.AuthorId)
               .IsRequired();

        builder.Property(x => x.Type)
               .IsRequired()
               .HasConversion<string>()
               .HasMaxLength(50);

        builder.PrimitiveCollection(x => x.ToolTypes)
               .ElementType()
               .HasConversion<string>()
               .HasMaxLength(50);

        builder.Property(x => x.CreatedAt)
               .IsRequired();

        builder.HasIndex(x => x.AuthorId);
        builder.HasIndex(x => x.CreatedAt);
    }
}