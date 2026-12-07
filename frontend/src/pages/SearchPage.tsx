import { useEffect, useRef, useState, type FormEvent } from 'react'
import { searchMeals } from '../api/api.ts'
import type { Meal } from '../api/types.ts'
import { MealCard } from '../components/MealCard.tsx'
import styles from './SearchPage.module.css'

const MIN_QUERY_LENGTH = 2
const MAX_QUERY_LENGTH = 100

type SearchState =
  | { status: 'idle' }
  | { status: 'loading' }
  | { status: 'failed' }
  | { status: 'done'; query: string; meals: Meal[] }

export function SearchPage() {
  const [text, setText] = useState('')
  const [search, setSearch] = useState<SearchState>({ status: 'idle' })
  const runningSearch = useRef<AbortController | null>(null)

  // Stop a running search when the page goes away.
  useEffect(() => {
    const searches = runningSearch
    return () => searches.current?.abort()
  }, [])

  const query = text.trim()
  const canSearch = query.length >= MIN_QUERY_LENGTH

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!canSearch) return

    runningSearch.current?.abort()
    const controller = new AbortController()
    runningSearch.current = controller
    setSearch({ status: 'loading' })

    try {
      const meals = await searchMeals(query, controller.signal)
      if (!controller.signal.aborted) setSearch({ status: 'done', query, meals })
    } catch {
      if (!controller.signal.aborted) setSearch({ status: 'failed' })
    }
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
            onChange={(event) => setText(event.target.value)}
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
              <MealCard
                meal={meal}
                actions={
                  meal.isFavorite ? (
                    <button className={styles.savedButton} type="button" disabled>
                      Saved
                    </button>
                  ) : undefined
                }
              />
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
