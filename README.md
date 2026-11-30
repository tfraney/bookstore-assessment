# Book Store

A small Book Store built as two projects:

| Folder | What | Stack |
| --- | --- | --- |
| [`api/`](api) | REST API | .NET 10, EF Core + SQLite, hand-rolled mediator (CQRS), FluentValidation, Serilog |
| [`web/`](web) | Web client | Angular 21 (standalone, zoneless, signals), PrimeNG 21, Tailwind CSS 4 |

You search **Open Library** to find a book, pick a result, add the store's own details
(genre, price, stock), and the API saves it to **SQLite**. From then on the book lives only
in the store's database, and Open Library is never called for it again.

> **How this was built:** I built this with an AI coding assistant (Claude). I set the architecture
> and the trade-offs, reviewed every change, and asked for revisions where I wanted a different
> structure (for example, grouping the backend by feature and adding the EF Core repository). I'm
> happy to walk through any part of the code or change it live.

---

## Running it

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (`dotnet --version` shows 10.0.x)
- Node.js **20.19+, 22.12+ or 24+** and npm
- Outbound internet access to `openlibrary.org` (catalog search) and `covers.openlibrary.org` (cover images)

You don't need an API key, a database server or any secrets.

### 1. API: http://localhost:5080

```bash
cd api
dotnet run --project src/BookStore.Api
```

On first start the API applies the EF Core migration, creates `bookstore.db` next to the API
project, and seeds seven sample books. To start over, stop the API and delete `bookstore.db`.

In Development, the OpenAPI document is at http://localhost:5080/openapi/v1.json.

### 2. Web: http://localhost:4200

In a second terminal:

```bash
cd web
npm ci
npm start
```

The Angular dev server proxies `/api/*` to `http://localhost:5080` ([`web/proxy.conf.json`](web/proxy.conf.json)),
so the browser only talks to one origin and CORS doesn't come into play in development.

### Tests and checks

```bash
cd api && dotnet test                  # 30 tests: handlers via the real mediator + SQLite, Open Library client
cd web && npm test                     # 22 tests: stores, mappers, app shell (Vitest)
cd web && npm run check:architecture   # fails if an import crosses a layer boundary the wrong way
```

### Configuration

Everything has a working default in [`api/src/BookStore.Api/appsettings.json`](api/src/BookStore.Api/appsettings.json).
Any value can be overridden with an environment variable (`__` separates sections):

| Setting | Default | Env var example |
| --- | --- | --- |
| SQLite connection | `Data Source=bookstore.db` | `ConnectionStrings__BookStore` |
| Open Library base URL | `https://openlibrary.org/` | `OpenLibrary__BaseUrl` |
| Open Library timeout (whole search, including the retry) | `10` seconds | `OpenLibrary__TimeoutSeconds` |
| User-Agent sent to Open Library | `BookStoreAssessment/1.0` | `OpenLibrary__UserAgent` |
| CORS origins (only used if the web app runs without the proxy) | `http://localhost:4200` | `Cors__AllowedOrigins__0` |

The web app's API base URL is the `API_BASE_URL` token in
[`web/src/app/infrastructure/http/api-base-url.ts`](web/src/app/infrastructure/http/api-base-url.ts) (default `/api`).

---

## API

### Endpoints

| Method & route | Slice | Touches Open Library? |
| --- | --- | --- |
| `GET /api/catalog/search?q=&page=&pageSize=` | `SearchCatalog` (query) | **Yes**, through the API |
| `GET /api/books?genre=&page=&pageSize=&sortBy=&sortDirection=` | `GetBooks` (query) | No |
| `GET /api/books/genres` | `GetGenreCounts` (query, raw SQL) | No |
| `GET /api/books/{id}` | `GetBookById` (query) | No |
| `POST /api/books` | `AddBook` (command) | No |
| `PUT /api/books/{id}` | `UpdateBook` (command) | No |
| `DELETE /api/books/{id}` | `DeleteBook` (command) | No |

Enum values travel as their names, for example `genre=SciFi`, `sortBy=Price` and
`sortDirection=Desc`. Errors come back as RFC 7807 problem details:

| Status | When |
| --- | --- |
| 400 | Validation failed (`errors` holds a message per field) or the request was malformed |
| 404 | The book doesn't exist |
| 409 | The book is already in the store (same Open Library key or ISBN) |
| 503 | Open Library failed, timed out or returned something unreadable |

Every response has an `X-Correlation-ID` header, and every problem body has a `correlationId`.

### How Clean Architecture and Vertical Slice fit together

