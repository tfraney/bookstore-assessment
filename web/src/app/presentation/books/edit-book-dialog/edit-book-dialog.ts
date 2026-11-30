import { ChangeDetectionStrategy, Component, computed, effect, inject, model, signal } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { Dialog } from 'primeng/dialog';
import { Message } from 'primeng/message';
import { BooksStore } from '../../../application/books/books.store';
import { AppError, Book } from '../../../domain';
import { BookCover } from '../../shared/book-cover';
import {
  applyServerErrors,
  createStoreDetailsForm,
  fillStoreDetailsForm,
  readStoreDetails,
  StoreDetailsFormComponent,
} from '../store-details-form/store-details-form';

/** Edits the store-owned fields of a book. Catalog fields are shown read-only. */
@Component({
  selector: 'app-edit-book-dialog',
  imports: [ReactiveFormsModule, Dialog, Button, Message, BookCover, StoreDetailsFormComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './edit-book-dialog.html',
})
export class EditBookDialog {
  /** The book being edited; null closes the dialog. */
  readonly book = model<Book | null>(null);

  private readonly books = inject(BooksStore);
  private readonly messages = inject(MessageService);

  protected readonly visible = computed(() => this.book() !== null);
  protected readonly form = createStoreDetailsForm();
  protected readonly saving = signal(false);
  protected readonly saveError = signal<AppError | null>(null);

  constructor() {
    effect(() => {
      fillStoreDetailsForm(this.form, this.book());
      this.saveError.set(null);
    });
  }

  protected close(): void {
    this.book.set(null);
  }

  protected async save(): Promise<void> {
    const book = this.book();
    this.form.markAllAsTouched();
    if (!book || this.form.invalid) {
      return;
    }

    this.saving.set(true);
    this.saveError.set(null);
    try {
      const updated = await this.books.update(book.id, readStoreDetails(this.form));
      this.messages.add({ severity: 'success', summary: 'Saved', detail: `"${updated.title}" was updated.` });
      this.close();
    } catch (error) {
      const appError = AppError.from(error);
      applyServerErrors(this.form, appError);
      this.saveError.set(appError);
    } finally {
      this.saving.set(false);
    }
  }
}
