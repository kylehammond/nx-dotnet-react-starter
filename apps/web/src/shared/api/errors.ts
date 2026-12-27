export interface ApiError {
  statusCode: number;
  message: string;
}

export const isApiError = (value: unknown): value is ApiError =>
  typeof value === 'object' && value !== null && 'statusCode' in value && 'message' in value;

/** Turns anything a query or mutation can throw into one shape. */
export function toApiError(error: unknown): ApiError {
  if (isApiError(error)) return error;
  return { statusCode: 0, message: "Can't reach the API. Try again in a moment." };
}
