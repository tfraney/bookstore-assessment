/** Wire shapes of the /api/books endpoints. Only infrastructure sees these. */

export interface BookDto {
  id: string;
  title: string;
  author: string;
  isbn: string | null;
  publishedYear: number | null;
  coverUrl: string | null;
  openLibraryKey: string;
  description: string | null;
  genre: string;
  price: number;
  stock: number;
}

export interface PagedResultDto<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface GenreCountDto {
  genre: string;
  count: number;
}

export interface AddBookRequestDto {
  openLibraryKey: string;
  title: string;
  author: string;
  isbn: string | null;
  publishedYear: number | null;
  coverUrl: string | null;
  description: string | null;
  genre: string;
  price: number;
  stock: number;
}

export interface UpdateBookRequestDto {
  genre: string;
  price: number;
  stock: number;
  description: string | null;
}
