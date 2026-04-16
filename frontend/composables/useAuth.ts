import { buildProviderLoginUrl } from './buildProviderLoginUrl'

export function useAuth() {
  const config = useRuntimeConfig()

  function loginWithGoogle(returnUrl: string = '/app') {
    window.location.href = buildProviderLoginUrl(config.public.apiBaseUrl, 'google', returnUrl)
  }

  function loginWithGitHub(returnUrl: string = '/app') {
    window.location.href = buildProviderLoginUrl(config.public.apiBaseUrl, 'github', returnUrl)
  }

  return { loginWithGoogle, loginWithGitHub }
}
