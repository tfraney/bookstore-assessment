import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, map, Observable, throwError } from 'rxjs';
import {
  Book,
  BookQuery,
  BookRepository,
  GenreCount,
  NewBook,
  Page,
  StoreDetails,
} from '../../domain';
import { API_BASE_URL } from '../http/api-base-url';
import { toAppError } from '../http/http-error.mapper';
import { BookDto, GenreCountDto, PagedResultDto } from './book.dto';
import { BookMapper } from './book.mapper';

/** {@link BookRepository} backed by the Book Store REST API. */
@Injectable()
export class HttpBookRepository extends BookRepository {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${inject(API_BASE_URL)}/books`;

  list(query: BookQuery): Observable<Page<Book>> {
    let params = new HttpParams()
      .set('page', query.page)
      .set('pageSize', query.pageSize)
      .set('sortBy', BookMapper.sortField(query.sortBy))
      .set('sortDirection', BookMapper.sortDirection(query.sortDirection));
    if (query.genre) {
      params = params.set('genre', query.genre);
    }

    return this.http
      .get<PagedResultDto<BookDto>>(this.baseUrl, { params })
      .pipe(map(BookMapper.toPage), catchError(rethrowAsAppError));
  }

  countByGenre(): Observable<readonly GenreCount[]> {
    return this.http
      .get<GenreCountDto[]>(`${this.baseUrl}/genres`)
      .pipe(map(BookMapper.toGenreCounts), catchError(rethrowAsAppError));
  }

  add(book: NewBook): Observable<Book> {
    return this.http
      .post<BookDto>(this.baseUrl, BookMapper.toAddRequest(book))
      .pipe(map(BookMapper.toBook), catchError(rethrowAsAppError));
  }

  update(id: string, details: StoreDetails): Observable<Book> {
    return this.http
      .put<BookDto>(`${this.baseUrl}/${encodeURIComponent(id)}`, BookMapper.toUpdateRequest(details))
      .pipe(map(BookMapper.toBook), catchError(rethrowAsAppError));
  }

  remove(id: string): Observable<void> {
    return this.http
      .delete<void>(`${this.baseUrl}/${encodeURIComponent(id)}`)
      .pipe(catchError(rethrowAsAppError));
  }
}

function rethrowAsAppError(error: unknown): Observable<never> {
  return throwError(() => toAppError(error));
}