```
api/src
├── BookStore.Domain                 No dependencies.
│   └── Books/                       Book entity, Genre, BibliographicInfo
├── BookStore.Application            Use cases. Depends on Domain only (no EF Core, no HTTP).
│   ├── Abstractions/Messaging/      The mediator: ISender, ICommand/IQuery, handlers, pipeline behaviors
│   ├── Common/                      Logging + validation behaviors, exceptions, PagedResult
│   └── Features/
│       ├── Books/
│       │   ├── IBookRepository.cs   Persistence port owned by the feature
│       │   ├── Commands/            AddBook/  UpdateBook/  DeleteBook/   (command + validator + handler)
│       │   ├── Queries/             GetBooks/  GetBookById/  GetGenreCounts/
│       │   └── Common/              BookResponse, shared store-field rules
│       └── Catalog/
│           ├── IBookCatalog.cs      External catalog port + CatalogUnavailableException
│           └── Queries/             SearchCatalog/
├── BookStore.Infrastructure         Adapters, grouped by the feature they serve
│   ├── Books/                       BookRepository (EF Core + the raw SQL query), BookConfiguration
│   ├── Catalog/OpenLibrary/         OpenLibraryClient, wire DTOs, options
│   └── Persistence/                 BookStoreDbContext, migrations, seeder
└── BookStore.Api                    Composition root: endpoints per feature, problem details, Serilog, correlation IDs
```

The **layers** set the direction of dependencies: Api → Infrastructure → Application → Domain.
The **features** organize the inside of each layer: Books and Catalog appear as folders in Domain,
Application and Infrastructure, so everything about one feature is easy to find, while the project
boundaries still stop the core from depending on EF Core or HTTP.

Inside Application, each use case is a slice: its request, validation rules and handler sit in one
folder under `Commands/` or `Queries/`. The feature owns its ports (`IBookRepository`, `IBookCatalog`),
and Infrastructure implements them. Code shared across slices is limited to what is truly shared:
the `BookResponse` shape and the price, stock and description rules used by both AddBook and UpdateBook.

The handlers *are* the application services, so there is no separate `BookService` layer between a
handler and the domain; it would only forward calls. Business rules that belong to a book (non-negative
price and stock, which fields can change) live on the `Book` entity itself.

### Where to find things

- **Mediator:** [`Application/Abstractions/Messaging/Sender.cs`](api/src/BookStore.Application/Abstractions/Messaging/Sender.cs).
  It's about 60 lines. `ICommand<T>` and `IQuery<T>` mark the CQRS split, and pipeline behaviors
  run in order (logging, then validation). I chose it over MediatR to avoid MediatR's commercial
  licence and to keep the mechanism small enough to read in one sitting.
- **Hand-written SQL query:** books grouped by genre with a count per genre, in
  `BookRepository.CountByGenreAsync` in
  [`Infrastructure/Books/BookRepository.cs`](api/src/BookStore.Infrastructure/Books/BookRepository.cs).
  It's exposed as `GET /api/books/genres` and drives the counts in the header's genre filter.
- **Open Library integration:** the `IBookCatalog` port in
  [`Application/Features/Catalog/IBookCatalog.cs`](api/src/BookStore.Application/Features/Catalog/IBookCatalog.cs), implemented by
  [`Infrastructure/Catalog/OpenLibrary/OpenLibraryClient.cs`](api/src/BookStore.Infrastructure/Catalog/OpenLibrary/OpenLibraryClient.cs).
  It uses a typed `HttpClient` with a User-Agent and the standard resilience handler (overall timeout
  plus one retry for transient errors). Any failure becomes `CatalogUnavailableException`, which maps to 503.
- **Duplicate prevention:** `AddBookCommandHandler` rejects a book whose Open Library key or ISBN is
  already stocked, and a unique index on `OpenLibraryKey` backs that up. Search results also carry
  `alreadyInStore`, so the UI disables those results before the user fills in the form.
- **Structured logging and correlation:** [`Api/Infrastructure/CorrelationIdMiddleware.cs`](api/src/BookStore.Api/Infrastructure/CorrelationIdMiddleware.cs)
  pushes `CorrelationId` into Serilog's log context, so every log line in a request carries the same ID,
  including the outbound Open Library call and its retries. For example:

  ```
  [17:21:32 INF] 2ccef753… LoggingBehavior: Handling SearchCatalogQuery
  [17:21:32 INF] 2ccef753… System.Net.Http.HttpClient.IBookCatalog.ClientHandler: Sending HTTP request GET https://openlibrary.org/search.json?*
  [17:21:33 WRN] 2ccef753… OpenLibraryClient: Open Library search for dune failed after 762 ms
  [17:21:33 ERR] 2ccef753… RequestLoggingMiddleware: HTTP GET /api/catalog/search responded 503 in 871 ms
  ```

---

## Web

### Layers

```
web/src/app
├── domain/           Book, Genre, CatalogEntry, BookQuery, AppError + BookRepository / CatalogRepository ports
│                     No Angular, no HTTP. Ports are abstract classes so they double as DI tokens.
├── application/      BooksStore, CatalogSearchStore: app state (signals) and use cases. Depends on domain only.
├── infrastructure/   HttpBookRepository, HttpCatalogRepository, DTOs, mappers, HTTP error → AppError.
│                     The only code that knows HttpClient and endpoint URLs.
└── presentation/     Header, Body, Footer, add/edit dialogs, shared UI bits. PrimeNG lives here.
```

