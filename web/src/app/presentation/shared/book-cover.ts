import { ChangeDetectionStrategy, Component, input, signal } from '@angular/core';

/** Cover thumbnail with a placeholder when there is no cover or it fails to load. */
@Component({
  selector: 'app-book-cover',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (src() && !failed()) {
      <img
        [src]="src()"
        [alt]="'Cover of ' + title()"
        loading="lazy"
        class="h-full w-full rounded object-cover shadow-sm"
        (error)="failed.set(true)"
      />
    } @else {
      <div
        class="flex h-full w-full items-center justify-center rounded bg-surface-100 text-surface-400"
        [attr.aria-label]="'No cover for ' + title()"
      >
        <i class="pi pi-book"></i>
      </div>
    }
  `,
  host: { class: 'block' },
})
export class BookCover {
  readonly src = input<string | null>(null);
  readonly title = input('');
  protected readonly failed = signal(false);
}
