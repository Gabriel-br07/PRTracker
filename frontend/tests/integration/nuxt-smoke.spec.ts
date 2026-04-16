import { mountSuspended } from '@nuxt/test-utils/runtime'
import { describe, expect, it } from 'vitest'

import SmokeMount from './SmokeMount.vue'

describe('nuxt integration', () => {
  it('should_mount_a_vue_component_under_nuxt_test_environment', async () => {
    const wrapper = await mountSuspended(SmokeMount)
    expect(wrapper.find('[data-testid="smoke"]').text()).toBe('smoke-ok')
  })
})
