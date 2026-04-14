using System.ComponentModel.DataAnnotations;

namespace Marketplace.Models;

public sealed record MultiDownloadRequest(
    [Required, MinLength(1)] List<DownloadItem> Items);

public sealed record DownloadItem(
    [Required] Guid Id,
    [Required] DownloadItemType Type);

public enum DownloadItemType
{
    Prompt = 1,
    Bundle = 2
}
