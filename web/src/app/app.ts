import { ChangeDetectionStrategy, Component } from '@angular/core';
import { Body } from './presentation/layout/body/body';
import { Footer } from './presentation/layout/footer/footer';
import { Header } from './presentation/layout/header/header';

/**
 * Application shell: exactly three sibling components. They share state
 * through BooksStore rather than through inputs and outputs.
 */
@Component({
  selector: 'app-root',
  imports: [Header, Body, Footer],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-header />
    <app-body />
    <app-footer />
  `,
  host: { class: 'flex min-h-screen flex-col' },
})
export class App {}
