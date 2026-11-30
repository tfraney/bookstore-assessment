import { HttpErrorResponse } from '@angular/common/http';
import { AppError } from '../../domain';
import { toAppError } from './http-error.mapper';

describe('toAppError', () => {
  it('maps validation problem details and camel-cases field names', () => {
    const error = toAppError(
      new HttpErrorResponse({
        status: 400,
        error: { title: 'One or more validation errors occurred.', errors: { Price: ['Too high'] } },
      }),
    );

    expect(error.kind).toBe('validation');
    expect(error.fieldErrors).toEqual({ price: ['Too high'] });
  });

  it.each([
    [404, 'not-found'],
    [409, 'conflict'],
    [503, 'unavailable'],
    [500, 'unexpected'],
  ] as const)('maps status %i to %s', (status, kind) => {
    expect(toAppError(new HttpErrorResponse({ status, error: { detail: 'x' } })).kind).toBe(kind);
  });

  it('prefers the problem detail as the message', () => {
    const error = toAppError(
      new HttpErrorResponse({ status: 409, error: { title: 'Already exists.', detail: "'Dune' is already in the store." } }),
    );

    expect(error.message).toBe("'Dune' is already in the store.");
  });

  it('treats status 0 as the API being unreachable', () => {
    expect(toAppError(new HttpErrorResponse({ status: 0 })).kind).toBe('network');
  });

  it('passes through an existing AppError', () => {
    const original = new AppError('conflict', 'dup');
    expect(toAppError(original)).toBe(original);
  });
});
