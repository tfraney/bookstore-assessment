import {
  Book,
  BookSortField,
  GenreCount,
  isGenre,
  NewBook,
  Page,
  SortDirection,
  StoreDetails,
} from '../../domain';
import {
  AddBookRequestDto,
  BookDto,
  GenreCountDto,
  PagedResultDto,
  UpdateBookRequestDto,
} from './book.dto';

/** The API's enum names for sorting. */
const SORT_FIELDS: Readonly<Record<BookSortField, string>> = {
  title: 'Title',
  author: 'Author',
  publishedYear: 'PublishedYear',
  genre: 'Genre',
  price: 'Price',
  stock: 'Stock',
};

const SORT_DIRECTIONS: Readonly<Record<SortDirection, string>> = { asc: 'Asc', desc: 'Desc' };

export const BookMapper = {
  toBook(dto: BookDto): Book {
    if (!isGenre(dto.genre)) {
      throw new Error(`Unknown genre '${dto.genre}' received from the API.`);
    }
    return { ...dto, genre: dto.genre };
  },

  toPage(dto: PagedResultDto<BookDto>): Page<Book> {
    return { ...dto, items: dto.items.map(BookMapper.toBook) };
  },

  toGenreCounts(dtos: GenreCountDto[]): GenreCount[] {
    // Ignore genres the client does not know rather than failing the header.
    return dtos.flatMap((d) => (isGenre(d.genre) ? [{ genre: d.genre, count: d.count }] : []));
  },

  toAddRequest(book: NewBook): AddBookRequestDto {
    const { entry } = book;
    return {
      openLibraryKey: entry.openLibraryKey,
      title: entry.title,
      author: entry.author,
      isbn: entry.isbn,
      publishedYear: entry.publishedYear,
      coverUrl: entry.coverUrl,
      ...BookMapper.toUpdateRequest(book),
    };
  },

  toUpdateRequest(details: StoreDetails): UpdateBookRequestDto {
    return {
      genre: details.genre,
      price: details.price,
      stock: details.stock,
      description: details.description?.trim() || null,
    };
  },

  sortField: (field: BookSortField) => SORT_FIELDS[field],
  sortDirection: (direction: SortDirection) => SORT_DIRECTIONS[direction],
};
