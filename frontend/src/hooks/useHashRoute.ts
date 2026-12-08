import { useSyncExternalStore } from 'react'

export type Route = 'search' | 'favorites'

function subscribe(onChange: () => void) {
  window.addEventListener('hashchange', onChange)
  return () => window.removeEventListener('hashchange', onChange)
}

function readHash() {
  return window.location.hash
}

/** The page the URL hash asks for: `#/favorites` is the favorites page, anything else is search. */
export function useHashRoute(): Route {
  const hash = useSyncExternalStore(subscribe, readHash)
  return hash === '#/favorites' ? 'favorites' : 'search'
}
