import { Page } from './paging';

/** A transient Open Library search result. Never stored as-is. */
export interface CatalogEntry {
  readonly openLibraryKey: string;
  readonly title: string;
  readonly author: string;
  readonly isbn: string | null;
  readonly publishedYear: number | null;
  readonly coverUrl: string | null;
  /** True when the store already owns this work, so it cannot be added again. */
  readonly alreadyInStore: boolean;
}

export type CatalogPage = Page<CatalogEntry>;
