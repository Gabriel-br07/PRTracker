import type { ApiErrorDto } from '~/types/api'

export function normalizeApiError(data: unknown): ApiErrorDto {
  if (data && typeof data === 'object') {
    const d = data as Partial<ApiErrorDto>
    if (typeof d.code === 'string' && typeof d.message === 'string') {
      return {
        code: d.code,
        message: d.message,
        details: d.details ?? null,
        correlationId: d.correlationId ?? null
      }
    }
  }
  return { code: 'unknown_error', message: 'Unexpected error.', details: null, correlationId: null }
}
