import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { definePreset } from '@primeuix/themes';
import Aura from '@primeuix/themes/aura';
import { ConfirmationService, MessageService } from 'primeng/api';
import { providePrimeNG } from 'primeng/config';
import { provideInfrastructure } from './infrastructure/provide-infrastructure';

/** Aura with violet as the primary colour, to match the McYippy logo. */
const McYippyPreset = definePreset(Aura, {
  semantic: {
    primary: Object.fromEntries(
      [50, 100, 200, 300, 400, 500, 600, 700, 800, 900, 950].map((shade) => [shade, `{violet.${shade}}`]),
    ),
  },
});

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideInfrastructure(),
    providePrimeNG({
      theme: {
        preset: McYippyPreset,
        options: {
          // Light theme only; PrimeNG styles go in their own CSS layer (see styles.css).
          darkModeSelector: '.app-dark',
          cssLayer: { name: 'primeng', order: 'theme, base, primeng' },
        },
      },
    }),
    MessageService,
    ConfirmationService,
  ],
};
