import { TestBed } from '@angular/core/testing';
import { throwError } from 'rxjs';
import { aBook, FakeBookRepository } from '../../../testing/fake-repositories';
import { AppError, BookRepository, CatalogEntry } from '../../domain';
import { BooksStore } from './books.store';

describe('BooksStore', () => {
  let repository: FakeBookRepository;
  let store: BooksStore;

  beforeEach(() => {
    repository = new FakeBookRepository();
    TestBed.configureTestingModule({
      providers: [{ provide: BookRepository, useValue: repository }],
    });
    store = TestBed.inject(BooksStore);
  });

  it('loads books for the current query and exposes them', () => {
    store.reload();
    expect(store.loading()).toBe(true);

    repository.respond([aBook()], 1);

    expect(store.loading()).toBe(false);
    expect(store.books().map((b) => b.title)).toEqual(['Dune']);
    expect(store.totalCount()).toBe(1);
  });

  it('filters by genre and goes back to the first page', () => {
    store.setView({ page: 3, pageSize: 10, sortBy: 'price', sortDirection: 'desc' });

    store.setGenre('Fantasy');

    const query = repository.listCalls.at(-1)!.query;
    expect(query.genre).toBe('Fantasy');
    expect(query.page).toBe(1);
    expect(query.sortBy).toBe('price');
    expect(store.selectedGenre()).toBe('Fantasy');
  });

  it('ignores a response that arrives after a newer query was issued', () => {
    store.setGenre('Fantasy');
    const stale = repository.listCalls.at(-1)!;
    store.setGenre('History');

    stale.response.next({ items: [aBook({ title: 'Stale' })], totalCount: 1, page: 1, pageSize: 10 });
    repository.respond([aBook({ title: 'Fresh', genre: 'History' })]);

    expect(store.books().map((b) => b.title)).toEqual(['Fresh']);
  });

  it('exposes an error state when loading fails and recovers on retry', () => {
    store.reload();
    repository.listCalls.at(-1)!.response.error(new AppError('network', 'API down'));

    expect(store.status()).toBe('error');
    expect(store.error()?.message).toBe('API down');

    store.reload();
    repository.respond([]);
    expect(store.status()).toBe('loaded');
    expect(store.error()).toBeNull();
  });

  it('reloads the list and genre counts after adding a book', async () => {
    repository.counts = [{ genre: 'SciFi', count: 1 }];
    const callsBefore = repository.listCalls.length;
    const entry: CatalogEntry = {
      openLibraryKey: '/works/OL893415W',
      title: 'Dune',
      author: 'Frank Herbert',
      isbn: null,
      publishedYear: 1965,
      coverUrl: null,
      alreadyInStore: false,
    };

    await store.add({ entry, genre: 'SciFi', price: 10, stock: 1, description: null });

    expect(repository.added).toHaveLength(1);
    expect(repository.listCalls.length).toBe(callsBefore + 1);
    expect(store.totalInStore()).toBe(1);
  });

  it('rejects with the AppError when adding fails', async () => {
    repository.addResult = () => throwError(() => new AppError('conflict', 'Already in the store'));

    await expect(
      store.add({ entry: {} as CatalogEntry, genre: 'SciFi', price: 1, stock: 0, description: null }),
    ).rejects.toMatchObject({ kind: 'conflict' });
  });
});
