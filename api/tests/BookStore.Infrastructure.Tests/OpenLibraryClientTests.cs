using System.Net;
using System.Text;
using BookStore.Application.Abstractions.Catalog;
using BookStore.Infrastructure.Catalog.OpenLibrary;
using Microsoft.Extensions.Logging.Abstractions;

namespace BookStore.Infrastructure.Tests;

public sealed class OpenLibraryClientTests
{
    private const string SampleResponse = """
        {
          "numFound": 42,
          "docs": [
            {
              "key": "/works/OL893415W",
              "title": "Dune",
              "author_name": ["Frank Herbert", "Frank Herbert", "Brian Herbert"],
              "first_publish_year": 1965,
              "isbn": ["0441172717", "978-0-441-17271-9", "garbage"],
              "cover_i": 11481354
            },
            {
              "key": "/works/OL2W",
              "title": "No cover, no authors",
              "isbn": ["0441172717"]
            },
            { "key": "/works/OL3W" },
            { "title": "No key" }
          ]
        }
        """;

    [Fact]
    public async Task Normalizes_search_results()
    {
        var (client, _) = CreateClient(_ => Json(SampleResponse));

        var result = await client.SearchAsync("dune", 1, 10, CancellationToken.None);

        Assert.Equal(42, result.TotalCount);
        Assert.Equal(2, result.Items.Count); // entries without key or title are dropped

        var dune = result.Items[0];
        Assert.Equal("/works/OL893415W", dune.OpenLibraryKey);
        Assert.Equal("Frank Herbert, Brian Herbert", dune.Author);
        Assert.Equal("9780441172719", dune.Isbn); // ISBN-13 preferred, hyphens removed
        Assert.Equal(1965, dune.PublishedYear);
        Assert.Equal("https://covers.openlibrary.org/b/id/11481354-M.jpg", dune.CoverUrl);

        var bare = result.Items[1];
        Assert.Equal("Unknown", bare.Author);
        Assert.Equal("0441172717", bare.Isbn);
        Assert.Equal("https://covers.openlibrary.org/b/isbn/0441172717-M.jpg", bare.CoverUrl);
    }

    [Fact]
    public async Task Sends_general_terms_as_q_with_paging_and_requested_fields()
    {
        var (client, handler) = CreateClient(_ => Json("""{ "numFound": 0, "docs": [] }"""));

        await client.SearchAsync("the hobbit", 2, 5, CancellationToken.None);

        var query = handler.LastRequest!.RequestUri!.Query;
        Assert.Contains("q=the%20hobbit", query);
        Assert.Contains("page=2", query);
        Assert.Contains("limit=5", query);
        Assert.Contains("fields=key,title,author_name,first_publish_year,isbn,cover_i", query);
    }

    [Fact]
    public async Task Sends_ISBN_looking_terms_as_an_isbn_search()
    {
        var (client, handler) = CreateClient(_ => Json("""{ "numFound": 0, "docs": [] }"""));

        await client.SearchAsync("978-0-441-17271-9", 1, 10, CancellationToken.None);

        Assert.Contains("isbn=9780441172719", handler.LastRequest!.RequestUri!.Query);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "{}")]
    [InlineData(HttpStatusCode.OK, "<html>not json</html>")]
    public async Task Wraps_bad_responses_in_CatalogUnavailableException(HttpStatusCode status, string body)
    {
        var (client, _) = CreateClient(_ => new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        });

        await Assert.ThrowsAsync<CatalogUnavailableException>(
            () => client.SearchAsync("dune", 1, 10, CancellationToken.None));
    }

    [Fact]
    public async Task Wraps_network_failures_and_timeouts_in_CatalogUnavailableException()
    {
        var (client, _) = CreateClient(_ => throw new TaskCanceledException("timed out"));

        await Assert.ThrowsAsync<CatalogUnavailableException>(
            () => client.SearchAsync("dune", 1, 10, CancellationToken.None));
    }

    [Fact]
    public async Task Lets_caller_cancellation_propagate_unchanged()
    {
        using var cts = new CancellationTokenSource();
        var (client, _) = CreateClient(_ =>
        {
            cts.Cancel();
            throw new OperationCanceledException(cts.Token);
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.SearchAsync("dune", 1, 10, cts.Token));
    }

    private static (OpenLibraryClient Client, StubHandler Handler) CreateClient(
        Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var handler = new StubHandler(respond);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://openlibrary.org/") };
        return (new OpenLibraryClient(http, NullLogger<OpenLibraryClient>.Instance), handler);
    }

    private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json"),
    };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(respond(request));
        }
    }
}
