import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { FakeCatalogRepository } from '../../../testing/fake-repositories';
import { AppError, CatalogRepository } from '../../domain';
import { CatalogSearchStore } from './catalog-search.store';

describe('CatalogSearchStore', () => {
  let repository: FakeCatalogRepository;
  let store: CatalogSearchStore;

  beforeEach(() => {
    repository = new FakeCatalogRepository();
    TestBed.configureTestingModule({
      providers: [CatalogSearchStore, { provide: CatalogRepository, useValue: repository }],
    });
    store = TestBed.inject(CatalogSearchStore);
  });

  it('does not call the catalog for terms shorter than two characters', () => {
    store.search(' a ');

    expect(repository.terms).toEqual([]);
    expect(store.status()).toBe('idle');
  });

  it('trims the term and exposes results', () => {
    repository.result = () =>
      of({
        items: [
          {
            openLibraryKey: '/works/OL1W',
            title: 'Dune',
            author: 'Frank Herbert',
            isbn: null,
            publishedYear: 1965,
            coverUrl: null,
            alreadyInStore: false,
          },
        ],
        totalCount: 1,
        page: 1,
        pageSize: 10,
      });

    store.search('  dune ');

    expect(repository.terms).toEqual(['dune']);
    expect(store.status()).toBe('done');
    expect(store.results()).toHaveLength(1);
    expect(store.noResults()).toBe(false);
  });

  it('reports "no results" distinctly from an error', () => {
    store.search('zzzz');

    expect(store.noResults()).toBe(true);
    expect(store.error()).toBeNull();
  });

  it('reports catalog outages and can retry the same term', () => {
    repository.failWith(new AppError('unavailable', 'Open Library is down'));
    store.search('dune');

    expect(store.status()).toBe('error');
    expect(store.error()?.kind).toBe('unavailable');

    repository.result = () => of({ items: [], totalCount: 0, page: 1, pageSize: 10 });
    store.retry();

    expect(repository.terms).toEqual(['dune', 'dune']);
    expect(store.status()).toBe('done');
  });
});
