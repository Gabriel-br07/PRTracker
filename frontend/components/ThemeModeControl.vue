<template>
  <ClientOnly>
    <UColorModeSelect
      size="sm"
      color="neutral"
      variant="outline"
      class="min-w-36"
      aria-label="Theme: system, light, or dark"
    />
    <template #fallback>
      <div
        class="h-8 min-w-36 rounded-md border border-default bg-elevated animate-pulse"
        aria-hidden="true"
      />
    </template>
  </ClientOnly>
</template>
