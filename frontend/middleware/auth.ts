/**
 * Client-side guard for `/app/**` routes: verifies session via `GET /sessions/current`.
 *
 * **SSR:** `routeRules` in `nuxt.config.ts` sets `/app/**` to `{ ssr: false }`, so this middleware
 * runs in the browser after navigation without serving protected HTML from the server first.
 * That avoids a flash of authenticated markup before cookies are validated (API may be on
 * another origin during local dev).
 */
export default defineNuxtRouteMiddleware(async (to) => {
  if (!to.path.startsWith('/app')) return
  if (!import.meta.client) return

  const { request } = useApiClient()
  try {
    await request('/sessions/current', { method: 'GET' })
  } catch {
    return navigateTo('/login')
  }
})
