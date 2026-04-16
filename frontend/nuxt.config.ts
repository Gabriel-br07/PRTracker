export default defineNuxtConfig({
  devtools: { enabled: true },
  modules: ['@nuxt/eslint', '@nuxt/ui', '@pinia/nuxt', '@nuxt/test-utils/module'],
  ui: {
    theme: {
      colors: ['primary', 'secondary', 'success', 'info', 'warning', 'error', 'neutral']
    }
  },
  css: ['~/assets/css/main.css'],
  typescript: {
    strict: true
  },
  colorMode: {
    preference: 'system',
    fallback: 'light',
    storageKey: 'prtracker-color-mode',
    classSuffix: ''
  },
  routeRules: {
    '/app/**': { ssr: false }
  },
  runtimeConfig: {
    public: {
      apiBaseUrl: process.env.NUXT_PUBLIC_API_BASE_URL ?? 'http://localhost:5000'
    }
  }
})
