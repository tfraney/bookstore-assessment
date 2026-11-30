import { Observable, of, Subject, throwError } from 'rxjs';
import {
  Book,
  BookQuery,
  BookRepository,
  CatalogPage,
  CatalogRepository,
  GenreCount,
  NewBook,
  Page,
  StoreDetails,
} from '../app/domain';

export function aBook(overrides: Partial<Book> = {}): Book {
  return {
    id: 'b1',
    title: 'Dune',
    author: 'Frank Herbert',
    isbn: '9780441172719',
    publishedYear: 1965,
    coverUrl: null,
    openLibraryKey: '/works/OL893415W',
    description: null,
    genre: 'SciFi',
    price: 18.99,
    stock: 3,
    ...overrides,
  };
}

/**
 * Test double for BookRepository. Each list() call returns a Subject the test
 * controls, so it can decide when (and in what order) responses arrive.
 */
export class FakeBookRepository extends BookRepository {
  readonly listCalls: { query: BookQuery; response: Subject<Page<Book>> }[] = [];
  readonly added: NewBook[] = [];
  counts: GenreCount[] = [];
  addResult: () => Observable<Book> = () => of(aBook());

  list(query: BookQuery): Observable<Page<Book>> {
    const response = new Subject<Page<Book>>();
    this.listCalls.push({ query, response });
    return response;
  }

  countByGenre(): Observable<readonly GenreCount[]> {
    return of(this.counts);
  }

  add(book: NewBook): Observable<Book> {
    this.added.push(book);
    return this.addResult();
  }

  update(id: string, details: StoreDetails): Observable<Book> {
    return of(aBook({ id, ...details }));
  }

  remove(): Observable<void> {
    return of(undefined);
  }

  /** Completes the most recent list() call with the given books. */
  respond(books: Book[], totalCount = books.length): void {
    const last = this.listCalls.at(-1)!;
    last.response.next({ items: books, totalCount, page: last.query.page, pageSize: last.query.pageSize });
    last.response.complete();
  }
}

export class FakeCatalogRepository extends CatalogRepository {
  readonly terms: string[] = [];
  result: () => Observable<CatalogPage> = () =>
    of({ items: [], totalCount: 0, page: 1, pageSize: 10 });

  search(term: string): Observable<CatalogPage> {
    this.terms.push(term);
    return this.result();
  }

  failWith(error: Error): void {
    this.result = () => throwError(() => error);
  }
}
