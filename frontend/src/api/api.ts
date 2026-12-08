import type { ApiErrorBody, Favorite, Meal } from './types.ts'

/**
 * Every failed call rejects with an ApiError, except an aborted one, which rejects
 * with the original AbortError. `code` is the backend's error code, or one of two
 * codes that exist only here: NETWORK_ERROR (status 0) and UNEXPECTED_RESPONSE.
 */
export class ApiError extends Error {
  readonly status: number
  readonly code: string

  constructor(status: number, code: string, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.code = code
  }
}

export function searchMeals(query: string, signal?: AbortSignal): Promise<Meal[]> {
  return request<Meal[]>(`/api/meals/search?q=${encodeURIComponent(query)}`, { signal })
}

/** Saves a meal. The backend looks it up by id and stores what TheMealDB has. */
export function addFavorite(mealId: string): Promise<Favorite> {
  return request<Favorite>('/api/favorites', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ mealId }),
  })
}

/** All favorites, newest first. */
export function getFavorites(signal?: AbortSignal): Promise<Favorite[]> {
  return request<Favorite[]>('/api/favorites', { signal })
}

/** Removes a favorite. The 204 response has no body, so none is read. */
export async function removeFavorite(mealId: string): Promise<void> {
  await send(`/api/favorites/${encodeURIComponent(mealId)}`, { method: 'DELETE' })
}

/** Sends the request and returns the response if it is 2xx. Otherwise rejects with an ApiError. */
async function send(url: string, init: RequestInit): Promise<Response> {
  let response: Response
  try {
    response = await fetch(url, init)
  } catch (error) {
    if (isAbortError(error)) throw error
    throw new ApiError(0, 'NETWORK_ERROR', 'Could not reach the server.')
  }

  if (!response.ok) {
    throw await toApiError(response)
  }

  return response
}

/** Like `send`, then reads the JSON body. */
async function request<T>(url: string, init: RequestInit): Promise<T> {
  const response = await send(url, init)

  try {
    return (await response.json()) as T
  } catch (error) {
    if (isAbortError(error)) throw error
    throw unexpectedResponse(response.status)
  }
}

async function toApiError(response: Response): Promise<ApiError> {
  try {
    const body: unknown = await response.json()
    if (isApiErrorBody(body)) {
      return new ApiError(response.status, body.code, body.message)
    }
  } catch (error) {
    if (isAbortError(error)) throw error
  }
  return unexpectedResponse(response.status)
}

function unexpectedResponse(status: number): ApiError {
  return new ApiError(status, 'UNEXPECTED_RESPONSE', `Unexpected response from the server (HTTP ${status}).`)
}

function isApiErrorBody(body: unknown): body is ApiErrorBody {
  return (
    typeof body === 'object' &&
    body !== null &&
    typeof (body as Record<string, unknown>).code === 'string' &&
    typeof (body as Record<string, unknown>).message === 'string'
  )
}

function isAbortError(error: unknown): boolean {
  return (
    typeof error === 'object' &&
    error !== null &&
    (error as { name?: unknown }).name === 'AbortError'
  )
}
