/** A meal as returned by `GET /api/meals/search` (spec section 4). */
export interface Meal {
  mealId: string
  name: string
  category: string | null
  area: string | null
  thumbnailUrl: string | null
  isFavorite: boolean
}

/** A saved meal, as returned by `POST /api/favorites` (spec section 4). */
export interface Favorite {
  mealId: string
  name: string
  category: string | null
  area: string | null
  thumbnailUrl: string | null
  /** ISO 8601 UTC, for example `2026-12-07T10:00:00.123Z`. */
  addedAtUtc: string
}

/** The body of every error response from the backend. */
export interface ApiErrorBody {
  code: string
  message: string
}
