/** A meal as returned by `GET /api/meals/search` (spec section 4). */
export interface Meal {
  mealId: string
  name: string
  category: string | null
  area: string | null
  thumbnailUrl: string | null
  isFavorite: boolean
}

/** The body of every error response from the backend. */
export interface ApiErrorBody {
  code: string
  message: string
}
