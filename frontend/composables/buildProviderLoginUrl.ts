/**
 * Pure helper for OAuth redirect URLs (unit-testable without Nuxt or window).
 */
export function buildProviderLoginUrl(
  apiBaseUrl: string,
  provider: 'google' | 'github',
  returnUrl: string
): string {
  const path = provider === 'google' ? '/auth/login/google' : '/auth/login/github'
  const url = new URL(path, apiBaseUrl)
  url.searchParams.set('returnUrl', returnUrl)
  return url.toString()
}
