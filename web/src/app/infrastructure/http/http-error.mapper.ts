import { HttpErrorResponse } from '@angular/common/http';
import { AppError, AppErrorKind } from '../../domain';

/** RFC 7807 problem details as returned by the API. */
interface ProblemDetails {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

const KIND_BY_STATUS: Readonly<Record<number, AppErrorKind>> = {
  400: 'validation',
  404: 'not-found',
  409: 'conflict',
  503: 'unavailable',
  504: 'unavailable',
};

/** Translates an HTTP failure into a transport-agnostic {@link AppError}. */
export function toAppError(error: unknown): AppError {
  if (!(error instanceof HttpErrorResponse)) {
    return AppError.from(error);
  }

  if (error.status === 0) {
    return new AppError('network', 'Cannot reach the Book Store API. Is it running?');
  }

  const problem = isProblemDetails(error.error) ? error.error : {};
  const kind = KIND_BY_STATUS[error.status] ?? 'unexpected';
  const message =
    problem.detail ?? problem.title ?? 'Something went wrong. Please try again.';

  return new AppError(kind, message, camelCaseKeys(problem.errors ?? {}));
}

function isProblemDetails(body: unknown): body is ProblemDetails {
  return typeof body === 'object' && body !== null;
}

/** The API reports C# property names ("Price"); the domain uses camelCase. */
function camelCaseKeys(errors: Record<string, string[]>): Record<string, string[]> {
  return Object.fromEntries(
    Object.entries(errors).map(([key, messages]) => [
      key.charAt(0).toLowerCase() + key.slice(1),
      messages,
    ]),
  );
}
