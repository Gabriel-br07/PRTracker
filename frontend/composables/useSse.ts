export function useSse(workspaceId: string) {
  const config = useRuntimeConfig()
  const status = ref<'connecting' | 'open' | 'closed' | 'error'>('closed')
  const lastEvent = ref<{ event: string; data: unknown } | null>(null)

  let es: EventSource | null = null

  function connect() {
    if (!import.meta.client) return
    disconnect()

    status.value = 'connecting'
    const url = new URL(`/workspaces/${workspaceId}/events`, config.public.apiBaseUrl)
    es = new EventSource(url.toString(), { withCredentials: true })

    es.onopen = () => (status.value = 'open')
    es.onerror = () => (status.value = 'error')

    es.addEventListener('ingestion', (msg) => {
      try {
        lastEvent.value = { event: 'ingestion', data: JSON.parse((msg as MessageEvent).data) }
      } catch {
        lastEvent.value = { event: 'ingestion', data: (msg as MessageEvent).data }
      }
    })
  }

  function disconnect() {
    if (es) {
      es.close()
      es = null
    }
    status.value = 'closed'
  }

  onBeforeUnmount(disconnect)

  return { status, lastEvent, connect, disconnect }
}
