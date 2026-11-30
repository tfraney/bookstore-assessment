export type AppErrorKind =
  | 'validation'
  | 'not-found'
  | 'conflict'
  | 'unavailable'
  | 'network'
  | 'unexpected';

/**
 * Transport-agnostic error raised by repositories. The UI reacts to `kind`
 * and never sees HTTP status codes.
 */
export class AppError extends Error {
  constructor(
    readonly kind: AppErrorKind,
    message: string,
    /** Field name (camelCase, matching domain models) to messages. */
    readonly fieldErrors: Readonly<Record<string, readonly string[]>> = {},
  ) {
    super(message);
    this.name = 'AppError';
  }

  static from(error: unknown): AppError {
    return error instanceof AppError
      ? error
      : new AppError('unexpected', 'Something went wrong. Please try again.');
  }
}
