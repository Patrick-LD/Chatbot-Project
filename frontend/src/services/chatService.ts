const API_BASE = 'http://localhost:5000/api'

export interface ChatMessage {
  role: 'user' | 'assistant'
  content: string
}

export async function streamChat(
  message: string,
  history: ChatMessage[],
  onChunk: (chunk: string) => void,
  onDone: () => void,
  signal?: AbortSignal
): Promise<void> {
  const response = await fetch(`${API_BASE}/chat`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ message, history }),
    signal
  })

  if (!response.ok) throw new Error(`HTTP ${response.status}`)
  if (!response.body) throw new Error('No response body')

  const reader = response.body.getReader()
  const decoder = new TextDecoder()
  let buffer = ''

  while (true) {
    const { done, value } = await reader.read()
    if (done) break

    buffer += decoder.decode(value, { stream: true })
    const lines = buffer.split('\n')
    buffer = lines.pop() ?? ''

    for (const line of lines) {
      if (!line.startsWith('data: ')) continue
      const data = line.slice(6).trim()
      if (data === '[DONE]') { onDone(); return }
      try {
        const text = JSON.parse(data) as string
        onChunk(text)
      } catch { /* ignore malformed chunks */ }
    }
  }

  onDone()
}

export async function getDocuments(): Promise<string[]> {
  const res = await fetch(`${API_BASE}/document`)
  const data = await res.json() as { files: string[] }
  return data.files
}

export async function reindexDocuments(): Promise<{ filesProcessed: number; chunksCreated: number }> {
  const res = await fetch(`${API_BASE}/document/reindex`, { method: 'POST' })
  return res.json()
}
