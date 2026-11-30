using FluentValidation;

namespace BookStore.Application.Features.Catalog.Queries.SearchCatalog;

internal sealed class SearchCatalogQueryValidator : AbstractValidator<SearchCatalogQuery>
{
    public SearchCatalogQueryValidator()
    {
        RuleFor(q => q.Query)
            .Must(q => !string.IsNullOrWhiteSpace(q) && q.Trim().Length >= 2)
            .WithMessage("Search term must be at least 2 characters.")
            .MaximumLength(200);

        RuleFor(q => q.Page).InclusiveBetween(1, 100);
        RuleFor(q => q.PageSize).InclusiveBetween(1, SearchCatalogQuery.MaxPageSize);
    }
}
