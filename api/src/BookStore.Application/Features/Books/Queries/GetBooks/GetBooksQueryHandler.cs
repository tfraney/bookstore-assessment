using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Common;
using BookStore.Application.Features.Books.Common;

namespace BookStore.Application.Features.Books.Queries.GetBooks;

internal sealed class GetBooksQueryHandler(IBookRepository books)
    : IRequestHandler<GetBooksQuery, PagedResult<BookResponse>>
{
    public async Task<PagedResult<BookResponse>> Handle(GetBooksQuery query, CancellationToken cancellationToken)
    {
        var page = await books.ListAsync(
            new BookListCriteria(query.Genre, query.Page, query.PageSize, query.SortBy, query.SortDirection),
            cancellationToken);

        return new PagedResult<BookResponse>(
            page.Items.Select(BookResponse.From).ToList(),
            page.TotalCount,
            page.Page,
            page.PageSize);
    }
}
