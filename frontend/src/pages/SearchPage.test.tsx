import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError, searchMeals } from '../api/api.ts'
import type { Meal } from '../api/types.ts'
import { SearchPage } from './SearchPage.tsx'

vi.mock('../api/api.ts', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../api/api.ts')>()
  return { ...actual, searchMeals: vi.fn() }
})

const searchMealsMock = vi.mocked(searchMeals)

afterEach(() => {
  searchMealsMock.mockReset()
})

const salmon: Meal = {
  mealId: '52773',
  name: 'Honey Teriyaki Salmon',
  category: 'Seafood',
  area: 'Japanese',
  thumbnailUrl: 'https://www.themealdb.com/images/media/meals/xxyupu1468262513.jpg',
  isFavorite: false,
}

const casserole: Meal = {
  mealId: '52772',
  name: 'Teriyaki Chicken Casserole',
  category: 'Chicken',
  area: 'Japanese',
  thumbnailUrl: 'https://www.themealdb.com/images/media/meals/wvpsxx1468256321.jpg',
  isFavorite: false,
}

function deferred<T>() {
  let resolve!: (value: T) => void
  const promise = new Promise<T>((r) => {
    resolve = r
  })
  return { promise, resolve }
}

function renderPage() {
  const user = userEvent.setup()
  render(<SearchPage />)
  return {
    user,
    input: screen.getByLabelText('Meal name'),
    button: screen.getByRole('button', { name: 'Search' }),
  }
}

describe('SearchPage', () => {
  it('US01-1 shows one card per result with picture, name, category and area', async () => {
    searchMealsMock.mockResolvedValue([salmon, casserole])
    const { user, input, button } = renderPage()

    await user.type(input, 'teriyaki')
    await user.click(button)

    const cards = await screen.findAllByRole('article')
    expect(cards).toHaveLength(2)
    const second = within(cards[1])
    expect(second.getByRole('img')).toHaveAttribute('alt', 'Teriyaki Chicken Casserole')
    expect(second.getByRole('heading', { name: 'Teriyaki Chicken Casserole' })).toBeInTheDocument()
    expect(second.getByText('Category: Chicken')).toBeInTheDocument()
    expect(second.getByText('Area: Japanese')).toBeInTheDocument()
  })

  it('US01-2 the Search button is disabled under 2 trimmed characters and enabled at 2', async () => {
    const { user, input, button } = renderPage()

    expect(button).toBeDisabled()
    await user.type(input, ' a ')
    expect(button).toBeDisabled()
    await user.clear(input)
    await user.type(input, 'ab')
    expect(button).toBeEnabled()
  })

  it('US01-2 pressing Enter under 2 trimmed characters does not search', async () => {
    const { user, input } = renderPage()

    await user.type(input, ' a {Enter}')

    expect(searchMealsMock).not.toHaveBeenCalled()
  })

  it('US01-2 submitting with Enter searches for the trimmed text', async () => {
    searchMealsMock.mockResolvedValue([])
    const { user, input } = renderPage()

    await user.type(input, '  teriyaki  {Enter}')

    expect(searchMealsMock).toHaveBeenCalledTimes(1)
    expect(searchMealsMock).toHaveBeenCalledWith('teriyaki', expect.any(AbortSignal))
  })

  it('US01-2 the input accepts at most 100 characters', async () => {
    const { user, input } = renderPage()

    await user.type(input, 'a'.repeat(101))

    expect(input).toHaveAttribute('maxLength', '100')
    expect(input).toHaveValue('a'.repeat(100))
  })

  it('US01-3 with no results shows the message with the trimmed query', async () => {
    searchMealsMock.mockResolvedValue([])
    const { user, input, button } = renderPage()

    await user.type(input, '  zzqqxx ')
    await user.click(button)

    expect(await screen.findByText("No meals found for 'zzqqxx'")).toBeInTheDocument()
    expect(screen.queryByRole('article')).not.toBeInTheDocument()
  })

  it('US01-4 when the search fails shows the unavailable message', async () => {
    searchMealsMock.mockRejectedValue(new ApiError(502, 'UPSTREAM_UNAVAILABLE', 'Try again.'))
    const { user, input, button } = renderPage()

    await user.type(input, 'teriyaki')
    await user.click(button)

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Meal search is unavailable right now. Please try again.',
    )
  })

  it('US01-4 a network failure also shows the unavailable message', async () => {
    searchMealsMock.mockRejectedValue(new ApiError(0, 'NETWORK_ERROR', 'Could not reach the server.'))
    const { user, input, button } = renderPage()

    await user.type(input, 'teriyaki')
    await user.click(button)

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Meal search is unavailable right now. Please try again.',
    )
  })

  it('US01-5 a result that is already a favorite shows a disabled "Saved"', async () => {
    searchMealsMock.mockResolvedValue([salmon, { ...casserole, isFavorite: true }])
    const { user, input, button } = renderPage()

    await user.type(input, 'teriyaki')
    await user.click(button)

    const [salmonCard, casseroleCard] = await screen.findAllByRole('article')
    expect(within(casseroleCard).getByRole('button', { name: 'Saved' })).toBeDisabled()
    expect(within(salmonCard).queryByRole('button', { name: 'Saved' })).not.toBeInTheDocument()
  })

  it('US01-6 shows a loading indicator while the search runs, and removes it after', async () => {
    const pending = deferred<Meal[]>()
    searchMealsMock.mockReturnValue(pending.promise)
    const { user, input, button } = renderPage()

    await user.type(input, 'teriyaki')
    await user.click(button)

    expect(screen.getByRole('status')).toHaveTextContent('Searching')
    pending.resolve([casserole])
    await waitFor(() => expect(screen.queryByRole('status')).not.toBeInTheDocument())
    expect(screen.getByRole('article')).toBeInTheDocument()
  })

  it('US01-6 a new search aborts the previous one, and only the newest result is shown', async () => {
    const first = deferred<Meal[]>()
    searchMealsMock.mockReturnValueOnce(first.promise).mockResolvedValueOnce([casserole])
    const { user, input, button } = renderPage()

    await user.type(input, 'salmon')
    await user.click(button)
    await user.clear(input)
    await user.type(input, 'casserole')
    await user.click(button)

    const firstSignal = searchMealsMock.mock.calls[0][1]
    expect(firstSignal?.aborted).toBe(true)
    await screen.findByRole('heading', { name: 'Teriyaki Chicken Casserole' })

    first.resolve([salmon])
    await Promise.resolve()
    expect(screen.queryByRole('heading', { name: 'Honey Teriyaki Salmon' })).not.toBeInTheDocument()
  })
})
