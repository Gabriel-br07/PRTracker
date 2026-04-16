<script setup lang="ts">
definePageMeta({ middleware: ['auth'] })

const workspaceStore = useWorkspaceStore()
const name = ref('')

const workspaceCount = computed(() => workspaceStore.workspaces?.length ?? 0)

onMounted(() => {
  workspaceStore.refresh()
})

async function createWorkspace() {
  const trimmed = name.value.trim()
  if (!trimmed) return
  const { request } = useApiClient()
  await request('/workspaces', {
    method: 'POST',
    body: { name: trimmed }
  })
  name.value = ''
  await workspaceStore.refresh()
}
</script>

<template>
  <div class="relative min-h-full">
    <AppMarketingBackdrop variant="subtle" muted />
    <UContainer class="relative z-10 py-6 sm:py-8">
      <UPageHeader
        title="Dashboard"
        description="Workspaces group repositories and permissions. Create one to start tracking GitHub activity."
        headline="Workspace hub"
        class="mb-8"
      />

      <div class="mb-10 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
      <UCard variant="subtle" class="ring ring-default">
        <div class="flex items-start gap-3">
          <div class="rounded-lg bg-primary/10 p-2 text-primary">
            <UIcon name="i-lucide-folder-git-2" class="size-5" />
          </div>
          <div>
            <p class="text-sm font-medium text-muted">Workspaces</p>
            <p class="text-2xl font-semibold text-highlighted">
              <template v-if="workspaceStore.loading">
                <USkeleton class="h-8 w-12" />
              </template>
              <template v-else>
                {{ workspaceCount }}
              </template>
            </p>
          </div>
        </div>
      </UCard>
      <UCard variant="subtle" class="ring ring-default">
        <div class="flex items-start gap-3">
          <div class="rounded-lg bg-primary/10 p-2 text-primary">
            <UIcon name="i-lucide-git-branch" class="size-5" />
          </div>
          <div>
            <p class="text-sm font-medium text-muted">Next step</p>
            <p class="text-sm text-highlighted">
              Open a workspace and connect repositories under GitHub.
            </p>
          </div>
        </div>
      </UCard>
      <UCard variant="subtle" class="ring ring-default sm:col-span-2 lg:col-span-1">
        <div class="flex items-start gap-3">
          <div class="rounded-lg bg-primary/10 p-2 text-primary">
            <UIcon name="i-lucide-sparkles" class="size-5" />
          </div>
          <div>
            <p class="text-sm font-medium text-muted">Demo</p>
            <NuxtLink
              to="/demo"
              class="text-sm font-medium text-primary underline-offset-4 hover:underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary rounded-sm"
            >
              Explore the demo dashboard
            </NuxtLink>
          </div>
        </div>
      </UCard>
      </div>

      <div class="grid gap-8 lg:grid-cols-2">
      <UCard>
        <template #header>
          <div class="flex items-center gap-2">
            <UIcon name="i-lucide-plus-circle" class="size-5 text-primary" />
            <h2 class="text-lg font-semibold text-highlighted">Create workspace</h2>
          </div>
        </template>
        <form
          class="flex flex-col gap-4 sm:flex-row sm:items-end"
          @submit.prevent="createWorkspace"
        >
          <UFormField label="Workspace name" name="name" class="min-w-0 flex-1">
            <UInput v-model="name" placeholder="e.g. Platform team" />
          </UFormField>
          <UButton type="submit" :disabled="!name.trim()"> Create </UButton>
        </form>
      </UCard>

      <UCard>
        <template #header>
          <div class="flex items-center gap-2">
            <UIcon name="i-lucide-list" class="size-5 text-primary" />
            <h2 class="text-lg font-semibold text-highlighted">Your workspaces</h2>
          </div>
        </template>

        <div v-if="workspaceStore.loading" class="space-y-3">
          <USkeleton v-for="i in 3" :key="i" class="h-12 w-full rounded-lg" />
        </div>

        <UAlert
          v-else-if="workspaceStore.error"
          color="error"
          variant="subtle"
          :title="workspaceStore.error"
          description="Try again in a moment or refresh the page."
          icon="i-lucide-circle-alert"
        />

        <div v-else-if="!workspaceStore.workspaces?.length" class="py-4 text-center">
          <UIcon name="i-lucide-inbox" class="mx-auto size-10 text-muted" />
          <p class="mt-3 text-muted">
            No workspaces yet. Create one to connect GitHub and track repositories.
          </p>
        </div>

        <ul v-else class="divide-y divide-default">
          <li
            v-for="w in workspaceStore.workspaces"
            :key="w.id"
            class="flex flex-wrap items-center justify-between gap-3 py-4 first:pt-0 last:pb-0"
          >
            <div>
              <p class="font-medium text-highlighted">{{ w.name }}</p>
              <p class="text-sm text-muted">Role: {{ w.role }}</p>
            </div>
            <UButton
              :to="`/app/workspaces/${w.id}/repos`"
              color="primary"
              variant="soft"
              trailing-icon="i-lucide-arrow-right"
            >
              Repositories
            </UButton>
          </li>
        </ul>
      </UCard>
      </div>
    </UContainer>
  </div>
</template>
