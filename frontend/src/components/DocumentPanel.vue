<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { getDocuments, reindexDocuments } from '../services/chatService'

const files = ref<string[]>([])
const isIndexing = ref(false)
const statusMessage = ref('')

async function loadDocuments() {
  try {
    files.value = await getDocuments()
  } catch {
    // Qdrant may not be ready yet
  }
}

async function reindex() {
  isIndexing.value = true
  statusMessage.value = ''
  try {
    const result = await reindexDocuments()
    files.value = await getDocuments()
    statusMessage.value = `✓ ${result.filesProcessed} fil(er), ${result.chunksCreated} chunks indekseret`
  } catch {
    statusMessage.value = '✗ Fejl under indeksering'
  } finally {
    isIndexing.value = false
  }
}

onMounted(loadDocuments)
</script>

<template>
  <aside class="document-panel">
    <div class="panel-header">
      <h2>Dokumenter</h2>
      <button @click="reindex" :disabled="isIndexing" class="reindex-btn">
        <span v-if="isIndexing" class="spinner" />
        <span v-else>↺</span>
        {{ isIndexing ? 'Indekserer...' : 'Genindeksér' }}
      </button>
    </div>

    <p v-if="statusMessage" :class="['status', statusMessage.startsWith('✓') ? 'success' : 'error']">
      {{ statusMessage }}
    </p>

    <ul v-if="files.length > 0" class="file-list">
      <li v-for="file in files" :key="file" class="file-item">
        <span class="file-icon">📄</span>
        <span class="file-name">{{ file }}</span>
      </li>
    </ul>

    <div v-else class="empty-docs">
      <p>Ingen dokumenter indekseret.</p>
      <p class="hint">Placer <code>.md</code>-filer i <code>documents/</code>-mappen og klik "Genindeksér".</p>
    </div>
  </aside>
</template>

<style scoped>
.document-panel {
  width: 260px;
  min-width: 220px;
  background: #f7f7f8;
  border-right: 1px solid #e5e5e5;
  display: flex;
  flex-direction: column;
  padding: 20px 16px;
  gap: 12px;
  overflow-y: auto;
}

.panel-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

h2 {
  font-size: 0.9rem;
  font-weight: 700;
  color: #333;
  margin: 0;
  text-transform: uppercase;
  letter-spacing: 0.05em;
}

.reindex-btn {
  display: flex;
  align-items: center;
  gap: 4px;
  padding: 5px 10px;
  border: 1px solid #ccc;
  border-radius: 8px;
  background: #fff;
  font-size: 0.8rem;
  cursor: pointer;
  color: #444;
  transition: background 0.2s;
  white-space: nowrap;
}

.reindex-btn:hover:not(:disabled) {
  background: #e8f0fe;
  border-color: #4f8ef7;
  color: #4f8ef7;
}

.reindex-btn:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.spinner {
  display: inline-block;
  width: 12px;
  height: 12px;
  border: 2px solid #ccc;
  border-top-color: #4f8ef7;
  border-radius: 50%;
  animation: spin 0.7s linear infinite;
}

@keyframes spin { to { transform: rotate(360deg); } }

.status {
  font-size: 0.8rem;
  padding: 6px 10px;
  border-radius: 6px;
  margin: 0;
}

.status.success { background: #d4edda; color: #155724; }
.status.error   { background: #f8d7da; color: #721c24; }

.file-list {
  list-style: none;
  margin: 0;
  padding: 0;
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.file-item {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 6px 8px;
  border-radius: 6px;
  background: #fff;
  border: 1px solid #ebebeb;
}

.file-icon { font-size: 0.9rem; }

.file-name {
  font-size: 0.82rem;
  color: #444;
  word-break: break-all;
}

.empty-docs {
  color: #999;
  font-size: 0.82rem;
  line-height: 1.6;
}

.hint {
  margin-top: 6px;
  color: #bbb;
}

code {
  background: #ebebeb;
  padding: 1px 4px;
  border-radius: 4px;
  font-size: 0.8rem;
}
</style>
