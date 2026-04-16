<script setup lang="ts">
import type { ButtonProps } from '@nuxt/ui'

defineProps<{
  title: string
  description: string
  links: ButtonProps[]
}>()
</script>

<template>
  <section
    class="relative overflow-hidden rounded-surface-lg border border-default bg-linear-to-br from-surface via-elevated to-surface px-6 py-12 sm:px-10 sm:py-14"
    aria-labelledby="marketing-final-cta-title"
  >
    <div
      class="pointer-events-none absolute -right-20 -top-20 size-64 rounded-full bg-glow-primary/15 blur-3xl"
      aria-hidden="true"
    />
    <div class="relative mx-auto max-w-2xl text-center">
      <h2
        id="marketing-final-cta-title"
        class="text-balance text-2xl font-semibold tracking-tight text-highlighted sm:text-3xl"
      >
        {{ title }}
      </h2>
      <p class="mt-3 text-pretty text-muted sm:text-lg">
        {{ description }}
      </p>
      <div class="mt-8 flex flex-col items-stretch justify-center gap-3 sm:flex-row sm:flex-wrap sm:items-center">
        <UButton
          v-for="(link, i) in links"
          :key="i"
          v-bind="link"
          class="justify-center sm:min-w-40"
        />
      </div>
    </div>
  </section>
</template>