The ports are bound to their HTTP adapters in one place,
[`infrastructure/provide-infrastructure.ts`](web/src/app/infrastructure/provide-infrastructure.ts).
Components and stores inject `BookRepository` and `CatalogRepository`, never `HttpClient`, so the tests
just provide fake repositories. `npm run check:architecture` enforces the dependency direction.

### Header and Body are siblings: how they share the genre filter

The root component renders exactly `<app-header/>`, `<app-body/>` and `<app-footer/>` (a test asserts this).
Both the Header and the Body inject **`BooksStore`**, a root-provided service that holds the query
(genre, page, sort) in signals:

- The Header's dropdown calls `store.setGenre(genre)`.
- The Body's grid reads `store.books()`, `store.loading()` and the rest, and reports paging and sorting back with `store.setView(...)`.
- Changing the query triggers a reload. `switchMap` drops responses to outdated queries.

**Why a signal store:** neither component knows the other exists. The filter is application state, not
the property of either component. Signals give the zoneless app fine-grained change detection without
manual subscriptions in components. A full state library (NgRx) would be more ceremony than one list and
one filter need. Putting the genre in the URL would also work and would make filters shareable, but the
assessment has no routing, so I kept the state in one service.

### Grid and add flow

- The PrimeNG table is **lazy**: paging and sorting happen on the server (`page`, `pageSize`, `sortBy`, `sortDirection`).
- Adding a book takes two steps in a PrimeNG dialog. First you search (debounced, or Enter to search
  right away) and pick from a PrimeNG listbox, where results already in the store are disabled. Then you
  enter genre, price, stock and description and save.
- Search shows distinct idle, searching, no-results and "Open Library is slow or unavailable" states. The
  last one has a retry button.
- The API's validation errors appear next to the matching form field. A 409 (duplicate) appears as a message above the form.

---

## Decisions and trade-offs

- **A repository per feature, not a generic one.** `IBookRepository` exposes what the Books use cases
  need (get, list with criteria, find duplicate, genre counts, add, remove, save) rather than a generic
  `IRepository<T>`. That keeps EF Core out of the Application layer and makes the handlers easy to test,
  at the cost of adding a repository method when a new query shape is needed. Queries map entities to
  `BookResponse` in the handler; with a larger model I'd add projection-specific read methods.
- **Raw SQL inside the repository.** Hand-written SQL is specific to the database, so it lives in
  Infrastructure (`BookRepository.CountByGenreAsync`), and the slice that uses it stays database-agnostic.
- **Money in SQLite.** SQLite has no decimal type, and EF stores `decimal` as TEXT, which sorts
  `"10.00"` before `"9.99"`. Price is stored as integer cents (`PriceCents`), which keeps money exact and
  sorting numeric. A test covers this.
- **Genre stored by name**, so the data reads clearly and reordering the enum can't corrupt rows.
- **The client sends the bibliographic fields on `POST /api/books`.** That respects the rule that
  persisting never calls Open Library. The API still validates them: the key format, ISBN shape, and a
  cover URL that must be on `covers.openlibrary.org`, so the store never renders an arbitrary URL.
- **ISBN choice:** the first ISBN-13 in the result is preferred, otherwise the first valid ISBN-10. A term
  that looks like an ISBN is sent as `isbn=`, and anything else as `q=`.
- **Commands return promises in the web stores** so dialogs can `await` the outcome and show field errors.
  Reads stay as observables (cancellable through `switchMap`).
- **Light theme only** to keep the styling focused. Tailwind utilities and PrimeNG share one CSS layer
  order (`theme, base, primeng, …, utilities`).
- **Bundle budget raised to 1.5 MB raw** (about 225 kB over the wire). Most of it is PrimeNG and its theme.
  The dialogs are already split into a deferred chunk.
- **Seed data was typed in by hand.** The sample books use Open Library work keys and ISBN-based cover URLs.
  If a seeded key differs from what search returns today, that book simply won't show as "In store" in
  search results. ISBN duplicate detection still catches it on save.

## What I'd do next

- **Optimistic concurrency** on update (a row version or `ETag`/`If-Match`). Today the last write wins.
- **API integration tests** with `WebApplicationFactory` covering routing, status codes and problem details from end to end.
- **Translate the race-condition unique-index violation** (two simultaneous adds of the same book) into a 409 instead of a 500.
- **Optional description fetch** from `/works/{key}.json` when adding, cached per key.
- **Filter and paging state in the URL** so views can be bookmarked and shared.
- **A component test for the add dialog**, plus an end-to-end test (Playwright) against a stubbed Open Library.
- **Caching recent search results** briefly on the API to be kinder to Open Library.
