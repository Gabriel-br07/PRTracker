<script setup lang="ts">
const props = defineProps<{
  error: {
    statusCode?: number
    statusMessage?: string
    message?: string
  }
}>()

const title = computed(() => {
  const c = props.error.statusCode
  if (c === 404) return 'Page not found'
  return 'Something went wrong'
})

const description = computed(
  () => props.error.statusMessage ?? props.error.message ?? 'Try again or go back home.'
)

function handleError() {
  clearError({ redirect: '/' })
}
</script>

<template>
  <UContainer class="flex min-h-[60vh] flex-col items-center justify-center py-16 text-center">
    <UIcon name="i-lucide-circle-alert" class="mb-4 size-12 text-warning" />
    <h1 class="text-2xl font-semibold text-highlighted">
      {{ title }}
    </h1>
    <p class="mt-2 max-w-md text-muted">
      {{ description }}
    </p>
    <div class="mt-8 flex flex-wrap justify-center gap-3">
      <UButton color="primary" @click="handleError"> Go home </UButton>
      <UButton color="neutral" variant="outline" @click="clearError({ redirect: '/login' })">
        Log in
      </UButton>
    </div>
  </UContainer>
</template>
