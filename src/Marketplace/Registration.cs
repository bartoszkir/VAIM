using Marketplace.Clients;
using Marketplace.Clients;
using Marketplace.Configurations;
using Marketplace.Infrastructure;
using Marketplace.Persistence;
using Marketplace.Prompts;
using Marketplace.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Marketplace;

public static class Registration
{
    public static IServiceCollection AddMarketplace(this IServiceCollection services)
    {
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();

        services.AddConfigurationOptions();

        services.AddDbContext<MarketplaceContext>((serviceProvider, options) =>
        {
            options.UseSqlServer(
                serviceProvider.GetRequiredService<IOptions<ConnectionStringsConfiguration>>().Value.DatabaseConnection,
                x =>
                {
                    x.MigrationsHistoryTable(MarketplaceContext.MigrationHistoryTableSchema,
                                             MarketplaceContext.Schema);
                    x.CommandTimeout(3600);
                });
        });

        services.AddScoped<IPromptService, PromptService>();
        services.AddScoped<ITagService, TagService>();
        services.AddScoped<IBundleService, BundleService>();
        services.AddScoped<ISearchService, SearchService>();
        services.AddScoped<IMultiDownloadService, MultiDownloadService>();
        services.AddScoped<IPromptParserPromptBuilder, PromptParserPromptBuilder>();
        services.AddScoped<IBundleGeneratorPromptBuilder, BundleGeneratorPromptBuilder>();
        services.AddScoped<ISearchPromptBuilder, SearchPromptBuilder>();
        services.AddScoped<IPromptParserClient, AzurePromptParserClient>();
        services.AddScoped<IBundleGeneratorClient, AzureBundleGeneratorClient>();
        services.AddScoped<IAiSearchClient, AzureAiSearchClient>();

        return services;
    }

    private static void AddConfigurationOptions(this IServiceCollection services)
    {
        services.AddOptions<ConnectionStringsConfiguration>()
                .BindConfiguration(ConnectionStringsConfiguration.SectionName)
                .ValidateOnStart();

        services.AddOptions<OpenApiConfiguration>()
                .BindConfiguration(OpenApiConfiguration.SectionName)
                .ValidateOnStart();
    }
}

    