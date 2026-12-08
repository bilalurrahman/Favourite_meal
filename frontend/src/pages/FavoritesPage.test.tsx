import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError, getFavorites, removeFavorite } from '../api/api.ts'
import type { Favorite } from '../api/types.ts'
import { FavoritesPage } from './FavoritesPage.tsx'

vi.mock('../api/api.ts', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../api/api.ts')>()
  return { ...actual, getFavorites: vi.fn(), removeFavorite: vi.fn() }
})

const getFavoritesMock = vi.mocked(getFavorites)
const removeFavoriteMock = vi.mocked(removeFavorite)

afterEach(() => {
  getFavoritesMock.mockReset()
  removeFavoriteMock.mockReset()
})

const stew: Favorite = {
  mealId: '53000',
  name: 'Mystery Stew',
  category: 'Beef',
  area: null,
  thumbnailUrl: null,
  addedAtUtc: '2026-12-07T10:02:00.000Z',
}

const casserole: Favorite = {
  mealId: '52772',
  name: 'Teriyaki Chicken Casserole',
  category: 'Chicken',
  area: 'Japanese',
  thumbnailUrl: 'https://www.themealdb.com/images/media/meals/wvpsxx1468256321.jpg',
  addedAtUtc: '2026-12-07T10:01:00.000Z',
}

const salmon: Favorite = {
  mealId: '52773',
  name: 'Honey Teriyaki Salmon',
  category: 'Seafood',
  area: 'Japanese',
  thumbnailUrl: 'https://www.themealdb.com/images/media/meals/xxyupu1468262513.jpg',
  addedAtUtc: '2026-12-07T10:00:00.000Z',
}

const EMPTY = 'No favorites yet. Search for a meal to add one.'
const REMOVE_FAILED = 'Could not remove this meal. Please try again.'

function deferred<T>() {
  let resolve!: (value: T) => void
  const promise = new Promise<T>((res) => {
    resolve = res
  })
  return { promise, resolve }
}

/** Renders the page with these favorites loaded, and returns their cards. */
async function renderWithFavorites(favorites: Favorite[]) {
  getFavoritesMock.mockResolvedValue(favorites)
  const user = userEvent.setup()
  render(<FavoritesPage />)
  const cards = await screen.findAllByRole('article')
  return { user, cards }
}

function removeButtonOf(card: HTMLElement) {
  return within(card).getByRole('button', { name: 'Remove' })
}

function cardNames() {
  return screen.queryAllByRole('article').map((card) => within(card).getByRole('heading').textContent)
}

