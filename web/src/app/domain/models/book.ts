import { CatalogEntry } from './catalog';
import { Genre } from './genre';

/** A book owned by the store. */
export interface Book {
  readonly id: string;
  // Copied from Open Library when the book was added; read-only afterwards.
  readonly title: string;
  readonly author: string;
  readonly isbn: string | null;
  readonly publishedYear: number | null;
  readonly coverUrl: string | null;
  readonly openLibraryKey: string;
  // Owned by the store.
  readonly description: string | null;
  readonly genre: Genre;
  readonly price: number;
  readonly stock: number;
}

/** The fields the store owns and the user can edit. */
export interface StoreDetails {
  readonly genre: Genre;
  readonly price: number;
  readonly stock: number;
  readonly description: string | null;
}

/** What gets persisted when adding: the selected catalog entry plus store details. */
export interface NewBook extends StoreDetails {
  readonly entry: CatalogEntry;
}
