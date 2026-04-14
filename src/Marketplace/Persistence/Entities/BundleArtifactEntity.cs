namespace Marketplace.Persistence.Entities;

public class BundleArtifactEntity
{
    public Guid BundleId { get; set; }

    public Guid PromptId { get; set; }

    public BundleEntity Bundle { get; set; } = null!;

    public PromptEntity Prompt { get; set; } = null!;
}
