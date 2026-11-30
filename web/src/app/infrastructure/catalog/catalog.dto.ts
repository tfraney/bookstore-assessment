export interface CatalogResultDto {
  openLibraryKey: string;
  title: string;
  author: string;
  isbn: string | null;
  publishedYear: number | null;
  coverUrl: string | null;
  alreadyInStore: boolean;
}

export interface CatalogSearchResponseDto {
  items: CatalogResultDto[];
  totalCount: number;
  page: number;
  pageSize: number;
}
