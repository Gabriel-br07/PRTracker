<script setup lang="ts">
import { normalizeFrontendReturnPath } from '~/utils/normalizeFrontendReturnPath'

const route = useRoute()
const { loginWithGoogle, loginWithGitHub, signInWithPassword } = useAuth()

const oauthPending = ref<'google' | 'github' | null>(null)
const passwordPending = ref(false)
const email = ref('')
const password = ref('')
const formError = ref<string | null>(null)

const safeReturnPath = computed(() => normalizeFrontendReturnPath(route.query.returnUrl, '/app'))

function signInWithGoogle() {
  oauthPending.value = 'google'
  loginWithGoogle(safeReturnPath.value)
}

function signInWithGitHub() {
  oauthPending.value = 'github'
  loginWithGitHub(safeReturnPath.value)
}

async function onSubmitPassword() {
  formError.value = null
  const e = email.value.trim()
  const p = password.value
  if (!e || !p) {
    formError.value = 'Enter your email and password.'
    return
  }

  passwordPending.value = true
  try {
    await signInWithPassword(e, p)
    await navigateTo(safeReturnPath.value)
  } catch {
    formError.value = 'Sign-in failed. Check your email and password and try again.'
  } finally {
    passwordPending.value = false
  }
}
</script>

<template>
  <div class="relative min-h-full">
    <AppMarketingBackdrop variant="subtle" />
    <UContainer class="relative z-10 py-10 sm:py-14">
      <div class="mx-auto flex max-w-md flex-col items-stretch">
        <div class="mb-8 text-center">
          <p class="text-sm font-semibold uppercase tracking-wide text-primary">Account</p>
          <h1 class="mt-2 text-2xl font-semibold tracking-tight text-highlighted sm:text-3xl">
            Sign in to PRTracker
          </h1>
          <p class="mt-3 text-muted">
            Sign in with Google, GitHub, or your email and password.
          </p>
        </div>

        <UCard variant="subtle" class="shadow-surface ring ring-default">
          <div class="flex flex-col space-y-6 p-6 sm:p-8">
            <UAlert
              v-if="formError"
              color="error"
              variant="subtle"
              :title="formError"
              icon="i-lucide-circle-alert"
            />

            <div class="flex w-full flex-col gap-3">
              <UButton
                block
                size="lg"
                color="neutral"
                variant="outline"
                icon="i-simple-icons-google"
                :loading="oauthPending === 'google'"
                :disabled="oauthPending !== null || passwordPending"
                @click="signInWithGoogle"
              >
                Continue with Google
              </UButton>
              <UButton
                block
                size="lg"
                color="neutral"
                variant="outline"
                icon="i-simple-icons-github"
                :loading="oauthPending === 'github'"
                :disabled="oauthPending !== null || passwordPending"
                @click="signInWithGitHub"
              >
                Continue with GitHub
              </UButton>
            </div>

            <USeparator label="or email" />

            <form class="flex w-full flex-col gap-4" @submit.prevent="onSubmitPassword">
              <UFormField label="Email" name="email" class="w-full">
                <UInput
                  v-model="email"
                  class="w-full"
                  type="email"
                  size="lg"
                  placeholder="you@company.com"
                  autocomplete="username"
                  :disabled="passwordPending || oauthPending !== null"
                />
              </UFormField>

              <UFormField label="Password" name="password" class="w-full">
                <UInput
                  v-model="password"
                  class="w-full"
                  type="password"
                  size="lg"
                  placeholder="••••••••"
                  autocomplete="current-password"
                  :disabled="passwordPending || oauthPending !== null"
                />
              </UFormField>

              <UButton
                type="submit"
                block
                size="lg"
                :loading="passwordPending"
                :disabled="oauthPending !== null"
              >
                Sign in with email
              </UButton>
            </form>

            <p class="text-center text-sm text-muted">
              <NuxtLink
                to="/"
                class="font-medium text-primary underline-offset-4 hover:underline focus-visible:rounded-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary"
              >
                Back to home
              </NuxtLink>
            </p>
          </div>
        </UCard>
      </div>
    </UContainer>
  </div>
</template>
