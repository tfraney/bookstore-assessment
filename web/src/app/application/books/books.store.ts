import { computed, DestroyRef, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, firstValueFrom, map, Observable, of, Subject, switchMap } from 'rxjs';
import {
  AppError,
  Book,
  BookQuery,
  BookRepository,
  BookSortField,
  emptyPage,
  Genre,
  GenreCount,
  NewBook,
  Page,
  SortDirection,
  StoreDetails,
} from '../../domain';

export type LoadStatus = 'idle' | 'loading' | 'loaded' | 'error';

const DEFAULT_QUERY: BookQuery = {
  genre: null,
  page: 1,
  pageSize: 10,
  sortBy: 'title',
  sortDirection: 'asc',
};

/**
 * Application state and use cases for the store's books.
 *
 * Provided in root, so the Header (which sets the genre filter) and the Body
 * (which renders the grid) share one instance even though they are siblings.
 * State lives in signals: components read them and call methods to change
 * them, and never talk to each other or to HTTP directly.
 */
@Injectable({ providedIn: 'root' })
export class BooksStore {
  private readonly repository = inject(BookRepository);

  private readonly queryState = signal<BookQuery>(DEFAULT_QUERY);
  private readonly pageState = signal<Page<Book>>(emptyPage(DEFAULT_QUERY.pageSize));
  private readonly statusState = signal<LoadStatus>('idle');
  private readonly errorState = signal<AppError | null>(null);
  private readonly genreCountsState = signal<readonly GenreCount[]>([]);

  /** Each emission starts a load; switchMap drops responses to stale queries. */
  private readonly loadRequests = new Subject<BookQuery>();

  readonly query = this.queryState.asReadonly();
  readonly selectedGenre = computed(() => this.queryState().genre);
  readonly books = computed(() => this.pageState().items);
  readonly totalCount = computed(() => this.pageState().totalCount);
  readonly status = this.statusState.asReadonly();
  readonly loading = computed(() => this.statusState() === 'loading');
  readonly error = this.errorState.asReadonly();
  readonly genreCounts = this.genreCountsState.asReadonly();
  readonly totalInStore = computed(() =>
    this.genreCountsState().reduce((sum, g) => sum + g.count, 0),
  );

  constructor() {
    this.loadRequests
      .pipe(
        switchMap((query) =>
          this.repository.list(query).pipe(
            map((page) => ({ page, error: null })),
            catchError((error: unknown) => of({ page: null, error: AppError.from(error) })),
          ),
        ),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe(({ page, error }) => {
        if (page) {
          this.pageState.set(page);
          this.statusState.set('loaded');
        } else {
          this.errorState.set(error);
          this.statusState.set('error');
        }
      });
  }

  // ---- Queries -----------------------------------------------------------

  /** Filter by genre (null = all). Goes back to the first page. */
  setGenre(genre: Genre | null): void {
    if (genre === this.queryState().genre) {
      return;
    }
    this.updateQuery({ genre, page: 1 });
  }

  /** Paging and sorting, as reported by the grid. */
  setView(view: {
    page: number;
    pageSize: number;
    sortBy: BookSortField;
    sortDirection: SortDirection;
  }): void {
    this.updateQuery(view);
  }

  reload(): void {
    this.statusState.set('loading');
    this.errorState.set(null);
    this.loadRequests.next(this.queryState());
  }

  refreshGenreCounts(): void {
    // The counts are a nicety for the filter; if they fail the grid still works.
    this.repository
      .countByGenre()
      .pipe(catchError(() => of(null)))
      .subscribe((counts) => counts && this.genreCountsState.set(counts));
  }

  // ---- Commands ----------------------------------------------------------
  // Commands return promises so dialogs can await the outcome and show
  // field errors. Failures are rejected as AppError.

  async add(book: NewBook): Promise<Book> {
    const added = await this.run(this.repository.add(book));
    this.afterChange();
    return added;
  }

  async update(id: string, details: StoreDetails): Promise<Book> {
    const updated = await this.run(this.repository.update(id, details));
    this.afterChange();
    return updated;
  }

  async remove(book: Book): Promise<void> {
    await this.run(this.repository.remove(book.id));
    // Step back a page if we just deleted the last row of the current one.
    const { page } = this.queryState();
    if (page > 1 && this.books().length === 1) {
      this.queryState.update((q) => ({ ...q, page: q.page - 1 }));
    }
    this.afterChange();
  }

  private updateQuery(changes: Partial<BookQuery>): void {
    this.queryState.update((q) => ({ ...q, ...changes }));
    this.reload();
  }

  private afterChange(): void {
    this.reload();
    this.refreshGenreCounts();
  }

  private async run<T>(operation: Observable<T>): Promise<T> {
    try {
      return await firstValueFrom(operation, { defaultValue: undefined as T });
    } catch (error) {
      throw AppError.from(error);
    }
  }
}
