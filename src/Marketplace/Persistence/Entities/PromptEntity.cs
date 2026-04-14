namespace Marketplace.Persistence.Entities;

public class PromptEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string Content { get; set; } = null!;

    public Guid AuthorId { get; set; }

    public bool IsPublic { get; set; }

    public PromptType Type { get; set; }

    public List<ToolType> ToolTypes { get; set; } = [];

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public ICollection<PromptTagEntity> PromptTags { get; set; } = new List<PromptTagEntity>();

    public ICollection<PromptLikeEntity> Likes { get; set; } = new List<PromptLikeEntity>();
}