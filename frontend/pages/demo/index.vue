<template>
  <div class="relative min-h-full">
    <AppMarketingBackdrop variant="subtle" />
    <UContainer class="relative z-10 py-8 sm:py-10">
      <UPageHeader
        headline="Preview"
        title="Demo dashboard"
        description="Explore a guided experience with sample widgets. Full data wiring arrives in a later iteration."
        class="mb-8"
      />

      <UCard variant="subtle" class="shadow-surface ring ring-default">
        <div class="space-y-4 p-2">
          <UAlert
            color="info"
            variant="subtle"
            title="Coming soon"
            description="Demo charts and filters are not connected yet. This card shows the empty-state pattern used across the app."
            icon="i-lucide-construction"
          />
          <div class="grid gap-3 sm:grid-cols-3">
            <USkeleton class="h-24 rounded-lg" />
            <USkeleton class="h-24 rounded-lg" />
            <USkeleton class="h-24 rounded-lg" />
          </div>
          <p class="text-sm text-muted">
            When live, this area will summarize PR throughput and review health using your connected
            workspaces.
          </p>
        </div>
      </UCard>
    </UContainer>
  </div>
</template>
