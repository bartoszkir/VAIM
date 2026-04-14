using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using UserIdentity.Configurations;
using Veracity.Common.Authentication;
using Veracity.Common.OAuth.Providers;

namespace UserIdentity;

public static class Registration
{
    public static IServiceCollection AddUserIdentity(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<VeracityConfiguration>(configuration.GetSection(VeracityConfiguration.SectionName));
        
        services.AddVeracity(configuration)
                .AddSingleton<IDistributedCache>(
                    new MemoryDistributedCache(
                        new OptionsWrapper<MemoryDistributedCacheOptions>(new MemoryDistributedCacheOptions())))
                .Configure<CookiePolicyOptions>(options =>
                {
                    options.CheckConsentNeeded = _ => false;
                    options.MinimumSameSitePolicy = SameSiteMode.None;
                    options.Secure = CookieSecurePolicy.Always;
                })
                .AddVeracityServices(configuration["Veracity:MyServicesApi"])
                .AddAuthentication(sharedOptions =>
                {
                    sharedOptions.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                    sharedOptions.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
                })
                .AddVeracityAuthentication(configuration)
                .AddCookie(options =>
                {
                    options.Cookie.SameSite = SameSiteMode.None;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                    options.Cookie.IsEssential = true;
                    options.Cookie.HttpOnly = true;
                });

        return services;
    }
}