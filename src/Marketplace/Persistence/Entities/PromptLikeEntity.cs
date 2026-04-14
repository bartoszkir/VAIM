namespace Marketplace.Persistence.Entities;

public class PromptLikeEntity
{
    public Guid PromptId { get; set; }

    public Guid UserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public PromptEntity Prompt { get; set; } = null!;
}