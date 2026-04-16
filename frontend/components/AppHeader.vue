<script setup lang="ts">
import type { NavigationMenuItem } from '@nuxt/ui'

const route = useRoute()

const items = computed<NavigationMenuItem[]>(() => [
  {
    label: 'Home',
    to: '/',
    icon: 'i-lucide-home',
    active: route.path === '/'
  },
  {
    label: 'Demo',
    to: '/demo',
    icon: 'i-lucide-layout-dashboard',
    active: route.path.startsWith('/demo')
  },
  {
    label: 'Login',
    to: '/login',
    icon: 'i-lucide-log-in',
    active: route.path.startsWith('/login')
  },
  {
    label: 'Dashboard',
    to: '/app',
    icon: 'i-lucide-folder-git-2',
    active: route.path.startsWith('/app')
  }
])
</script>

<template>
  <UHeader title="PRTracker" to="/">
    <template #title>
      <span class="font-semibold tracking-tight text-highlighted">PRTracker</span>
    </template>

    <UNavigationMenu :items="items" />

    <template #right>
      <ThemeModeControl />
    </template>

    <template #body>
      <UNavigationMenu :items="items" orientation="vertical" class="-mx-2.5" />
    </template>
  </UHeader>
</template>
