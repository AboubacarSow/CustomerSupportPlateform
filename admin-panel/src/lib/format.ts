export function formatDate(value: string | null | undefined): string {
  if (!value) return '—'
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) return '—'
  return date.toLocaleString()
}

export function formatBytes(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}

export function statusClass(status: string): string {
  switch (status.toLowerCase()) {
    case 'indexed':
      return 'ok'
    case 'failed':
      return 'bad'
    case 'indexing':
      return 'busy'
    default:
      return 'idle'
  }
}
