import { useEffect, useRef, useState, type FormEvent } from 'react'
import { addFavorite, ApiError, searchMeals } from '../api/api.ts'
import type { Meal } from '../api/types.ts'
import { MealCard } from '../components/MealCard.tsx'
import styles from './SearchPage.module.css'

const MIN_QUERY_LENGTH = 2
const MAX_QUERY_LENGTH = 100
/** How long the user must stop typing before the search runs by itself. */
const SEARCH_DELAY_MS = 400

const ADD_FAILED = 'Could not add this meal. Please try again.'
const MEAL_GONE = 'This meal is no longer available.'

type SearchState =
  | { status: 'idle' }
  | { status: 'loading' }
  | { status: 'failed' }
  | { status: 'done'; query: string; meals: Meal[] }

/** An "Add to favorites" click that is still running or has failed, kept per card. */
type AddState = { status: 'pending' } | { status: 'failed'; message: string }

export function SearchPage() {
  const [text, setText] = useState('')
  const [search, setSearch] = useState<SearchState>({ status: 'idle' })
  const [adds, setAdds] = useState<Record<string, AddState>>({})
  // Meals saved on this page. A search that was already running when an add ended can still
  // return them with isFavorite false, so this keeps their cards saved.
  const [saved, setSaved] = useState<ReadonlySet<string>>(() => new Set())
  const runningSearch = useRef<AbortController | null>(null)
  // The search that runs once the user stops typing.
  const pendingSearch = useRef<ReturnType<typeof setTimeout> | undefined>(undefined)

  // Stop a running search, and the one waiting for a pause, when the page goes away.
  useEffect(() => {
    const searches = runningSearch
    const waiting = pendingSearch
    return () => {
      clearTimeout(waiting.current)
      searches.current?.abort()
    }
  }, [])

  const query = text.trim()
  const canSearch = query.length >= MIN_QUERY_LENGTH

  function handleTextChange(value: string) {
    setText(value)
    const nextQuery = value.trim()
    // Spaces around the text don't change the search, so they don't restart the wait.
    if (nextQuery === query) return

    clearTimeout(pendingSearch.current)
    if (nextQuery.length < MIN_QUERY_LENGTH) {
      resetSearch()
      return
    }
    pendingSearch.current = setTimeout(() => void runSearch(nextQuery), SEARCH_DELAY_MS)
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!canSearch) return

    // Search now, so the search that was waiting for a pause must not run as well.
    clearTimeout(pendingSearch.current)
    await runSearch(query)
  }

  async function runSearch(searchQuery: string) {
    runningSearch.current?.abort()
    const controller = new AbortController()
    runningSearch.current = controller
    setSearch({ status: 'loading' })
    keepPendingAdds()

    try {
      const meals = await searchMeals(searchQuery, controller.signal)
      if (!controller.signal.aborted) setSearch({ status: 'done', query: searchQuery, meals })
    } catch {
      if (!controller.signal.aborted) setSearch({ status: 'failed' })
    }
  }

  /** Back to how the page looks on first load: no search running, nothing shown. */
  function resetSearch() {
    runningSearch.current?.abort()
    runningSearch.current = null
    setSearch({ status: 'idle' })
    keepPendingAdds()
  }

  // Errors belong to the old results. An add that is still running stays pending, so its
  // card can't send a second request, and its result lands on the right card when it ends.
  function keepPendingAdds() {
    setAdds((current) =>
      Object.fromEntries(Object.entries(current).filter(([, add]) => add.status === 'pending')),
    )
  }

  async function handleAdd(mealId: string) {
    setAdds((current) => ({ ...current, [mealId]: { status: 'pending' } }))

    try {
      await addFavorite(mealId)
      markSaved(mealId)
    } catch (error) {
      if (error instanceof ApiError && error.code === 'ALREADY_FAVORITE') {
        markSaved(mealId)
        return
      }

      const message = error instanceof ApiError && error.code === 'MEAL_NOT_FOUND' ? MEAL_GONE : ADD_FAILED
      setAdds((current) => ({ ...current, [mealId]: { status: 'failed', message } }))
    }
  }

  function markSaved(mealId: string) {
    setSaved((current) => new Set(current).add(mealId))
    setAdds((current) => {
      const next = { ...current }
      delete next[mealId]
      return next
    })
  }

  function actionsFor(meal: Meal) {
    if (meal.isFavorite || saved.has(meal.mealId)) {
      return (
        <button className={styles.savedButton} type="button" disabled>
          Saved
        </button>
      )
    }

    return (
      <button
        className={styles.addButton}
        type="button"
        disabled={adds[meal.mealId]?.status === 'pending'}
        onClick={() => void handleAdd(meal.mealId)}
      >
        Add to favorites
      </button>
    )
  }

  function errorFor(meal: Meal) {
    const add = adds[meal.mealId]
    return add?.status === 'failed' ? add.message : undefined
  }

  return (
    <section aria-labelledby="search-heading">
      <h2 id="search-heading">Search meals</h2>

      <form className={styles.form} role="search" onSubmit={handleSubmit}>
        <div className={styles.field}>
          <label htmlFor="meal-search">Meal name</label>
          <input
            id="meal-search"
            className={styles.input}
            type="search"
            value={text}
            maxLength={MAX_QUERY_LENGTH}
            onChange={(event) => handleTextChange(event.target.value)}
          />
        </div>
        <button className={styles.searchButton} type="submit" disabled={!canSearch}>
          Search
        </button>
      </form>

      {search.status === 'loading' && (
        <p className={styles.message} role="status">
          Searching…
        </p>
      )}

      {search.status === 'failed' && (
        <p className={styles.error} role="alert">
          Meal search is unavailable right now. Please try again.
        </p>
      )}

      {search.status === 'done' && search.meals.length === 0 && (
        <p className={styles.message}>{`No meals found for '${search.query}'`}</p>
      )}

      {search.status === 'done' && search.meals.length > 0 && (
        <ul className={styles.results}>
          {search.meals.map((meal) => (
            <li key={meal.mealId}>
              <MealCard meal={meal} actions={actionsFor(meal)} error={errorFor(meal)} />
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
