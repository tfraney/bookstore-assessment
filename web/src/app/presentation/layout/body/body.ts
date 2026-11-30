import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ConfirmationService, MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { ConfirmDialog } from 'primeng/confirmdialog';
import { Message } from 'primeng/message';
import { TableLazyLoadEvent, TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { Toast } from 'primeng/toast';
import { BooksStore } from '../../../application/books/books.store';
import { AppError, Book, BookSortField } from '../../../domain';
import { AddBookDialog } from '../../books/add-book-dialog/add-book-dialog';
import { EditBookDialog } from '../../books/edit-book-dialog/edit-book-dialog';
import { BookCover } from '../../shared/book-cover';
import { GenreLabelPipe } from '../../shared/genre-label.pipe';

const SORTABLE: readonly BookSortField[] = ['title', 'author', 'publishedYear', 'genre', 'price', 'stock'];

/**
 * The books grid. Reads the books, the genre filter and loading/error state
 * from BooksStore; paging and sorting are server-side (lazy table).
 */
@Component({
  selector: 'app-body',
  imports: [
    CurrencyPipe,
    TableModule,
    Button,
    Tag,
    Message,
    Toast,
    ConfirmDialog,
    BookCover,
    GenreLabelPipe,
    AddBookDialog,
    EditBookDialog,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './body.html',
})
export class Body {
  protected readonly store = inject(BooksStore);
  private readonly confirmation = inject(ConfirmationService);
  private readonly messages = inject(MessageService);

  protected readonly addDialogOpen = signal(false);
  protected readonly editing = signal<Book | null>(null);
  protected readonly deletingId = signal<string | null>(null);

  protected readonly first = computed(() => {
    const { page, pageSize } = this.store.query();
    return (page - 1) * pageSize;
  });
  protected readonly sortOrder = computed(() => (this.store.query().sortDirection === 'asc' ? 1 : -1));

  /** The table reports paging/sorting changes here (also once on init). */
  protected onLazyLoad(event: TableLazyLoadEvent): void {
    const current = this.store.query();
    const pageSize = event.rows ?? current.pageSize;
    const sortField = typeof event.sortField === 'string' ? event.sortField : current.sortBy;

    this.store.setView({
      page: Math.floor((event.first ?? 0) / pageSize) + 1,
      pageSize,
      sortBy: SORTABLE.includes(sortField as BookSortField) ? (sortField as BookSortField) : 'title',
      sortDirection: event.sortOrder === -1 ? 'desc' : 'asc',
    });
  }

  protected confirmDelete(book: Book): void {
    this.confirmation.confirm({
      header: 'Delete book',
      message: `Remove "${book.title}" from the store? This cannot be undone.`,
      icon: 'pi pi-exclamation-triangle',
      acceptButtonProps: { label: 'Delete', severity: 'danger' },
      rejectButtonProps: { label: 'Cancel', severity: 'secondary', outlined: true },
      accept: () => this.delete(book),
    });
  }

  private async delete(book: Book): Promise<void> {
    this.deletingId.set(book.id);
    try {
      await this.store.remove(book);
      this.messages.add({ severity: 'success', summary: 'Deleted', detail: `"${book.title}" was removed.` });
    } catch (error) {
      this.messages.add({
        severity: 'error',
        summary: 'Could not delete',
        detail: AppError.from(error).message,
      });
    } finally {
      this.deletingId.set(null);
    }
  }
}
