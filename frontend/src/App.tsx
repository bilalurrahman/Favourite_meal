import styles from './App.module.css'
import { useHashRoute } from './hooks/useHashRoute.ts'
import { FavoritesPage } from './pages/FavoritesPage.tsx'
import { SearchPage } from './pages/SearchPage.tsx'

function App() {
  const route = useHashRoute()

  return (
    <>
      <header className={styles.header}>
        <h1 className={styles.title}>Favorite Meals</h1>
        <nav className={styles.nav} aria-label="Main">
          <a
            className={styles.navLink}
            href="#/"
            aria-current={route === 'search' ? 'page' : undefined}
          >
            Search
          </a>
          <a
            className={styles.navLink}
            href="#/favorites"
            aria-current={route === 'favorites' ? 'page' : undefined}
          >
            My favorites
          </a>
        </nav>
      </header>
      <main>{route === 'favorites' ? <FavoritesPage /> : <SearchPage />}</main>
    </>
  )
}

export default App
