import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { getFavorites } from './api/api.ts'
import App from './App.tsx'

vi.mock('./api/api.ts', async (importOriginal) => {
  const actual = await importOriginal<typeof import('./api/api.ts')>()
  return { ...actual, getFavorites: vi.fn() }
})

const getFavoritesMock = vi.mocked(getFavorites)

afterEach(() => {
  window.location.hash = ''
  getFavoritesMock.mockReset()
})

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

  it('US03-1 the nav switches between "Search" and "My favorites"', async () => {
    getFavoritesMock.mockResolvedValue([])
    const user = userEvent.setup()
    render(<App />)
    const nav = screen.getByRole('navigation', { name: 'Main' })
    const searchLink = within(nav).getByRole('link', { name: 'Search' })
    const favoritesLink = within(nav).getByRole('link', { name: 'My favorites' })

    expect(searchLink).toHaveAttribute('href', '#/')
    expect(favoritesLink).toHaveAttribute('href', '#/favorites')
    expect(searchLink).toHaveAttribute('aria-current', 'page')
    expect(favoritesLink).not.toHaveAttribute('aria-current')

    await user.click(favoritesLink)

    expect(await screen.findByRole('heading', { level: 2, name: 'My favorites' })).toBeInTheDocument()
    expect(screen.queryByRole('search')).not.toBeInTheDocument()
    expect(favoritesLink).toHaveAttribute('aria-current', 'page')
    expect(searchLink).not.toHaveAttribute('aria-current')
    expect(getFavoritesMock).toHaveBeenCalledTimes(1)

    await user.click(searchLink)

    expect(await screen.findByRole('search')).toBeInTheDocument()
    expect(screen.queryByRole('heading', { level: 2, name: 'My favorites' })).not.toBeInTheDocument()
  })

  it('US03-1 opening the app at #/favorites shows "My favorites"', async () => {
    window.location.hash = '#/favorites'
    getFavoritesMock.mockResolvedValue([])

    render(<App />)

    expect(await screen.findByRole('heading', { level: 2, name: 'My favorites' })).toBeInTheDocument()
    expect(screen.queryByRole('search')).not.toBeInTheDocument()
  })
})
