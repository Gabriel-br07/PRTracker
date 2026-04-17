/**
 * Matches backend `NormalizeFrontendReturnPath`: only same-origin relative paths.
 * Default when invalid: `/app`.
 */
export function normalizeFrontendReturnPath(raw: unknown, defaultPath = '/app'): string {
  if (raw === null || raw === undefined) return defaultPath
  const s = Array.isArray(raw) ? raw[0] : raw
  if (typeof s !== 'string') return defaultPath
  const returnUrl = s.trim()
  if (returnUrl.length === 0) return defaultPath
  if (returnUrl[0] !== '/' || returnUrl.startsWith('//') || returnUrl.includes('\\')) return defaultPath
  if (returnUrl.includes('\r') || returnUrl.includes('\n') || returnUrl.includes('\0')) return defaultPath
  if (returnUrl.length > 2048) return defaultPath
  return returnUrl
}
