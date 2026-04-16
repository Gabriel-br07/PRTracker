<script setup lang="ts">
import type { TableColumn } from '@nuxt/ui'
import { h, resolveComponent } from 'vue'

definePageMeta({ middleware: ['auth'] })

type Repo = {
  repositoryId: number
  fullName: string
  name: string
  ownerLogin: string
  isPrivate: boolean
  defaultBranch: string
  stars: number
}

const route = useRoute()
const workspaceId = computed(() => route.params.workspaceId as string)

const repos = ref<Repo[] | null>(null)
const loading = ref(false)
const error = ref<string | null>(null)

const selected = ref<Record<number, boolean>>({})

const UCheckbox = resolveComponent('UCheckbox')
const UBadge = resolveComponent('UBadge')

const columns = computed<TableColumn<Repo>[]>(() => [
  {
    id: 'track',
    header: 'Track',
    cell: ({ row }) =>
      h(UCheckbox, {
        modelValue: !!selected.value[row.original.repositoryId],
        'onUpdate:modelValue': (v: boolean | 'indeterminate') => {
          if (typeof v === 'boolean') {
            selected.value = {
              ...selected.value,
              [row.original.repositoryId]: v
            }
          }
        },
        'aria-label': `Track repository ${row.original.fullName}`
      }),
    enableSorting: false
  },
  {
    accessorKey: 'fullName',
    header: 'Repository',
    cell: ({ row }) => row.original.fullName
  },
  {
    accessorKey: 'isPrivate',
    header: 'Visibility',
    cell: ({ row }) =>
      h(
        UBadge,
        {
          variant: 'subtle',
          color: row.original.isPrivate ? 'warning' : 'success'
        },
        () => (row.original.isPrivate ? 'Private' : 'Public')
      )
  },
  {
    accessorKey: 'stars',
    header: 'Stars',
    meta: {
      class: {
        th: 'text-right',
        td: 'text-right tabular-nums'
      }
    }
  }
])

async function loadRepos() {
  loading.value = true
  error.value = null
  try {
    const { request } = useApiClient()
    repos.value = await request<Repo[]>(`/workspaces/${workspaceId.value}/github/repos`, {
      method: 'GET'
    })
  } catch (e: unknown) {
    error.value = (e as { message?: string }).message ?? 'Failed to load repositories.'
  } finally {
    loading.value = false
  }
}

async function connectGitHub() {
  const { request } = useApiClient()
  const res = await request<{ installUrl: string | null }>(
    `/workspaces/${workspaceId.value}/github/installation-intent`,
    { method: 'POST' }
  )
  if (res.installUrl) {
    window.location.href = res.installUrl
  } else {
    error.value = 'GitHub App is not configured yet.'
  }
}

async function saveSelection() {
  const ids = Object.entries(selected.value)
    .filter(([, v]) => v)
    .map(([k]) => Number(k))
    .filter((n) => Number.isFinite(n))

  const { request } = useApiClient()
  await request(`/workspaces/${workspaceId.value}/repos`, {
    method: 'PUT',
    body: { repositoryIds: ids }
  })
}

onMounted(() => {
  loadRepos()
})
</script>

<template>
  <div class="relative min-h-full">
    <AppMarketingBackdrop variant="subtle" muted />
    <UContainer class="relative z-10 py-6 sm:py-8">
      <UPageHeader
        headline="GitHub"
        title="Repositories"
        description="Connect the GitHub App for this workspace, then choose which repositories PRTracker should track."
        class="mb-8"
      />

      <UCard variant="subtle" class="mb-6 ring ring-default">
        <div class="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h2 class="text-base font-semibold text-highlighted">GitHub App</h2>
            <p class="mt-1 text-sm text-muted">
              Install or reconnect the app to list repositories your team can access.
            </p>
          </div>
          <UButton color="primary" icon="i-lucide-plug" @click="connectGitHub">
            Connect GitHub App
          </UButton>
        </div>
      </UCard>

      <UCard>
        <template #header>
          <div class="flex flex-wrap items-center justify-between gap-3">
            <h2 class="text-lg font-semibold text-highlighted">Accessible repositories</h2>
            <div class="flex flex-wrap gap-2">
              <UButton
                variant="outline"
                color="neutral"
                icon="i-lucide-refresh-ccw"
                :loading="loading"
                @click="loadRepos"
              >
                Refresh
              </UButton>
              <UButton color="primary" icon="i-lucide-save" @click="saveSelection">
                Save tracked repos
              </UButton>
            </div>
          </div>
        </template>

        <UAlert
          v-if="error"
          color="error"
          variant="subtle"
          class="mb-4"
          :title="error"
          icon="i-lucide-circle-alert"
        />

        <div v-if="loading" class="space-y-3 py-4">
          <USkeleton v-for="i in 5" :key="i" class="h-10 w-full rounded-md" />
        </div>

        <div v-else-if="!repos?.length" class="py-10 text-center">
          <UIcon name="i-lucide-folder-git-2" class="mx-auto size-10 text-muted" />
          <p class="mt-3 text-muted">
            No repositories found. Connect the GitHub App or refresh after installation completes.
          </p>
        </div>

        <UTable v-else :data="repos" :columns="columns" class="w-full" />
      </UCard>
    </UContainer>
  </div>
</template>
