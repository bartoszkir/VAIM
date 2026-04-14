namespace Marketplace.Persistence.Entities;

public class BundleTagEntity
{
    public Guid BundleId { get; set; }

    public Guid TagId { get; set; }

    public BundleEntity Bundle { get; set; } = null!;

    public TagEntity Tag { get; set; } = null!;
}
