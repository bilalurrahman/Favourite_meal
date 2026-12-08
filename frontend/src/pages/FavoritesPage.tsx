import { useEffect, useState } from 'react'
import { ApiError, getFavorites, removeFavorite } from '../api/api.ts'
import type { Favorite } from '../api/types.ts'
import { MealCard } from '../components/MealCard.tsx'
import styles from './FavoritesPage.module.css'

const REMOVE_FAILED = 'Could not remove this meal. Please try again.'

type LoadState =
  | { status: 'loading' }
  | { status: 'failed' }
  | { status: 'done'; favorites: Favorite[] }

/** A "Remove" click that is still running or has failed, kept per card. */
type RemoveState = 'pending' | 'failed'

export function FavoritesPage() {
  const [load, setLoad] = useState<LoadState>({ status: 'loading' })
  const [removals, setRemovals] = useState<Record<string, RemoveState>>({})

  // Load once when the page opens, and stop the request if the page goes away first.
  useEffect(() => {
    const controller = new AbortController()
    getFavorites(controller.signal).then(
      (favorites) => {
        if (!controller.signal.aborted) setLoad({ status: 'done', favorites })
      },
      () => {
        if (!controller.signal.aborted) setLoad({ status: 'failed' })
      },
    )
    return () => controller.abort()
  }, [])

  async function handleRemove(mealId: string) {
    setRemovals((current) => ({ ...current, [mealId]: 'pending' }))

    try {
      await removeFavorite(mealId)
      dropCard(mealId)
    } catch (error) {
      // Already gone, for example removed in another tab: the outcome is the same.
      if (error instanceof ApiError && error.code === 'FAVORITE_NOT_FOUND') {
        dropCard(mealId)
        return
      }
      setRemovals((current) => ({ ...current, [mealId]: 'failed' }))
    }
  }

  function dropCard(mealId: string) {
    setLoad((current) =>
      current.status === 'done'
        ? { ...current, favorites: current.favorites.filter((favorite) => favorite.mealId !== mealId) }
        : current,
    )
    setRemovals((current) => {
      const next = { ...current }
      delete next[mealId]
      return next
    })
  }

  return (
    <section aria-labelledby="favorites-heading">
      <h2 id="favorites-heading">My favorites</h2>

      {load.status === 'loading' && (
        <p className={styles.message} role="status">
          Loading your favorites…
        </p>
      )}

      {load.status === 'failed' && (
        <p className={styles.error} role="alert">
          Could not load your favorites. Please try again.
        </p>
      )}

      {load.status === 'done' && load.favorites.length === 0 && (
        <p className={styles.message}>No favorites yet. Search for a meal to add one.</p>
      )}

      {load.status === 'done' && load.favorites.length > 0 && (
        <ul className={styles.list}>
          {load.favorites.map((favorite) => (
            <li key={favorite.mealId}>
              <MealCard
                meal={favorite}
                actions={
                  <button
                    className={styles.removeButton}
                    type="button"
                    disabled={removals[favorite.mealId] === 'pending'}
                    onClick={() => void handleRemove(favorite.mealId)}
                  >
                    Remove
                  </button>
                }
                error={removals[favorite.mealId] === 'failed' ? REMOVE_FAILED : undefined}
              />
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
