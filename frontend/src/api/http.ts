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
  // Empty and undefined values are left out of the query string.
  query?: Record<string, string | number | undefined>
}

// Paths use the Vite /api proxy; 204 responses resolve to undefined.
export async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const headers: Record<string, string> = { Accept: 'application/json' }
  if (options.body !== undefined) headers['Content-Type'] = 'application/json'

  const response = await fetch(`/api${path}${toQueryString(options.query)}`, {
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

function toQueryString(query: RequestOptions['query']): string {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(query ?? {})) {
    if (value !== undefined && value !== '') params.set(key, String(value))
  }
  const text = params.toString()
  return text ? `?${text}` : ''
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
  fields: Record<string, string[]>
  general: string | null
}

// Separate field validation messages from errors that need a form-level message.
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
