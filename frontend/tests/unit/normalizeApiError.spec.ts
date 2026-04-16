import { describe, expect, it } from 'vitest'

import { normalizeApiError } from '../../utils/normalizeApiError'

describe('normalizeApiError', () => {
  it('should_map_known_api_error_shape_when_body_is_valid', () => {
    const err = normalizeApiError({
      code: 'validation_failed',
      message: 'Invalid input.',
      details: { field: 'email' },
      correlationId: 'abc-123'
    })
    expect(err).toEqual({
      code: 'validation_failed',
      message: 'Invalid input.',
      details: { field: 'email' },
      correlationId: 'abc-123'
    })
  })

  it('should_return_unknown_error_when_payload_is_not_recognized', () => {
    const err = normalizeApiError({ foo: 'bar' })
    expect(err.code).toBe('unknown_error')
    expect(err.message).toBe('Unexpected error.')
    expect(err.details).toBeNull()
    expect(err.correlationId).toBeNull()
  })
})
