import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError, request } from '../http'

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
