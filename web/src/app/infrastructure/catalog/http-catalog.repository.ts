import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, Observable, throwError } from 'rxjs';
import { CatalogPage, CatalogRepository } from '../../domain';
import { API_BASE_URL } from '../http/api-base-url';
import { toAppError } from '../http/http-error.mapper';
import { CatalogSearchResponseDto } from './catalog.dto';

/**
 * {@link CatalogRepository} that calls our API's /catalog/search proxy.
 * The browser never talks to Open Library directly.
 */
@Injectable()
export class HttpCatalogRepository extends CatalogRepository {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${inject(API_BASE_URL)}/catalog`;

  search(term: string): Observable<CatalogPage> {
    const params = new HttpParams().set('q', term).set('pageSize', 10);

    // The DTO already matches the domain shape, so no mapping step is needed.
    return this.http
      .get<CatalogSearchResponseDto>(`${this.baseUrl}/search`, { params })
      .pipe(catchError((error: unknown) => throwError(() => toAppError(error))));
  }
}
