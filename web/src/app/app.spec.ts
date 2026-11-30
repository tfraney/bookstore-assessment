import { TestBed } from '@angular/core/testing';
import { ConfirmationService, MessageService } from 'primeng/api';
import { FakeBookRepository, FakeCatalogRepository } from '../testing/fake-repositories';
import { App } from './app';
import { BookRepository, CatalogRepository } from './domain';

describe('App shell', () => {
  it('renders Header, Body and Footer as direct siblings', async () => {
    TestBed.configureTestingModule({
      imports: [App],
      providers: [
        { provide: BookRepository, useValue: new FakeBookRepository() },
        { provide: CatalogRepository, useValue: new FakeCatalogRepository() },
        MessageService,
        ConfirmationService,
      ],
    });

    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();

    const children = Array.from((fixture.nativeElement as HTMLElement).children).map((c) =>
      c.tagName.toLowerCase(),
    );
    expect(children).toEqual(['app-header', 'app-body', 'app-footer']);
  });
});
