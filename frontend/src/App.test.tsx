import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import App from './App.tsx'

describe('App', () => {
  it('Setup: App renders', () => {
    render(<App />)

    expect(
      screen.getByRole('heading', { level: 1, name: 'Favorite Meals' }),
    ).toBeInTheDocument()
  })

  it('NFR App renders the search page', () => {
    render(<App />)

    expect(screen.getByRole('search')).toBeInTheDocument()
    expect(screen.getByLabelText('Meal name')).toBeInTheDocument()
  })
})
