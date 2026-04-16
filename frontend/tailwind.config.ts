import type { Config } from 'tailwindcss'

/**
 * PRTracker semantic design tokens (source of truth for custom utilities).
 * Prefer these names in business UI over raw palette classes (e.g. bg-blue-500).
 * Nuxt UI component colors are configured separately via `ui.theme` in nuxt.config.ts.
 */
const config = {
  theme: {
    extend: {
      colors: {
        surface: {
          DEFAULT: 'var(--color-surface)',
          elevated: 'var(--color-surface-elevated)'
        },
        'on-surface': {
          DEFAULT: 'var(--color-on-surface)'
        },
        muted: {
          DEFAULT: 'var(--color-muted)'
        },
        border: {
          DEFAULT: 'var(--color-border)'
        },
        danger: {
          DEFAULT: 'oklch(0.577 0.245 27.325)',
          foreground: 'oklch(0.985 0 0)'
        },
        success: {
          DEFAULT: 'oklch(0.627 0.194 149.214)',
          foreground: 'oklch(0.985 0 0)'
        },
        /** Hero/marketing blobs — reference CSS vars from main.css */
        'hero-blob': {
          a: 'var(--color-hero-blob-a)',
          b: 'var(--color-hero-blob-b)',
          c: 'var(--color-hero-blob-c)'
        },
        glow: {
          primary: 'var(--color-glow-primary)'
        },
        chrome: {
          preview: 'var(--color-preview-chrome)'
        }
      },
      borderRadius: {
        'surface-lg': '0.5rem',
        'surface-md': '0.375rem'
      },
      boxShadow: {
        surface: '0 1px 3px 0 rgb(0 0 0 / 0.08), 0 1px 2px -1px rgb(0 0 0 / 0.08)',
        'marketing-card':
          '0 0 0 1px color-mix(in oklch, var(--color-border) 80%, transparent), 0 24px 48px -12px color-mix(in oklch, var(--color-glow-primary) 25%, transparent), 0 12px 24px -8px rgb(0 0 0 / 0.12)'
      },
      keyframes: {
        appAtmosphereDriftA: {
          '0%, 100%': { transform: 'translate(0, 0) scale(1)' },
          '50%': { transform: 'translate(3%, -2%) scale(1.04)' }
        },
        appAtmosphereDriftB: {
          '0%, 100%': { transform: 'translate(0, 0) scale(1)' },
          '50%': { transform: 'translate(-2%, 3%) scale(1.03)' }
        },
        marketingEnter: {
          '0%': { opacity: '0', transform: 'translateY(12px)' },
          '100%': { opacity: '1', transform: 'translateY(0)' }
        }
      },
      animation: {
        'app-atmosphere-a': 'appAtmosphereDriftA 22s ease-in-out infinite',
        'app-atmosphere-b': 'appAtmosphereDriftB 28s ease-in-out infinite',
        'marketing-enter': 'marketingEnter 0.7s cubic-bezier(0.22, 1, 0.36, 1) forwards'
      }
    }
  }
} satisfies Config

export default config
