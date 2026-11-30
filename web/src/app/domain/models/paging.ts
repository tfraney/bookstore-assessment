import { Genre } from './genre';

export interface Page<T> {
  readonly items: readonly T[];
  readonly totalCount: number;
  readonly page: number;
  readonly pageSize: number;
}

export type BookSortField = 'title' | 'author' | 'publishedYear' | 'genre' | 'price' | 'stock';
export type SortDirection = 'asc' | 'desc';

/** Everything that decides which slice of the store's books is shown. */
export interface BookQuery {
  readonly genre: Genre | null;
  readonly page: number;
  readonly pageSize: number;
  readonly sortBy: BookSortField;
  readonly sortDirection: SortDirection;
}

export function emptyPage<T>(pageSize: number): Page<T> {
  return { items: [], totalCount: 0, page: 1, pageSize };
}
