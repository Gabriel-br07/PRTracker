<template>
  <div class="flex min-h-dvh flex-col bg-default text-default">
    <a
      href="#main-content"
      class="sr-only focus:not-sr-only focus:absolute focus:z-[100] focus:m-4 focus:rounded-md focus:bg-elevated focus:px-4 focus:py-3 focus:text-highlighted focus:shadow-lg focus:outline-none focus:ring-2 focus:ring-primary"
    >
      Skip to main content
    </a>

    <AppHeader />

    <UMain id="main-content" tabindex="-1" class="flex-1 outline-none">
      <slot />
    </UMain>
  </div>
</template>
