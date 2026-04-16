<script setup lang="ts">
const { loginWithGoogle, loginWithGitHub } = useAuth()

const oauthPending = ref<'google' | 'github' | null>(null)

function signInWithGoogle() {
  oauthPending.value = 'google'
  loginWithGoogle('/app')
}

function signInWithGitHub() {
  oauthPending.value = 'github'
  loginWithGitHub('/app')
}
</script>

<template>
  <div class="relative min-h-full">
    <AppMarketingBackdrop variant="subtle" />
    <UContainer class="relative z-10 py-10 sm:py-14">
      <div class="mx-auto max-w-md">
        <div class="mb-8 text-center">
          <p class="text-sm font-semibold uppercase tracking-wide text-primary">Account</p>
          <h1 class="mt-2 text-2xl font-semibold tracking-tight text-highlighted sm:text-3xl">
            Sign in to PRTracker
          </h1>
          <p class="mt-3 text-muted">
            Use your Google or GitHub account. Email and password sign-in is not available in this
            MVP.
          </p>
        </div>

        <UCard variant="subtle" class="shadow-surface ring ring-default">
          <div class="space-y-6 p-6 sm:p-8">
          <UAlert
            color="info"
            variant="subtle"
            title="OAuth only for now"
            description="Your organization uses secure OAuth with the API. Password-based login is not wired to the backend yet."
            icon="i-lucide-info"
          />

          <div class="flex flex-col gap-3">
            <UButton
              block
              size="lg"
              color="neutral"
              variant="outline"
              icon="i-simple-icons-google"
              :loading="oauthPending === 'google'"
              :disabled="oauthPending !== null"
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
              :disabled="oauthPending !== null"
              @click="signInWithGitHub"
            >
              Continue with GitHub
            </UButton>
          </div>

          <USeparator label="Email" />

          <UFormField
            label="Email"
            name="email"
            hint="Not used for authentication until email login ships."
          >
            <UInput type="email" placeholder="you@company.com" disabled autocomplete="username" />
          </UFormField>

          <UFormField label="Password" name="password">
            <UInput
              type="password"
              placeholder="••••••••"
              disabled
              autocomplete="current-password"
            />
          </UFormField>

          <UButton block disabled size="lg"> Sign in with email </UButton>

          <p class="text-center text-sm text-muted">
            <NuxtLink
              to="/"
              class="font-medium text-primary underline-offset-4 hover:underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary rounded-sm"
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
