import { normalizeApiError } from '~/utils/normalizeApiError'

type ApiRequestInit = {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE'
  headers?: HeadersInit
  body?: Record<string, unknown> | null
  signal?: AbortSignal
}

export function useApiClient() {
  const config = useRuntimeConfig()

  async function request<T>(path: string, init: ApiRequestInit = {}): Promise<T> {
    try {
      return await $fetch<T>(path, {
        baseURL: config.public.apiBaseUrl,
        credentials: 'include',
        ...init,
        headers: {
          ...(init.headers ?? {}),
          ...useCsrfHeader()
        }
      })
    } catch (e: unknown) {
      const err = e as { data?: unknown; status?: number }
      throw normalizeApiError(err.data)
    }
  }

  return { request }
}

function useCsrfHeader(): Record<string, string> {
  if (!import.meta.client) return {}
  const csrf = useCookie('prtracker_csrf').value
  if (!csrf) return {}
  return { 'X-CSRF': csrf }
}
