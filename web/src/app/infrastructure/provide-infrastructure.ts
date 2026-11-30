import { provideHttpClient, withFetch } from '@angular/common/http';
import { EnvironmentProviders, makeEnvironmentProviders } from '@angular/core';
import { BookRepository, CatalogRepository } from '../domain';
import { HttpBookRepository } from './books/http-book.repository';
import { HttpCatalogRepository } from './catalog/http-catalog.repository';

/**
 * Binds the domain ports to their HTTP adapters. This is the only place that
 * decides where data comes from; swapping in fakes means changing this list.
 */
export function provideInfrastructure(): EnvironmentProviders {
  return makeEnvironmentProviders([
    provideHttpClient(withFetch()),
    { provide: BookRepository, useClass: HttpBookRepository },
    { provide: CatalogRepository, useClass: HttpCatalogRepository },
  ]);
}
