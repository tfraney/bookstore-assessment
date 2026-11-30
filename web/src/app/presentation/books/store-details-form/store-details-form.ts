import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { InputNumber } from 'primeng/inputnumber';
import { Select } from 'primeng/select';
import { Textarea } from 'primeng/textarea';
import { AppError, Book, Genre, GENRE_LABELS, GENRES, StoreDetails } from '../../../domain';

/** Limits mirror the API validators so most mistakes are caught before a round trip. */
const MAX_PRICE = 10_000;
const MAX_STOCK = 100_000;
const MAX_DESCRIPTION = 4_000;

export type StoreDetailsForm = FormGroup<{
  genre: FormControl<Genre | null>;
  price: FormControl<number | null>;
  stock: FormControl<number | null>;
  description: FormControl<string>;
}>;

export function createStoreDetailsForm(): StoreDetailsForm {
  return new FormGroup({
    genre: new FormControl<Genre | null>(null, Validators.required),
    price: new FormControl<number | null>(null, [
      Validators.required,
      Validators.min(0),
      Validators.max(MAX_PRICE),
    ]),
    stock: new FormControl<number | null>(0, [Validators.min(0), Validators.max(MAX_STOCK)]),
    description: new FormControl('', {
      nonNullable: true,
      validators: Validators.maxLength(MAX_DESCRIPTION),
    }),
  });
}

export function fillStoreDetailsForm(form: StoreDetailsForm, book: Book | null): void {
  form.reset({
    genre: book?.genre ?? null,
    price: book?.price ?? null,
    stock: book?.stock ?? 0,
    description: book?.description ?? '',
  });
}

/** Only call on a valid form: genre and price are required. */
export function readStoreDetails(form: StoreDetailsForm): StoreDetails {
  const value = form.getRawValue();
  return {
    genre: value.genre!,
    price: value.price!,
    stock: value.stock ?? 0,
    description: value.description.trim() || null,
  };
}

/** Shows API validation messages next to the matching fields. */
export function applyServerErrors(form: StoreDetailsForm, error: AppError): void {
  for (const [field, messages] of Object.entries(error.fieldErrors)) {
    const control = form.get(field);
    if (control && messages.length > 0) {
      control.setErrors({ server: messages[0] });
      control.markAsTouched();
    }
  }
}

/** The store-owned fields (genre, price, stock, description), shared by add and edit. */
@Component({
  selector: 'app-store-details-form',
  imports: [ReactiveFormsModule, Select, InputNumber, Textarea],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './store-details-form.html',
})
export class StoreDetailsFormComponent {
  readonly form = input.required<StoreDetailsForm>();

  protected readonly genreOptions = GENRES.map((genre) => ({ label: GENRE_LABELS[genre], value: genre }));

  protected errorFor(control: AbstractControl): string | null {
    if (!control.touched || !control.errors) {
      return null;
    }
    const errors = control.errors;
    if (errors['server']) return errors['server'] as string;
    if (errors['required']) return 'Required.';
    if (errors['min']) return `Must be at least ${errors['min'].min}.`;
    if (errors['max']) return `Must be at most ${errors['max'].max.toLocaleString()}.`;
    if (errors['maxlength']) return `At most ${errors['maxlength'].requiredLength} characters.`;
    return 'Invalid value.';
  }
}
