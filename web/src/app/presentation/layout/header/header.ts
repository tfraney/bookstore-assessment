import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Select } from 'primeng/select';
import { BooksStore } from '../../../application/books/books.store';
import { Genre, GENRE_LABELS, GENRES } from '../../../domain';

/** Sentinel for "no filter"; PrimeNG Select treats a null value as "nothing selected". */
const ALL = 'ALL';
type GenreFilter = Genre | typeof ALL;

/**
 * App header with the genre filter. It writes the selected genre to the shared
 * BooksStore; the Body (a sibling) reads it from there.
 */
@Component({
  selector: 'app-header',
  imports: [FormsModule, Select],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './header.html',
})
export class Header {
  protected readonly store = inject(BooksStore);

  protected readonly selected = computed<GenreFilter>(() => this.store.selectedGenre() ?? ALL);

  protected readonly options = computed(() => {
    const counts = new Map(this.store.genreCounts().map((c) => [c.genre, c.count]));
    return [
      { label: 'All genres', value: ALL as GenreFilter, count: this.store.totalInStore() },
      ...GENRES.map((genre) => ({
        label: GENRE_LABELS[genre],
        value: genre as GenreFilter,
        count: counts.get(genre) ?? 0,
      })),
    ];
  });

  constructor() {
    this.store.refreshGenreCounts();
  }

  protected onGenreChange(value: GenreFilter): void {
    this.store.setGenre(value === ALL ? null : value);
  }
}
