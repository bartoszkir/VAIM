namespace Marketplace.Persistence.Entities;

public class BundleEntity
{
    public Guid Id { get; set; }

    public string? Name { get; set; }

    public string? Description { get; set; }

    public Guid AuthorId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public bool IsDynamic { get; set; }

    public List<ToolType> ToolTypes { get; set; } = [];

    public ICollection<BundleArtifactEntity> BundleArtifacts { get; set; } = new List<BundleArtifactEntity>();

    public ICollection<BundleTagEntity> BundleTags { get; set; } = new List<BundleTagEntity>();
}
