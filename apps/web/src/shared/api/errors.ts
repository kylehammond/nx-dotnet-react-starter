export interface ApiError {
  statusCode: number;
  message: string;
}

/** Turns anything a query or mutation can throw into one shape. */
export function toApiError(error: unknown): ApiError {
  if (typeof error === 'object' && error !== null && 'statusCode' in error && 'message' in error) {
    return error as ApiError;
  }
  return { statusCode: 0, message: "Can't reach the API. Try again in a moment." };
}
