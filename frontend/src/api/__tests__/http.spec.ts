import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError, request, toFormErrors } from '../http'

function mockFetch(response: Response) {
  const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(response)
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

describe('request', () => {
  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('prefixes the path with /api and returns the parsed body', async () => {
    const fetchMock = mockFetch(Response.json([{ id: 1, name: 'Nintendo' }]))

    const result = await request<{ id: number; name: string }[]>('/manufacturers')

    expect(fetchMock).toHaveBeenCalledWith('/api/manufacturers', expect.anything())
    expect(result).toEqual([{ id: 1, name: 'Nintendo' }])
  })

  it('adds query parameters, leaving out empty and undefined values', async () => {
    const fetchMock = mockFetch(Response.json([]))

    await request('/consoles', {
      query: { search: 'mega drive', sort: undefined, dir: '', manufacturerId: 2 },
    })

    expect(fetchMock).toHaveBeenCalledWith(
      '/api/consoles?search=mega+drive&manufacturerId=2',
      expect.anything(),
    )
  })

  it('throws an ApiError carrying the problem details on an error response', async () => {
    mockFetch(
      new Response(JSON.stringify({ title: 'Conflict', status: 409, detail: 'Has consoles.' }), {
        status: 409,
        headers: { 'Content-Type': 'application/problem+json' },
      }),
    )

    const error = await request('/manufacturers/1').catch((e: unknown) => e)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({
      status: 409,
      message: 'Has consoles.',
      problem: { title: 'Conflict' },
    })
  })

  it('sends a JSON body and resolves to undefined on 204 No Content', async () => {
    const fetchMock = mockFetch(new Response(null, { status: 204 }))

    const result = await request('/manufacturers/1', { method: 'PUT', body: { name: 'Sega' } })

    expect(result).toBeUndefined()
    const [, init] = fetchMock.mock.calls[0]!
    expect(init).toMatchObject({ method: 'PUT', body: '{"name":"Sega"}' })
    expect(init?.headers).toMatchObject({ 'Content-Type': 'application/json' })
  })

  it('falls back to a generic message when the error body is not JSON', async () => {
    mockFetch(new Response('Bad Gateway', { status: 502 }))

    const error = await request('/manufacturers').catch((e: unknown) => e)

    expect(error).toMatchObject({
      status: 502,
      problem: null,
      message: 'Request failed with status 502',
    })
  })
})

describe('toFormErrors', () => {
  const fields = ['name', 'foundedYear'] as const

  it('puts validation errors for rendered fields next to those fields', () => {
    const error = new ApiError(400, {
      title: 'One or more validation errors occurred.',
      errors: { name: ['The Name field is required.'], foundedYear: ['Cannot be in the future.'] },
    })

    expect(toFormErrors(error, fields)).toEqual({
      fields: { name: ['The Name field is required.'], foundedYear: ['Cannot be in the future.'] },
      general: null,
    })
  })

  it('moves errors for fields the form does not render into the general message', () => {
    const error = new ApiError(400, {
      errors: { name: ['Too long.'], $: ['Malformed JSON.'] },
    })

    expect(toFormErrors(error, fields)).toEqual({
      fields: { name: ['Too long.'] },
      general: 'Malformed JSON.',
    })
  })

  it('uses the problem detail as the general message for non-validation errors', () => {
    const error = new ApiError(409, {
      title: 'Conflict',
      detail: "A manufacturer named 'Sega' already exists.",
    })

    expect(toFormErrors(error, fields)).toEqual({
      fields: {},
      general: "A manufacturer named 'Sega' already exists.",
    })
  })

  it('reports a network failure as a general message', () => {
    expect(toFormErrors(new TypeError('Failed to fetch'), fields)).toEqual({
      fields: {},
      general: 'Could not reach the server. Please try again.',
    })
  })
})