describe('FavoritesPage', () => {
  it('US03-1 shows a loading indicator, then a card per favorite in API order with picture, name, category and area', async () => {
    const pending = deferred<Favorite[]>()
    getFavoritesMock.mockReturnValue(pending.promise)
    render(<FavoritesPage />)

    expect(screen.getByRole('heading', { level: 2, name: 'My favorites' })).toBeInTheDocument()
    expect(screen.getByRole('status')).toHaveTextContent('Loading your favorites')
    pending.resolve([stew, casserole, salmon])

    const cards = await screen.findAllByRole('article')
    expect(screen.queryByRole('status')).not.toBeInTheDocument()
    expect(cardNames()).toEqual(['Mystery Stew', 'Teriyaki Chicken Casserole', 'Honey Teriyaki Salmon'])
    const second = within(cards[1])
    expect(second.getByRole('img')).toHaveAttribute('alt', 'Teriyaki Chicken Casserole')
    expect(second.getByRole('img')).toHaveAttribute('src', casserole.thumbnailUrl)
    expect(second.getByText('Category: Chicken')).toBeInTheDocument()
    expect(second.getByText('Area: Japanese')).toBeInTheDocument()
    expect(getFavoritesMock).toHaveBeenCalledTimes(1)
  })

  it('US03-2 with no favorites shows the empty message', async () => {
    getFavoritesMock.mockResolvedValue([])
    render(<FavoritesPage />)

    expect(await screen.findByText(EMPTY)).toBeInTheDocument()
    expect(screen.queryByRole('article')).not.toBeInTheDocument()
  })

  it('US03-3 clicking "Remove" removes the card without a reload', async () => {
    removeFavoriteMock.mockResolvedValue(undefined)
    const { user, cards } = await renderWithFavorites([stew, casserole, salmon])

    await user.click(removeButtonOf(cards[1]))

    await waitFor(() => expect(cardNames()).toEqual(['Mystery Stew', 'Honey Teriyaki Salmon']))
    expect(removeFavoriteMock).toHaveBeenCalledTimes(1)
    expect(removeFavoriteMock).toHaveBeenCalledWith('52772')
    expect(getFavoritesMock).toHaveBeenCalledTimes(1)
  })

  it('US03-3 the Remove button is disabled while the request is pending', async () => {
    const pending = deferred<void>()
    removeFavoriteMock.mockReturnValue(pending.promise)
    const { user, cards } = await renderWithFavorites([casserole, salmon])

    await user.click(removeButtonOf(cards[0]))

    expect(removeButtonOf(cards[0])).toBeDisabled()
    expect(removeButtonOf(cards[1])).toBeEnabled()
    pending.resolve()
    await waitFor(() => expect(cardNames()).toEqual(['Honey Teriyaki Salmon']))
  })

  it('US03-3 a 404 from the API also removes the card', async () => {
    removeFavoriteMock.mockRejectedValue(
      new ApiError(404, 'FAVORITE_NOT_FOUND', 'This meal is not in your favorites.'),
    )
    const { user, cards } = await renderWithFavorites([casserole, salmon])

    await user.click(removeButtonOf(cards[0]))

    await waitFor(() => expect(cardNames()).toEqual(['Honey Teriyaki Salmon']))
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('US03-2 removing the last favorite shows the empty message', async () => {
    removeFavoriteMock.mockResolvedValue(undefined)
    const { user, cards } = await renderWithFavorites([casserole])

    await user.click(removeButtonOf(cards[0]))

    expect(await screen.findByText(EMPTY)).toBeInTheDocument()
  })

  it.each([
    ['a network failure', new ApiError(0, 'NETWORK_ERROR', 'Could not reach the server.')],
    ['a 500', new ApiError(500, 'INTERNAL_ERROR', 'Something went wrong. Please try again.')],
    ['an unexpected response', new ApiError(502, 'UNEXPECTED_RESPONSE', 'Unexpected response.')],
  ])('Plan if removing fails with %s, only that card shows the error and stays', async (_label, error) => {
    removeFavoriteMock.mockRejectedValue(error)
    const { user, cards } = await renderWithFavorites([casserole, salmon])

    await user.click(removeButtonOf(cards[0]))

    expect(await within(cards[0]).findByRole('alert')).toHaveTextContent(REMOVE_FAILED)
    expect(screen.getAllByRole('alert')).toHaveLength(1)
    expect(cardNames()).toEqual(['Teriyaki Chicken Casserole', 'Honey Teriyaki Salmon'])
    expect(removeButtonOf(cards[0])).toBeEnabled()
  })

  it('Plan if the list fails to load, the page shows the error', async () => {
    getFavoritesMock.mockRejectedValue(new ApiError(0, 'NETWORK_ERROR', 'Could not reach the server.'))
    render(<FavoritesPage />)

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Could not load your favorites. Please try again.',
    )
    expect(screen.queryByRole('status')).not.toBeInTheDocument()
    expect(screen.queryByText(EMPTY)).not.toBeInTheDocument()
  })

  it('Plan leaving the page aborts the load', () => {
    getFavoritesMock.mockReturnValue(new Promise<Favorite[]>(() => {}))
    const { unmount } = render(<FavoritesPage />)

    const signal = getFavoritesMock.mock.calls[0][0]
    unmount()

    expect(signal?.aborted).toBe(true)
  })
})
