import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { MealCard, type MealCardMeal } from './MealCard.tsx'

const casserole: MealCardMeal = {
  name: 'Teriyaki Chicken Casserole',
  category: 'Chicken',
  area: 'Japanese',
  thumbnailUrl: 'https://www.themealdb.com/images/media/meals/wvpsxx1468256321.jpg',
}

describe('MealCard', () => {
  it('US01-1 shows the picture, name, category and area', () => {
    render(<MealCard meal={casserole} />)

    expect(screen.getByRole('img')).toHaveAttribute('src', casserole.thumbnailUrl)
    expect(
      screen.getByRole('heading', { name: 'Teriyaki Chicken Casserole' }),
    ).toBeInTheDocument()
    expect(screen.getByText('Category: Chicken')).toBeInTheDocument()
    expect(screen.getByText('Area: Japanese')).toBeInTheDocument()
  })

  it('NFR the picture has alt text equal to the meal name', () => {
    render(<MealCard meal={casserole} />)

    expect(screen.getByRole('img')).toHaveAttribute('alt', 'Teriyaki Chicken Casserole')
  })

  it('Plan a missing category, area or picture is left off the card', () => {
    render(
      <MealCard meal={{ name: 'Mystery Stew', category: null, area: null, thumbnailUrl: null }} />,
    )

    expect(screen.getByRole('heading', { name: 'Mystery Stew' })).toBeInTheDocument()
    expect(screen.queryByText(/Category:/)).not.toBeInTheDocument()
    expect(screen.queryByText(/Area:/)).not.toBeInTheDocument()
    expect(screen.queryByRole('img')).not.toBeInTheDocument()
  })

  it('US01-1 shows the actions and the error it is given', () => {
    render(
      <MealCard
        meal={casserole}
        actions={<button type="button">Do something</button>}
        error="Something went wrong."
      />,
    )

    expect(screen.getByRole('button', { name: 'Do something' })).toBeInTheDocument()
    expect(screen.getByText('Something went wrong.')).toBeInTheDocument()
  })
})
