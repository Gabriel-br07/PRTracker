export type ApiErrorDto = {
  code: string
  message: string
  details: unknown | null
  correlationId: string | null
}

export type WorkspaceListItem = {
  id: string
  name: string
  role: 'Owner' | 'Manager' | 'Viewer' | string
}
