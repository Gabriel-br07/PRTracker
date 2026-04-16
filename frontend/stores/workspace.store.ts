import type { WorkspaceListItem } from '~/types/api'

export const useWorkspaceStore = defineStore('workspace', () => {
  const workspaces = ref<WorkspaceListItem[] | null>(null)
  const loading = ref(false)
  const error = ref<string | null>(null)

  async function refresh() {
    loading.value = true
    error.value = null
    try {
      const { request } = useApiClient()
      workspaces.value = await request<WorkspaceListItem[]>('/workspaces', { method: 'GET' })
    } catch (e: unknown) {
      error.value = (e as { message?: string }).message ?? 'Failed to load workspaces.'
    } finally {
      loading.value = false
    }
  }

  return { workspaces, loading, error, refresh }
})
