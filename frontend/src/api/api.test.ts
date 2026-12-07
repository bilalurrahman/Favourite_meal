import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError, searchMeals } from './api.ts'
import type { Meal } from './types.ts'

const fetchMock = vi.fn<typeof fetch>()

beforeEach(() => {
  vi.stubGlobal('fetch', fetchMock)
})

afterEach(() => {
  fetchMock.mockReset()
  vi.unstubAllGlobals()
})

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

const casserole: Meal = {
  mealId: '52772',
  name: 'Teriyaki Chicken Casserole',
  category: 'Chicken',
  area: 'Japanese',
  thumbnailUrl: 'https://www.themealdb.com/images/media/meals/wvpsxx1468256321.jpg',
  isFavorite: false,
}

describe('searchMeals', () => {
  it('api: sends the query URL-encoded, with the abort signal', async () => {
    fetchMock.mockResolvedValue(jsonResponse([]))
    const controller = new AbortController()

    await searchMeals('mac & cheese', controller.signal)

    expect(fetchMock).toHaveBeenCalledTimes(1)
    const [url, init] = fetchMock.mock.calls[0]
    expect(url).toBe('/api/meals/search?q=mac%20%26%20cheese')
    expect(init?.signal).toBe(controller.signal)
  })

  it('api: a 2xx response resolves with the parsed JSON', async () => {
    fetchMock.mockResolvedValue(jsonResponse([casserole]))

    await expect(searchMeals('teriyaki')).resolves.toEqual([casserole])
  })

  it('api: a non-2xx { code, message } response rejects with that ApiError', async () => {
    fetchMock.mockResolvedValue(
      jsonResponse({ code: 'UPSTREAM_UNAVAILABLE', message: 'Try again.' }, 502),
    )

    const error = await searchMeals('teriyaki').catch((e: unknown) => e)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({
      status: 502,
      code: 'UPSTREAM_UNAVAILABLE',
      message: 'Try again.',
    })
  })

  it('api: a non-2xx response with a non-JSON body rejects with UNEXPECTED_RESPONSE', async () => {
    fetchMock.mockResolvedValue(new Response('<h1>Bad gateway</h1>', { status: 502 }))

    const error = await searchMeals('teriyaki').catch((e: unknown) => e)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 502, code: 'UNEXPECTED_RESPONSE' })
  })

  it('api: a rejected fetch rejects with status 0 and NETWORK_ERROR', async () => {
    fetchMock.mockRejectedValue(new TypeError('Failed to fetch'))

    const error = await searchMeals('teriyaki').catch((e: unknown) => e)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 0, code: 'NETWORK_ERROR' })
  })

  it('api: an aborted request rejects with the AbortError, not NETWORK_ERROR', async () => {
    const abortError = new DOMException('The operation was aborted.', 'AbortError')
    fetchMock.mockRejectedValue(abortError)

    await expect(searchMeals('teriyaki')).rejects.toBe(abortError)
  })
})
