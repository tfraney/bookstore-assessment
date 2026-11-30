import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { BooksStore } from '../../../application/books/books.store';

@Component({
  selector: 'app-footer',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <footer class="border-t border-surface-200 bg-white">
      <div
        class="mx-auto flex max-w-6xl flex-col gap-1 px-4 py-3 text-sm text-muted-color sm:flex-row sm:justify-between"
      >
        <span>{{ store.totalInStore() }} titles in the store</span>
        <span>
          Catalog data from
          <a href="https://openlibrary.org" target="_blank" rel="noopener" class="text-primary hover:underline">
            Open Library
          </a>
        </span>
      </div>
    </footer>
  `,
})
export class Footer {
  protected readonly store = inject(BooksStore);
}
