import { buildProviderLoginUrl } from './buildProviderLoginUrl'

export function useAuth() {
  const config = useRuntimeConfig()

  function loginWithGoogle(returnUrl: string = '/app') {
    window.location.href = buildProviderLoginUrl(config.public.apiBaseUrl, 'google', returnUrl)
  }

  function loginWithGitHub(returnUrl: string = '/app') {
    window.location.href = buildProviderLoginUrl(config.public.apiBaseUrl, 'github', returnUrl)
  }

  async function signInWithPassword(email: string, password: string) {
    const { request } = useApiClient()
    return await request<{ status: string; userId: string }>('/sessions', {
      method: 'POST',
      body: { email, password }
    })
  }

  return { loginWithGoogle, loginWithGitHub, signInWithPassword }
}
