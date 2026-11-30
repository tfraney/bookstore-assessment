using BookStore.Application.Features.Books.Common;
using FluentValidation;

namespace BookStore.Application.Features.Books.Commands.AddBook;

internal sealed class AddBookCommandValidator : AbstractValidator<AddBookCommand>
{
    private const string CoverHost = "covers.openlibrary.org";

    public AddBookCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(c => c.OpenLibraryKey)
            .NotEmpty()
            .MaximumLength(64)
            .Matches(@"^/(works|books)/OL\d+[WM]$")
            .WithMessage("OpenLibraryKey must look like '/works/OL45804W'.");

        RuleFor(c => c.Title).NotEmpty().MaximumLength(500);
        RuleFor(c => c.Author).NotEmpty().MaximumLength(500);

        RuleFor(c => c.Isbn)
            .Matches(@"^(\d{9}[\dX]|\d{13})$")
            .When(c => !string.IsNullOrEmpty(c.Isbn))
            .WithMessage("ISBN must be 10 or 13 characters (digits, optionally ending in X).");

        RuleFor(c => c.PublishedYear)
            .InclusiveBetween(0, timeProvider.GetUtcNow().Year + 1)
            .When(c => c.PublishedYear.HasValue);

        // Only accept cover URLs we would have built ourselves, so the store never
        // renders an arbitrary third-party URL.
        RuleFor(c => c.CoverUrl)
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri)
                         && uri.Scheme == Uri.UriSchemeHttps
                         && uri.Host == CoverHost)
            .When(c => !string.IsNullOrEmpty(c.CoverUrl))
            .WithMessage($"CoverUrl must be an https URL on {CoverHost}.");

        RuleFor(c => c.Description).ValidDescription();
        RuleFor(c => c.Genre).IsInEnum();
        RuleFor(c => c.Price).ValidPrice();
        RuleFor(c => c.Stock).ValidStock();
    }
}
