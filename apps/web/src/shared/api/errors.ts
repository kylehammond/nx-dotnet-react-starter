import type { Schemas } from '@app/api-client';

type ErrorResponse = Schemas['ErrorResponse'];

/** Turns anything a query or mutation can throw into the API's error shape. */
export function toErrorResponse(error: unknown): ErrorResponse {
  if (typeof error === 'object' && error !== null && 'statusCode' in error && 'message' in error) {
    return { errors: {}, ...(error as Omit<ErrorResponse, 'errors'>) };
  }
  return { statusCode: 0, message: "Can't reach the API. Try again in a moment.", errors: {} };
}
