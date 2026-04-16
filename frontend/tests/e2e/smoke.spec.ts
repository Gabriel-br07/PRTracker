import { expect, test } from '@playwright/test'

test.describe('critical flows', () => {
  test('should_show_landing_hero_when_opening_home', async ({ page }) => {
    await page.goto('/')
    await expect(
      page.getByRole('heading', { name: /Clarity for every pull request/i })
    ).toBeVisible()
  })

  test('should_navigate_to_login_when_clicking_Log_in', async ({ page }) => {
    await page.goto('/')
    await page.getByRole('link', { name: /^Log in$/i }).click()
    await expect(page).toHaveURL(/\/login/)
    await expect(page.getByRole('heading', { name: /Sign in to PRTracker/i })).toBeVisible()
  })

  test('should_redirect_unauthenticated_app_routes_to_login', async ({ page }) => {
    await page.goto('/app')
    await expect(page).toHaveURL(/\/login/, { timeout: 15_000 })
  })
})
