import { Observable } from 'rxjs';
import { CatalogPage } from '../models/catalog';

/** Port for searching the external catalog (proxied through our API). */
export abstract class CatalogRepository {
  abstract search(term: string): Observable<CatalogPage>;
}
