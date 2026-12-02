// RFC 9457 problem details, as returned by the API for every error response.
export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  // Present on 400s; keys are the camelCase JSON field names.
  errors?: Record<string, string[]>
}

export class ApiError extends Error {
  readonly status: number
  readonly problem: ProblemDetails | null

  constructor(status: number, problem: ProblemDetails | null) {
    super(problem?.detail ?? problem?.title ?? `Request failed with status ${status}`)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }
}

interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE'
  body?: unknown
}

// Paths are relative to /api, which the Vite dev server proxies to the backend.
// Resolves to undefined for 204 No Content.
export async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const headers: Record<string, string> = { Accept: 'application/json' }
  if (options.body !== undefined) headers['Content-Type'] = 'application/json'

  const response = await fetch(`/api${path}`, {
    method: options.method ?? 'GET',
    headers,
    body: options.body === undefined ? undefined : JSON.stringify(options.body),
  })

  if (!response.ok) {
    throw new ApiError(response.status, await readProblem(response))
  }

  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}

async function readProblem(response: Response): Promise<ProblemDetails | null> {
  const contentType = response.headers.get('Content-Type') ?? ''
  if (!contentType.includes('json')) return null

  try {
    return (await response.json()) as ProblemDetails
  } catch {
    return null
  }
}

export interface FormErrors {
  // Messages per form field, keyed by the same names the API uses.
  fields: Record<string, string[]>
  // Anything that can't be shown next to a field: conflicts, not found, network errors.
  general: string | null
}

// Splits an error from a form submission into field messages and one general message.
// Field errors for names the form doesn't render go to `general`, so nothing is hidden.
export function toFormErrors(error: unknown, fieldNames: readonly string[]): FormErrors {
  if (!(error instanceof ApiError)) {
    return { fields: {}, general: 'Could not reach the server. Please try again.' }
  }

  const fields: Record<string, string[]> = {}
  const unmatched: string[] = []

  for (const [key, messages] of Object.entries(error.problem?.errors ?? {})) {
    if (fieldNames.includes(key)) fields[key] = messages
    else unmatched.push(...messages)
  }

  const hasFieldErrors = Object.keys(fields).length > 0
  const general = unmatched.length > 0 ? unmatched.join(' ') : hasFieldErrors ? null : error.message

  return { fields, general }
}
