import { BookMapper } from './book.mapper';

describe('BookMapper', () => {
  it('flattens a selected catalog entry and store details into the add request', () => {
    const request = BookMapper.toAddRequest({
      entry: {
        openLibraryKey: '/works/OL1W',
        title: 'Dune',
        author: 'Frank Herbert',
        isbn: '9780441172719',
        publishedYear: 1965,
        coverUrl: 'https://covers.openlibrary.org/b/id/1-M.jpg',
        alreadyInStore: false,
      },
      genre: 'SciFi',
      price: 9.5,
      stock: 2,
      description: '   ',
    });

    expect(request).toEqual({
      openLibraryKey: '/works/OL1W',
      title: 'Dune',
      author: 'Frank Herbert',
      isbn: '9780441172719',
      publishedYear: 1965,
      coverUrl: 'https://covers.openlibrary.org/b/id/1-M.jpg',
      genre: 'SciFi',
      price: 9.5,
      stock: 2,
      description: null,
    });
  });

  it('drops genres the client does not know from the counts', () => {
    expect(
      BookMapper.toGenreCounts([
        { genre: 'SciFi', count: 2 },
        { genre: 'Poetry', count: 1 },
      ]),
    ).toEqual([{ genre: 'SciFi', count: 2 }]);
  });

  it('uses the API enum names for sorting', () => {
    expect(BookMapper.sortField('publishedYear')).toBe('PublishedYear');
    expect(BookMapper.sortDirection('desc')).toBe('Desc');
  });
});
