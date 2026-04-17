import { describe, expect, it } from 'vitest'

import { normalizeFrontendReturnPath } from '../../utils/normalizeFrontendReturnPath'

describe('normalizeFrontendReturnPath', () => {
  it('returns_safe_relative_path', () => {
    expect(normalizeFrontendReturnPath('/app/repos', '/app')).toBe('/app/repos')
  })

  it('rejects_protocol_relative_and_non_relative', () => {
    expect(normalizeFrontendReturnPath('//evil.com', '/app')).toBe('/app')
    expect(normalizeFrontendReturnPath('https://evil.com', '/app')).toBe('/app')
  })
})
