import { Observable } from 'rxjs';
import { Book, NewBook, StoreDetails } from '../models/book';
import { GenreCount } from '../models/genre';
import { BookQuery, Page } from '../models/paging';

/**
 * Port for the store's own books. Implemented in infrastructure.
 *
 * Declared as an abstract class rather than an interface so it can be used
 * directly as an Angular DI token without importing Angular here.
 * Errors are emitted as {@link AppError}.
 */
export abstract class BookRepository {
  abstract list(query: BookQuery): Observable<Page<Book>>;
  abstract countByGenre(): Observable<readonly GenreCount[]>;
  abstract add(book: NewBook): Observable<Book>;
  abstract update(id: string, details: StoreDetails): Observable<Book>;
  abstract remove(id: string): Observable<void>;
}
