import type { ReactNode } from 'react'
import type { Meal } from '../api/types.ts'
import styles from './MealCard.module.css'

export type MealCardMeal = Pick<Meal, 'name' | 'category' | 'area' | 'thumbnailUrl'>

export interface MealCardProps {
  meal: MealCardMeal
  /** Buttons for this card, such as "Add to favorites" or "Saved". */
  actions?: ReactNode
  /** An error about this card only. */
  error?: ReactNode
}

export function MealCard({ meal, actions, error }: MealCardProps) {
  return (
    <article className={styles.card}>
      {meal.thumbnailUrl && (
        <img className={styles.image} src={meal.thumbnailUrl} alt={meal.name} loading="lazy" />
      )}
      <div className={styles.body}>
        <h3 className={styles.name}>{meal.name}</h3>
        {meal.category && <p className={styles.detail}>Category: {meal.category}</p>}
        {meal.area && <p className={styles.detail}>Area: {meal.area}</p>}
        {actions && <div className={styles.actions}>{actions}</div>}
        {error && (
          <p className={styles.error} role="alert">
            {error}
          </p>
        )}
      </div>
    </article>
  )
}
