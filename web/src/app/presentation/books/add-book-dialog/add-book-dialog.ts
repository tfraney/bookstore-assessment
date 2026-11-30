import { ChangeDetectionStrategy, Component, inject, model, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { Dialog } from 'primeng/dialog';
import { IconField } from 'primeng/iconfield';
import { InputIcon } from 'primeng/inputicon';
import { InputText } from 'primeng/inputtext';
import { Listbox } from 'primeng/listbox';
import { Message } from 'primeng/message';
import { Skeleton } from 'primeng/skeleton';
import { Tag } from 'primeng/tag';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { BooksStore } from '../../../application/books/books.store';
import {
  CatalogSearchStore,
  MIN_SEARCH_LENGTH,
} from '../../../application/catalog/catalog-search.store';
import { AppError, CatalogEntry } from '../../../domain';
import { BookCover } from '../../shared/book-cover';
import {
  applyServerErrors,
  createStoreDetailsForm,
  fillStoreDetailsForm,
  readStoreDetails,
  StoreDetailsFormComponent,
} from '../store-details-form/store-details-form';

/**
 * Two-step add flow: (1) search Open Library through the API and pick a
 * result, (2) enter the store-owned fields and save.
 */
@Component({
  selector: 'app-add-book-dialog',
  imports: [
    FormsModule,
    ReactiveFormsModule,
    Dialog,
    Button,
    IconField,
    InputIcon,
    InputText,
    Listbox,
    Message,
    Skeleton,
    Tag,
    BookCover,
    StoreDetailsFormComponent,
  ],
  providers: [CatalogSearchStore],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './add-book-dialog.html',
})
export class AddBookDialog {
  readonly visible = model(false);

  protected readonly search = inject(CatalogSearchStore);
  private readonly books = inject(BooksStore);
  private readonly messages = inject(MessageService);

  protected readonly minLength = MIN_SEARCH_LENGTH;
  protected readonly term = new FormControl('', { nonNullable: true });
  protected readonly selected = signal<CatalogEntry | null>(null);
  protected readonly form = createStoreDetailsForm();
  protected readonly saving = signal(false);
  protected readonly saveError = signal<AppError | null>(null);

  constructor() {
    // Search as the user types, once they pause.
    this.term.valueChanges
      .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((term) => this.search.search(term));
  }

  /** Enter key: search immediately instead of waiting for the debounce. */
  protected searchNow(): void {
    this.search.search(this.term.value);
  }

  protected choose(entry: CatalogEntry | null): void {
    if (!entry || entry.alreadyInStore) {
      return;
    }
    this.selected.set(entry);
    this.saveError.set(null);
    fillStoreDetailsForm(this.form, null);
  }

  protected backToSearch(): void {
    this.selected.set(null);
    this.saveError.set(null);
  }

  protected async save(): Promise<void> {
    const entry = this.selected();
    this.form.markAllAsTouched();
    if (!entry || this.form.invalid) {
      return;
    }

    this.saving.set(true);
    this.saveError.set(null);
    try {
      const book = await this.books.add({ entry, ...readStoreDetails(this.form) });
      this.messages.add({ severity: 'success', summary: 'Added', detail: `"${book.title}" is now in the store.` });
      this.visible.set(false);
    } catch (error) {
      const appError = AppError.from(error);
      applyServerErrors(this.form, appError);
      this.saveError.set(appError);
    } finally {
      this.saving.set(false);
    }
  }

  /** Reset everything so the next open starts fresh. */
  protected onHide(): void {
    this.selected.set(null);
    this.saveError.set(null);
    this.term.setValue('', { emitEvent: false });
    this.search.search('');
  }
}
