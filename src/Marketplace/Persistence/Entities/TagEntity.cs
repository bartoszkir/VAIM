namespace Marketplace.Persistence.Entities;

public class TagEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;

    public ICollection<PromptTagEntity> PromptTags { get; set; } = new List<PromptTagEntity>();
}
