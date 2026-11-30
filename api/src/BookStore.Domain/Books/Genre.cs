namespace BookStore.Domain.Books;

/// <summary>
/// Controlled vocabulary for store genres. Open Library subjects are too
/// freeform to map reliably, so the store owns this list.
/// </summary>
public enum Genre
{
    Fiction = 1,
    SciFi = 2,
    Fantasy = 3,
    Mystery = 4,
    Biography = 5,
    NonFiction = 6,
    Children = 7,
    History = 8,
}
