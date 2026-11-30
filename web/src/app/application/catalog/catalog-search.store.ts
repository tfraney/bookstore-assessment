import { computed, DestroyRef, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, map, of, Subject, switchMap } from 'rxjs';
import { AppError, CatalogEntry, CatalogRepository } from '../../domain';

export type SearchStatus = 'idle' | 'searching' | 'done' | 'error';

export const MIN_SEARCH_LENGTH = 2;

/**
 * Use case: search the external catalog for a book to add.
 *
 * Provided by the add-book dialog (not root), so each time the dialog opens it
 * starts with a clean search.
 */
@Injectable()
export class CatalogSearchStore {
  private readonly repository = inject(CatalogRepository);

  private readonly termState = signal('');
  private readonly resultsState = signal<readonly CatalogEntry[]>([]);
  private readonly totalState = signal(0);
  private readonly statusState = signal<SearchStatus>('idle');
  private readonly errorState = signal<AppError | null>(null);
  private readonly searches = new Subject<string>();

  readonly term = this.termState.asReadonly();
  readonly results = this.resultsState.asReadonly();
  readonly totalCount = this.totalState.asReadonly();
  readonly status = this.statusState.asReadonly();
  readonly error = this.errorState.asReadonly();
  readonly searching = computed(() => this.statusState() === 'searching');
  readonly noResults = computed(
    () => this.statusState() === 'done' && this.resultsState().length === 0,
  );

  constructor() {
    this.searches
      .pipe(
        // A newer search cancels the HTTP request of an older one.
        switchMap((term) =>
          this.repository.search(term).pipe(
            map((page) => ({ page, error: null })),
            catchError((error: unknown) => of({ page: null, error: AppError.from(error) })),
          ),
        ),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe(({ page, error }) => {
        if (page) {
          this.resultsState.set(page.items);
          this.totalState.set(page.totalCount);
          this.statusState.set('done');
        } else {
          this.resultsState.set([]);
          this.errorState.set(error);
          this.statusState.set('error');
        }
      });
  }

  search(rawTerm: string): void {
    const term = rawTerm.trim();
    this.termState.set(term);
    if (term.length < MIN_SEARCH_LENGTH) {
      this.statusState.set('idle');
      this.resultsState.set([]);
      return;
    }
    this.statusState.set('searching');
    this.errorState.set(null);
    this.searches.next(term);
  }

  retry(): void {
    this.search(this.termState());
  }
}
