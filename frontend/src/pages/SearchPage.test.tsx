import { act, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { addFavorite, ApiError, searchMeals } from '../api/api.ts'
import type { Favorite, Meal } from '../api/types.ts'
import { SearchPage } from './SearchPage.tsx'

vi.mock('../api/api.ts', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../api/api.ts')>()
  return { ...actual, searchMeals: vi.fn(), addFavorite: vi.fn() }
})

const searchMealsMock = vi.mocked(searchMeals)
const addFavoriteMock = vi.mocked(addFavorite)

afterEach(() => {
  searchMealsMock.mockReset()
  addFavoriteMock.mockReset()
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
  let reject!: (reason: unknown) => void
  const promise = new Promise<T>((res, rej) => {
    resolve = res
    reject = rej
  })
  return { promise, resolve, reject }
}

const casseroleFavorite: Favorite = {
  mealId: casserole.mealId,
  name: casserole.name,
  category: casserole.category,
  area: casserole.area,
  thumbnailUrl: casserole.thumbnailUrl,
  addedAtUtc: '2026-12-07T10:00:00.123Z',
}

const ADD_FAILED = 'Could not add this meal. Please try again.'

function renderPage() {
  const user = userEvent.setup()
  render(<SearchPage />)
  return {
    user,
    input: screen.getByLabelText('Meal name'),
    button: screen.getByRole('button', { name: 'Search' }),
  }
}

/** Renders the page and searches, so the cards for `meals` are on screen. */
async function renderWithResults(meals: Meal[]) {
  searchMealsMock.mockResolvedValue(meals)
  const page = renderPage()
  await page.user.type(page.input, 'teriyaki')
  await page.user.click(page.button)
  const cards = await screen.findAllByRole('article')
  return { ...page, cards }
}

function addButtonOf(card: HTMLElement) {
  return within(card).getByRole('button', { name: 'Add to favorites' })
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

  it('Plan the input accepts at most 100 characters', async () => {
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
    // Keep 2 or more characters: dropping below 2 would abort the search by itself (US04-5).
    await user.type(input, ' bowl')
    await user.click(button)

    const firstSignal = searchMealsMock.mock.calls[0][1]
    expect(firstSignal?.aborted).toBe(true)
    await screen.findByRole('heading', { name: 'Teriyaki Chicken Casserole' })

    await act(async () => first.resolve([salmon]))
    expect(screen.queryByRole('heading', { name: 'Honey Teriyaki Salmon' })).not.toBeInTheDocument()
  })

  it('US02-1 clicking "Add to favorites" saves the meal, and its card shows "Saved" without a reload', async () => {
    addFavoriteMock.mockResolvedValue(casseroleFavorite)
    const { user, cards } = await renderWithResults([salmon, casserole])
    const [salmonCard, casseroleCard] = cards

    await user.click(addButtonOf(casseroleCard))

    expect(await within(casseroleCard).findByRole('button', { name: 'Saved' })).toBeDisabled()
    expect(within(casseroleCard).queryByRole('button', { name: 'Add to favorites' })).not.toBeInTheDocument()
    expect(addButtonOf(salmonCard)).toBeEnabled()
    expect(addFavoriteMock).toHaveBeenCalledTimes(1)
    expect(addFavoriteMock).toHaveBeenCalledWith('52772')
    expect(searchMealsMock).toHaveBeenCalledTimes(1)
  })

  it('US02-1 the button is disabled while the request is pending', async () => {
    const pending = deferred<Favorite>()
    addFavoriteMock.mockReturnValue(pending.promise)
    const { user, cards } = await renderWithResults([casserole])
    const [casseroleCard] = cards

    await user.click(addButtonOf(casseroleCard))

    expect(addButtonOf(casseroleCard)).toBeDisabled()
    pending.resolve(casseroleFavorite)
    expect(await within(casseroleCard).findByRole('button', { name: 'Saved' })).toBeDisabled()
    expect(addFavoriteMock).toHaveBeenCalledTimes(1)
  })

  it('US02-2 when the API says the meal is already a favorite, the card shows "Saved"', async () => {
    addFavoriteMock.mockRejectedValue(
      new ApiError(409, 'ALREADY_FAVORITE', 'This meal is already in your favorites.'),
    )
    const { user, cards } = await renderWithResults([casserole])
    const [casseroleCard] = cards

    await user.click(addButtonOf(casseroleCard))

    expect(await within(casseroleCard).findByRole('button', { name: 'Saved' })).toBeDisabled()
    expect(within(casseroleCard).queryByRole('alert')).not.toBeInTheDocument()
  })

  it('US02-3 when the meal is no longer available, only that card says so', async () => {
    addFavoriteMock.mockRejectedValue(new ApiError(404, 'MEAL_NOT_FOUND', 'This meal could not be found.'))
    const { user, cards } = await renderWithResults([salmon, casserole])
    const [salmonCard, casseroleCard] = cards

    await user.click(addButtonOf(casseroleCard))

    expect(await within(casseroleCard).findByRole('alert')).toHaveTextContent(
      'This meal is no longer available.',
    )
    expect(within(salmonCard).queryByRole('alert')).not.toBeInTheDocument()
    expect(within(casseroleCard).queryByRole('button', { name: 'Saved' })).not.toBeInTheDocument()
  })

  it.each([
    ['a 502', new ApiError(502, 'UPSTREAM_UNAVAILABLE', 'The meal service is unavailable right now.')],
    ['a network failure', new ApiError(0, 'NETWORK_ERROR', 'Could not reach the server.')],
    ['an unexpected response', new ApiError(500, 'UNEXPECTED_RESPONSE', 'Unexpected response.')],
  ])('US02-4 when adding fails with %s, only that card shows the error', async (_label, error) => {
    addFavoriteMock.mockRejectedValue(error)
    const { user, cards } = await renderWithResults([salmon, casserole])
    const [salmonCard, casseroleCard] = cards

    await user.click(addButtonOf(casseroleCard))

    expect(await within(casseroleCard).findByRole('alert')).toHaveTextContent(ADD_FAILED)
    expect(screen.getAllByRole('alert')).toHaveLength(1)
    expect(within(salmonCard).queryByRole('alert')).not.toBeInTheDocument()
    expect(addButtonOf(casseroleCard)).toBeEnabled()
  })

  it('US02-4 trying again after a failure clears the error and saves the meal', async () => {
    addFavoriteMock
      .mockRejectedValueOnce(new ApiError(502, 'UPSTREAM_UNAVAILABLE', 'Try again.'))
      .mockResolvedValueOnce(casseroleFavorite)
    const { user, cards } = await renderWithResults([casserole])
    const [casseroleCard] = cards

    await user.click(addButtonOf(casseroleCard))
    await within(casseroleCard).findByRole('alert')
    await user.click(addButtonOf(casseroleCard))

    expect(await within(casseroleCard).findByRole('button', { name: 'Saved' })).toBeDisabled()
    expect(within(casseroleCard).queryByRole('alert')).not.toBeInTheDocument()
  })

  it('US02-4 a new search clears the errors shown on the previous cards', async () => {
    addFavoriteMock.mockRejectedValue(new ApiError(502, 'UPSTREAM_UNAVAILABLE', 'Try again.'))
    const { user, button, cards } = await renderWithResults([casserole])

    await user.click(addButtonOf(cards[0]))
    await within(cards[0]).findByRole('alert')
    await user.click(button)

    await waitFor(() => expect(searchMealsMock).toHaveBeenCalledTimes(2))
    const [casseroleCard] = await screen.findAllByRole('article')
    expect(within(casseroleCard).queryByRole('alert')).not.toBeInTheDocument()
    expect(addButtonOf(casseroleCard)).toBeEnabled()
  })

  it('US02-1 an add still running when a new search starts keeps its button disabled until it is saved', async () => {
    const pending = deferred<Favorite>()
    addFavoriteMock.mockReturnValue(pending.promise)
    const { user, button, cards } = await renderWithResults([casserole])

    await user.click(addButtonOf(cards[0]))
    await user.click(button)
    await waitFor(() => expect(searchMealsMock).toHaveBeenCalledTimes(2))
    const [casseroleCard] = await screen.findAllByRole('article')

    expect(addButtonOf(casseroleCard)).toBeDisabled()
    pending.resolve(casseroleFavorite)
    expect(await within(casseroleCard).findByRole('button', { name: 'Saved' })).toBeDisabled()
    expect(addFavoriteMock).toHaveBeenCalledTimes(1)
  })

  it('US02-1 an add that ends while a new search is loading still shows its card as saved', async () => {
    const pendingAdd = deferred<Favorite>()
    addFavoriteMock.mockReturnValue(pendingAdd.promise)
    const { user, button, cards } = await renderWithResults([casserole])

    await user.click(addButtonOf(cards[0]))
    const secondSearch = deferred<Meal[]>()
    searchMealsMock.mockReturnValueOnce(secondSearch.promise)
    await user.click(button)
    expect(screen.getByRole('status')).toHaveTextContent('Searching')

    await act(async () => pendingAdd.resolve(casseroleFavorite))
    // The backend read the favorites before the add was stored, so this result is out of date.
    await act(async () => secondSearch.resolve([casserole]))

    const [casseroleCard] = await screen.findAllByRole('article')
    expect(within(casseroleCard).getByRole('button', { name: 'Saved' })).toBeDisabled()
    expect(addFavoriteMock).toHaveBeenCalledTimes(1)
  })

  it('US02-4 an add that fails after a new search started shows its error once, and the button works again', async () => {
    const pending = deferred<Favorite>()
    addFavoriteMock.mockReturnValue(pending.promise)
    const { user, button, cards } = await renderWithResults([casserole])

    await user.click(addButtonOf(cards[0]))
    await user.click(button)
    await waitFor(() => expect(searchMealsMock).toHaveBeenCalledTimes(2))
    const [casseroleCard] = await screen.findAllByRole('article')

    expect(addButtonOf(casseroleCard)).toBeDisabled()
    pending.reject(new ApiError(502, 'UPSTREAM_UNAVAILABLE', 'Try again.'))
    expect(await within(casseroleCard).findByRole('alert')).toHaveTextContent(ADD_FAILED)
    expect(addButtonOf(casseroleCard)).toBeEnabled()
    expect(addFavoriteMock).toHaveBeenCalledTimes(1)
  })
})

