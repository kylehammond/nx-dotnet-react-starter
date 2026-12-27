export interface ApiError {
  /** 0 when the API couldn't be reached. */
  statusCode: number;
  message: string;
  /** Finds this error in the API's logs. */
  reference?: string;
}

export const isApiError = (value: unknown): value is ApiError =>
  typeof value === 'object' && value !== null && 'statusCode' in value && 'message' in value;

/** What the API sends for every error; `errors` says which input was wrong. */
interface Problem {
  traceId?: string;
  errors?: { reason: string }[];
}

export function fromProblem(statusCode: number, body: unknown): ApiError {
  const problem = (typeof body === 'object' && body !== null ? body : {}) as Problem;
  const reasons = Array.isArray(problem.errors) ? problem.errors.map((e) => e.reason).join(' ') : '';
  if (statusCode === 429) return { statusCode, message: 'Too many requests. Wait a minute, then try again.' };
  // Only our own mistakes need looking up in the logs.
  if (statusCode < 500 && reasons) return { statusCode, message: reasons };
  return { statusCode, message: 'Something went wrong. Try again in a moment.', reference: problem.traceId };
}

export const unreachable: ApiError = { statusCode: 0, message: "Can't reach the API. Try again in a moment." };

/** Turns anything a page can throw into one shape. What isn't from the API is a bug in the page. */
export const toApiError = (error: unknown): ApiError =>
  isApiError(error) ? error : { statusCode: -1, message: 'Something went wrong on this page.' };
