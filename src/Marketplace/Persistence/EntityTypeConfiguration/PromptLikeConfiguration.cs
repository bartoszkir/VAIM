using Microsoft.EntityFrameworkCore;
using Marketplace.Persistence.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Persistence.EntityTypeConfiguration;

internal class PromptLikeConfiguration : IEntityTypeConfiguration<PromptLikeEntity>
{
    public void Configure(EntityTypeBuilder<PromptLikeEntity> builder)
    {
        builder.ToTable("PromptLikes");

        builder.HasKey(x => new { x.PromptId, x.UserId });

        builder.Property(x => x.CreatedAt)
               .IsRequired();

        builder.HasOne(x => x.Prompt)
               .WithMany(x => x.Likes)
               .HasForeignKey(x => x.PromptId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}