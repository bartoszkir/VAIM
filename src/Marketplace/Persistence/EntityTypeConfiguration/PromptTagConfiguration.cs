using Microsoft.EntityFrameworkCore;
using Marketplace.Persistence.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Persistence.EntityTypeConfiguration;

internal class PromptTagConfiguration : IEntityTypeConfiguration<PromptTagEntity>
{
    public void Configure(EntityTypeBuilder<PromptTagEntity> builder)
    {
        builder.ToTable("PromptTags");

        builder.HasKey(x => new { x.PromptId, x.TagId });

        builder.HasOne(x => x.Prompt)
               .WithMany(x => x.PromptTags)
               .HasForeignKey(x => x.PromptId);

        builder.HasOne(x => x.Tag)
               .WithMany(x => x.PromptTags)
               .HasForeignKey(x => x.TagId);
    }
}