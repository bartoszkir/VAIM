using System.IO.Compression;
using System.Text;
using Marketplace.Models;
using Marketplace.Persistence;
using Marketplace.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Services;

public interface IMultiDownloadService
{
    Task<(Stream Stream, string FileName)> DownloadAsync(List<DownloadItem> items, CancellationToken ct = default);
}

internal sealed class MultiDownloadService(MarketplaceContext context) : IMultiDownloadService
{
    public async Task<(Stream Stream, string FileName)> DownloadAsync(List<DownloadItem> items, CancellationToken ct = default)
    {
        var promptIds = items
            .Where(i => i.Type == DownloadItemType.Prompt)
            .Select(i => i.Id)
            .ToList();

        var bundleIds = items
            .Where(i => i.Type == DownloadItemType.Bundle)
            .Select(i => i.Id)
            .ToList();

        var prompts = promptIds.Count > 0
            ? await context.Prompts
                .AsNoTracking()
                .Where(p => promptIds.Contains(p.Id))
                .ToListAsync(ct)
            : [];

        var bundles = bundleIds.Count > 0
            ? await context.Bundles
                .AsNoTracking()
                .Include(b => b.BundleArtifacts).ThenInclude(a => a.Prompt)
                .AsSplitQuery()
                .Where(b => bundleIds.Contains(b.Id))
                .ToListAsync(ct)
            : [];

        return (CreateZip(prompts, bundles), "download.zip");
    }

    private static MemoryStream CreateZip(List<PromptEntity> prompts, List<BundleEntity> bundles)
    {
        var ms = new MemoryStream();
        using (var archive = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var prompt in prompts)
            {
                var entry = archive.CreateEntry(
                    $"prompts/{Sanitize(prompt.Name)}.md",
                    CompressionLevel.Fastest);
                using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
                writer.Write($"# {prompt.Name}\n\n{prompt.Description}\n\n---\n\n{prompt.Content}");
            }

            foreach (var bundle in bundles)
            {
                var bundleFolder = Sanitize(bundle.Name ?? bundle.Id.ToString());
                foreach (var artifact in bundle.BundleArtifacts)
                {
                    var entry = archive.CreateEntry(
                        $"bundles/{bundleFolder}/{Sanitize(artifact.Prompt.Name)}.md",
                        CompressionLevel.Fastest);
                    using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
                    writer.Write($"# {artifact.Prompt.Name}\n\n{artifact.Prompt.Description}\n\n---\n\n{artifact.Prompt.Content}");
                }
            }
        }
        ms.Position = 0;
        return ms;
    }

    private static string Sanitize(string name)
    {
        var safe = string.Concat(name.Split(Path.GetInvalidFileNameChars()));
        return string.IsNullOrWhiteSpace(safe) ? "unnamed" : safe;
    }
}
