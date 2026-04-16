<script setup lang="ts">
/**
 * Hero product surface: illustrative dashboard frame (metrics are placeholders until GitHub is linked).
 */
</script>

<template>
  <div
    class="group relative rounded-surface-lg shadow-marketing-card ring ring-default transition duration-300 motion-safe:transition-transform motion-safe:group-hover:-translate-y-1 motion-reduce:transform-none"
  >
    <div
      class="flex items-center gap-2 rounded-t-surface-lg border-b border-default bg-chrome-preview px-3 py-2.5 sm:px-4"
    >
      <span class="size-2.5 rounded-full bg-danger/90" />
      <span class="size-2.5 rounded-full bg-warning/90" />
      <span class="size-2.5 rounded-full bg-success/90" />
      <span class="ml-2 flex-1 truncate rounded-md bg-elevated px-2 py-1 text-center text-xs text-muted">
        app.prtracker.io / workspace / pull-requests
      </span>
    </div>

    <div class="bg-linear-to-b from-elevated to-surface p-5 sm:p-7">
      <div class="flex flex-wrap items-start justify-between gap-4">
        <div>
          <p class="text-xs font-semibold uppercase tracking-wide text-muted">Snapshot</p>
          <p class="mt-1 text-lg font-semibold text-highlighted sm:text-xl">
            Open PRs · review health · risk
          </p>
        </div>
        <UBadge color="primary" variant="subtle" class="shrink-0"> Live </UBadge>
      </div>

      <div class="mt-6 grid gap-3 sm:grid-cols-3">
        <div
          class="rounded-surface-md bg-elevated p-3 ring ring-default transition duration-200 motion-safe:group-hover:shadow-surface"
        >
          <p class="text-xs text-muted">Merge rate</p>
          <p class="mt-1 text-xl font-semibold tabular-nums text-highlighted">—</p>
          <p class="mt-2 h-1 overflow-hidden rounded-full bg-border">
            <span
              class="block h-full w-2/3 rounded-full bg-primary/70 motion-safe:transition-all motion-safe:group-hover:w-4/5"
            />
          </p>
        </div>
        <div
          class="rounded-surface-md bg-elevated p-3 ring ring-default transition duration-200 motion-safe:group-hover:shadow-surface"
        >
          <p class="text-xs text-muted">Cycle time</p>
          <p class="mt-1 text-xl font-semibold tabular-nums text-highlighted">—</p>
          <p class="mt-2 h-1 overflow-hidden rounded-full bg-border">
            <span
              class="block h-full w-1/2 rounded-full bg-primary/50 motion-safe:transition-all motion-safe:group-hover:w-3/5"
            />
          </p>
        </div>
        <div
          class="rounded-surface-md bg-elevated p-3 ring ring-default transition duration-200 motion-safe:group-hover:shadow-surface sm:col-span-1"
        >
          <p class="text-xs text-muted">Alerts</p>
          <p class="mt-1 text-xl font-semibold tabular-nums text-highlighted">—</p>
          <p class="mt-2 flex gap-1">
            <span class="h-1.5 flex-1 rounded-full bg-border" />
            <span class="h-1.5 flex-1 rounded-full bg-primary/40" />
            <span class="h-1.5 flex-1 rounded-full bg-border" />
          </p>
        </div>
      </div>

      <div
        class="mt-6 rounded-surface-md border border-dashed border-default bg-surface/80 px-3 py-2.5 text-xs text-muted"
      >
        <span class="font-medium text-highlighted">Activity</span>
        — Connect GitHub to stream real PR and review events into this workspace view.
      </div>

      <p class="mt-4 text-sm text-muted">
        Illustrative metrics until your installation is linked; numbers update from live GitHub data.
      </p>
    </div>
  </div>
</template>
