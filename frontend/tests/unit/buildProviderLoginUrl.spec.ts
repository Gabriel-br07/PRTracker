import { describe, expect, it } from 'vitest'

import { buildProviderLoginUrl } from '../../composables/buildProviderLoginUrl'

describe('buildProviderLoginUrl', () => {
  it('should_build_google_login_url_with_returnUrl_when_api_base_has_no_trailing_slash', () => {
    const url = buildProviderLoginUrl('http://localhost:5000', 'google', '/app/dashboard')
    expect(url).toBe('http://localhost:5000/auth/login/google?returnUrl=%2Fapp%2Fdashboard')
  })

  it('should_build_github_login_url_when_provider_is_github', () => {
    const url = buildProviderLoginUrl('https://api.example', 'github', '/app')
    expect(url).toBe('https://api.example/auth/login/github?returnUrl=%2Fapp')
  })
})