// US04 tests run on fake timers, so no test waits in real time. They check the page with
// getBy/queryBy after act, so only pause() moves the clock. findBy and waitFor would move it
// too while they poll, and could fire the 400 ms timer behind the test's back.
describe('SearchPage search as you type', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    // Testing Library ends every user-event call by waiting on a setTimeout(0). It moves the
    // fake clock past that wait only when it finds Jest, so give it the one call it makes.
    vi.stubGlobal('jest', {
      advanceTimersByTime: (ms: number) => {
        vi.advanceTimersByTime(ms)
      },
    })
  })

  afterEach(() => {
    vi.unstubAllGlobals()
    vi.useRealTimers()
  })

  function renderTypingPage() {
    const user = userEvent.setup({
      advanceTimers: (ms) => {
        vi.advanceTimersByTime(ms)
      },
    })
    const { unmount } = render(<SearchPage />)
    return {
      user,
      unmount,
      input: screen.getByLabelText('Meal name'),
      button: screen.getByRole('button', { name: 'Search' }),
    }
  }

  /** Lets `ms` pass on the fake clock, and lets React finish what the timers started. */
  async function pause(ms = 400) {
    await act(() => vi.advanceTimersByTimeAsync(ms))
  }

  it('US04-1 after a 400 ms pause the search runs without the button', async () => {
    const pending = deferred<Meal[]>()
    searchMealsMock.mockReturnValue(pending.promise)
    const { user, input } = renderTypingPage()

    await user.type(input, '  teriyaki ')
    await pause(399)
    expect(searchMealsMock).not.toHaveBeenCalled()

    await pause(1)
    expect(searchMealsMock).toHaveBeenCalledTimes(1)
    expect(searchMealsMock).toHaveBeenCalledWith('teriyaki', expect.any(AbortSignal))
    expect(screen.getByRole('status')).toHaveTextContent('Searching')

    await act(async () => pending.resolve([salmon, { ...casserole, isFavorite: true }]))
    expect(screen.queryByRole('status')).not.toBeInTheDocument()
    const [salmonCard, casseroleCard] = screen.getAllByRole('article')
    expect(addButtonOf(salmonCard)).toBeEnabled()
    expect(within(casseroleCard).getByRole('button', { name: 'Saved' })).toBeDisabled()
  })

  it.each([
    {
      name: 'no-results',
      result: () => Promise.resolve([]),
      message: "No meals found for 'zzqqxx'",
    },
    {
      name: 'unavailable',
      result: () => Promise.reject(new ApiError(502, 'UPSTREAM_UNAVAILABLE', 'Try again.')),
      message: 'Meal search is unavailable right now. Please try again.',
    },
  ])('US04-1 a search run by a pause shows the $name message', async ({ result, message }) => {
    searchMealsMock.mockImplementation(result)
    const { user, input } = renderTypingPage()

    await user.type(input, 'zzqqxx')
    await pause()

    expect(screen.getByText(message)).toBeInTheDocument()
  })

  it('US04-1 exactly 2 trimmed characters are enough for a pause to search', async () => {
    searchMealsMock.mockResolvedValue([])
    const { user, input } = renderTypingPage()

    await user.type(input, ' ab ')
    await pause()

    expect(searchMealsMock).toHaveBeenCalledTimes(1)
    expect(searchMealsMock).toHaveBeenCalledWith('ab', expect.any(AbortSignal))
  })

  it('US04-2 typing keeps postponing the search, and each pause sends one request', async () => {
    searchMealsMock.mockResolvedValue([])
    const { user, input } = renderTypingPage()

    await user.type(input, 'ter')
    await pause(300)
    await user.type(input, 'iya')
    await pause(300)
    await user.type(input, 'ki')
    await pause(399)
    expect(searchMealsMock).not.toHaveBeenCalled()

    await pause(1)
    expect(searchMealsMock).toHaveBeenCalledTimes(1)
    expect(searchMealsMock).toHaveBeenLastCalledWith('teriyaki', expect.any(AbortSignal))

    await pause(2000)
    expect(searchMealsMock).toHaveBeenCalledTimes(1)

    await user.type(input, ' bowl')
    await pause()
    expect(searchMealsMock).toHaveBeenCalledTimes(2)
    expect(searchMealsMock).toHaveBeenLastCalledWith('teriyaki bowl', expect.any(AbortSignal))
  })

  it('US04-2 a trailing space does not restart the timer or send another request', async () => {
    searchMealsMock.mockResolvedValue([])
    const { user, input } = renderTypingPage()

    await user.type(input, 'teriyaki')
    await pause(300)
    await user.type(input, '   ')
    await pause(100)
    expect(searchMealsMock).toHaveBeenCalledTimes(1)
    expect(searchMealsMock).toHaveBeenLastCalledWith('teriyaki', expect.any(AbortSignal))

    await pause(1000)
    expect(searchMealsMock).toHaveBeenCalledTimes(1)
  })

  it('US04-2 a pause on the same text as the last search sends it again', async () => {
    searchMealsMock.mockResolvedValue([])
    const { user, input } = renderTypingPage()

    await user.type(input, 'teriyaki')
    await pause()
    await user.type(input, 'x{Backspace}')
    await pause()

    expect(input).toHaveValue('teriyaki')
    expect(searchMealsMock).toHaveBeenCalledTimes(2)
    expect(searchMealsMock).toHaveBeenLastCalledWith('teriyaki', expect.any(AbortSignal))
  })

  it.each(['Enter', 'the Search button'])(
    'US04-4 %s searches at once and cancels the pending timer',
    async (how) => {
      searchMealsMock.mockResolvedValue([])
      const { user, input, button } = renderTypingPage()

      await user.type(input, 'teriyaki')
      if (how === 'Enter') await user.keyboard('{Enter}')
      else await user.click(button)

      expect(searchMealsMock).toHaveBeenCalledTimes(1)
      expect(searchMealsMock).toHaveBeenCalledWith('teriyaki', expect.any(AbortSignal))

      await pause(1000)
      expect(searchMealsMock).toHaveBeenCalledTimes(1)
    },
  )

  it.each(['before', 'after'])(
    'US04-3 an older response that arrives %s the newer one is never shown',
    async (order) => {
      const older = deferred<Meal[]>()
      const newer = deferred<Meal[]>()
      searchMealsMock.mockReturnValueOnce(older.promise).mockReturnValueOnce(newer.promise)
      const { user, input } = renderTypingPage()

      await user.type(input, 'salmon')
      await pause()
      await user.type(input, ' bowl')
      await pause()

      expect(searchMealsMock).toHaveBeenCalledTimes(2)
      expect(searchMealsMock.mock.calls[0][1]?.aborted).toBe(true)

      if (order === 'before') {
        await act(async () => older.resolve([salmon]))
        expect(screen.getByRole('status')).toHaveTextContent('Searching')
        expect(screen.queryByRole('article')).not.toBeInTheDocument()
        await act(async () => newer.resolve([casserole]))
      } else {
        await act(async () => newer.resolve([casserole]))
        await act(async () => older.resolve([salmon]))
      }

      expect(screen.getByRole('heading', { name: 'Teriyaki Chicken Casserole' })).toBeInTheDocument()
      expect(screen.queryByRole('heading', { name: 'Honey Teriyaki Salmon' })).not.toBeInTheDocument()
    },
  )

  it('US04-5 a pause with fewer than 2 trimmed characters sends no request', async () => {
    const { user, input } = renderTypingPage()

    await user.type(input, ' a ')
    await pause(1000)

    expect(searchMealsMock).not.toHaveBeenCalled()
  })

  it('US04-5 dropping below 2 characters cancels the pending timer', async () => {
    const { user, input } = renderTypingPage()

    await user.type(input, 'teriyaki')
    await pause(300)
    await user.clear(input)
    await user.type(input, 'a')
    await pause(1000)

    expect(searchMealsMock).not.toHaveBeenCalled()
  })

  it.each([
    {
      what: 'results',
      result: () => Promise.resolve([casserole]),
      shown: () => screen.getByRole('article'),
    },
    {
      what: 'no-results message',
      result: () => Promise.resolve([]),
      shown: () => screen.getByText("No meals found for 'teriyaki'"),
    },
    {
      what: 'unavailable message',
      result: () => Promise.reject(new ApiError(502, 'UPSTREAM_UNAVAILABLE', 'Try again.')),
      shown: () => screen.getByRole('alert'),
    },
  ])('US04-5 dropping below 2 characters clears the $what', async ({ result, shown }) => {
    searchMealsMock.mockImplementation(result)
    const { user, input } = renderTypingPage()

    await user.type(input, 'teriyaki')
    await pause()
    expect(shown()).toBeInTheDocument()

    await user.type(input, '{Backspace>7/}')
    await pause(1000)

    expect(input).toHaveValue('t')
    expect(screen.queryByRole('article')).not.toBeInTheDocument()
    expect(screen.queryByText(/No meals found/)).not.toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    expect(screen.queryByRole('status')).not.toBeInTheDocument()
    expect(searchMealsMock).toHaveBeenCalledTimes(1)
  })

  it('US04-5 dropping below 2 characters aborts a running search, and its response is never shown', async () => {
    const pending = deferred<Meal[]>()
    searchMealsMock.mockReturnValue(pending.promise)
    const { user, input } = renderTypingPage()

    await user.type(input, 'teriyaki')
    await pause()
    expect(screen.getByRole('status')).toHaveTextContent('Searching')

    await user.clear(input)
    expect(searchMealsMock.mock.calls[0][1]?.aborted).toBe(true)
    expect(screen.queryByRole('status')).not.toBeInTheDocument()

    await act(async () => pending.resolve([casserole]))
    expect(screen.queryByRole('article')).not.toBeInTheDocument()
  })

  it('US04-5 an add still running when the text drops below 2 stays pending', async () => {
    const pendingAdd = deferred<Favorite>()
    addFavoriteMock.mockReturnValue(pendingAdd.promise)
    searchMealsMock.mockResolvedValue([casserole])
    const { user, input } = renderTypingPage()

    await user.type(input, 'teriyaki')
    await pause()
    await user.click(addButtonOf(screen.getByRole('article')))
    await user.clear(input)
    expect(screen.queryByRole('article')).not.toBeInTheDocument()

    await user.type(input, 'teriyaki')
    await pause()
    expect(addButtonOf(screen.getByRole('article'))).toBeDisabled()

    await act(async () => pendingAdd.resolve(casseroleFavorite))
    expect(screen.getByRole('button', { name: 'Saved' })).toBeDisabled()
    expect(addFavoriteMock).toHaveBeenCalledTimes(1)
  })

  it('Plan a timer still waiting when the page closes never runs the search', async () => {
    const { user, input, unmount } = renderTypingPage()

    await user.type(input, 'teriyaki')
    unmount()
    await pause(1000)

    expect(searchMealsMock).not.toHaveBeenCalled()
  })
})
