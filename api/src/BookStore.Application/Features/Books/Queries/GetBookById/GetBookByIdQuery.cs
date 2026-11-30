using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Features.Books.Common;

namespace BookStore.Application.Features.Books.Queries.GetBookById;

public sealed record GetBookByIdQuery(Guid Id) : IQuery<BookResponse>;
