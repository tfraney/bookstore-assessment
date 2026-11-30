using System.Net.Http.Headers;
using BookStore.Application.Abstractions.Catalog;
using BookStore.Application.Abstractions.Persistence;
using BookStore.Infrastructure.Catalog.OpenLibrary;
using BookStore.Infrastructure.Persistence;
using BookStore.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BookStore.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);

        AddPersistence(services, configuration);
        AddOpenLibrary(services, configuration);

        return services;
    }

    private static void AddPersistence(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("BookStore")
                               ?? throw new InvalidOperationException("Connection string 'BookStore' is missing.");

        services.AddDbContext<BookStoreDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IBookStoreDbContext>(sp => sp.GetRequiredService<BookStoreDbContext>());
        services.AddScoped<IBookStatistics, BookStatistics>();
        services.AddScoped<BookSeeder>();
    }

    private static void AddOpenLibrary(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OpenLibraryOptions>()
            .Bind(configuration.GetSection(OpenLibraryOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // The resilience pipeline is built at registration time, so read the timeout now.
        var timeoutSeconds = configuration.GetSection(OpenLibraryOptions.SectionName)
            .Get<OpenLibraryOptions>()?.TimeoutSeconds ?? new OpenLibraryOptions().TimeoutSeconds;

        services
            .AddHttpClient<IBookCatalog, OpenLibraryClient>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<OpenLibraryOptions>>().Value;
                client.BaseAddress = new Uri(options.BaseUrl);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            })
            .AddStandardResilienceHandler(resilience =>
            {
                // One quick retry for transient errors, bounded by an overall timeout,
                // so a slow Open Library cannot hold a request open for long.
                var total = TimeSpan.FromSeconds(timeoutSeconds);
                resilience.TotalRequestTimeout.Timeout = total;
                resilience.AttemptTimeout.Timeout = total / 2;
                resilience.Retry.MaxRetryAttempts = 1;
                resilience.Retry.Delay = TimeSpan.FromMilliseconds(250);
                resilience.CircuitBreaker.SamplingDuration = total * 2;
            });
    }
}
