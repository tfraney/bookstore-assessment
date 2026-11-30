using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Common.Exceptions;
using BookStore.Application.Features.Books.Common;

namespace BookStore.Application.Features.Books.Queries.GetBookById;

internal sealed class GetBookByIdQueryHandler(IBookRepository books)
    : IRequestHandler<GetBookByIdQuery, BookResponse>
{
    public async Task<BookResponse> Handle(GetBookByIdQuery query, CancellationToken cancellationToken)
    {
        var book = await books.GetByIdAsync(query.Id, cancellationToken)
                   ?? throw new NotFoundException("Book", query.Id);
        return BookResponse.From(book);
    }
}
