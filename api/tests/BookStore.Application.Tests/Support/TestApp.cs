using BookStore.Application.Abstractions.Catalog;
using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Abstractions.Persistence;
using BookStore.Domain.Books;
using BookStore.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BookStore.Application.Tests.Support;

/// <summary>
/// Runs requests through the real mediator pipeline (validation included)
/// against a real in-memory SQLite database. Only Open Library is faked.
/// </summary>
public sealed class TestApp : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _provider;

    public TestApp()
    {
        // The in-memory database lives as long as this connection stays open.
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddSingleton(TimeProvider.System);
        services.AddDbContext<BookStoreDbContext>(options => options.UseSqlite(_connection));
        services.AddScoped<IBookStoreDbContext>(sp => sp.GetRequiredService<BookStoreDbContext>());
        services.AddScoped<IBookStatistics, BookStatistics>();
        services.AddSingleton<IBookCatalog>(Catalog);
        _provider = services.BuildServiceProvider();

        using var scope = _provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<BookStoreDbContext>().Database.EnsureCreated();
    }

    public FakeBookCatalog Catalog { get; } = new();

    /// <summary>Sends a request in its own DI scope, like one HTTP request.</summary>
    public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    public async Task<Book> AddBookDirectly(
        string key,
        string title,
        Genre genre = Genre.Fiction,
        decimal price = 10m,
        string? isbn = null)
    {
        var book = Book.Create(
            new BibliographicInfo(title, "Some Author", isbn, 2000, null, key),
            genre,
            price,
            stock: 1,
            description: null,
            DateTime.UtcNow);

        await using var scope = _provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BookStoreDbContext>();
        db.Books.Add(book);
        await db.SaveChangesAsync();
        return book;
    }

    public async Task<int> CountBooks()
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<BookStoreDbContext>().Books.CountAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _provider.DisposeAsync();
        await _connection.DisposeAsync();
    }
}

public sealed class FakeBookCatalog : IBookCatalog
{
    public List<CatalogBook> Books { get; } = [];

    public Exception? Failure { get; set; }

    public Task<CatalogSearchResult> SearchAsync(string query, int page, int pageSize, CancellationToken cancellationToken) =>
        Failure is not null
            ? Task.FromException<CatalogSearchResult>(Failure)
            : Task.FromResult(new CatalogSearchResult(Books, Books.Count));
}
