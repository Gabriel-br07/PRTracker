<script setup lang="ts">
withDefaults(
  defineProps<{
    /** `hero`: full mesh + motion; `subtle`: login/demo/dashboard */
    variant?: 'hero' | 'subtle'
    /** Lower contrast for authenticated pages */
    muted?: boolean
  }>(),
  { variant: 'hero', muted: false }
)
</script>

<template>
  <div
    class="pointer-events-none absolute inset-0 overflow-hidden"
    :class="muted ? 'opacity-40' : ''"
    aria-hidden="true"
  >
    <div
      class="absolute inset-0"
      :class="variant === 'hero' ? 'bg-app-atmosphere-base' : 'bg-app-atmosphere-subtle'"
    />
    <template v-if="variant === 'hero'">
      <div
        class="absolute -left-[18%] -top-[28%] h-[min(92vw,32rem)] w-[min(92vw,32rem)] rounded-full bg-hero-blob-a/30 blur-3xl motion-safe:animate-app-atmosphere-a motion-reduce:animate-none"
      />
      <div
        class="absolute -right-[12%] top-[18%] h-[min(75vw,26rem)] w-[min(75vw,26rem)] rounded-full bg-hero-blob-c/25 blur-3xl motion-safe:animate-app-atmosphere-b motion-reduce:animate-none"
      />
      <div
        class="absolute bottom-[5%] left-[25%] h-48 w-[28rem] max-w-[90vw] rounded-full bg-glow-primary/20 blur-[88px] motion-safe:animate-pulse motion-reduce:animate-none"
      />
    </template>
  </div>
</template>
