namespace Marketplace.Persistence.Entities;

public class PromptTagEntity
{
    public Guid PromptId { get; set; }

    public Guid TagId { get; set; }

    public PromptEntity Prompt { get; set; } = null!;

    public TagEntity Tag { get; set; } = null!;
}