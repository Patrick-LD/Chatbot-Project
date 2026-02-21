<script setup lang="ts">
import { ref, nextTick, onUnmounted } from 'vue'
import MessageBubble from './MessageBubble.vue'
import { streamChat, type ChatMessage } from '../services/chatService'

const messages = ref<(ChatMessage & { streaming?: boolean })[]>([])
const input = ref('')
const isLoading = ref(false)
const messagesContainer = ref<HTMLElement>()
let abortController: AbortController | null = null

async function scrollToBottom() {
  await nextTick()
  if (messagesContainer.value)
    messagesContainer.value.scrollTop = messagesContainer.value.scrollHeight
}

async function sendMessage() {
  const text = input.value.trim()
  if (!text || isLoading.value) return

  input.value = ''
  isLoading.value = true

  messages.value.push({ role: 'user', content: text })
  const assistantMsg = { role: 'assistant' as const, content: '', streaming: true }
  messages.value.push(assistantMsg)
  await scrollToBottom()

  abortController = new AbortController()

  try {
    const history: ChatMessage[] = messages.value
      .slice(0, -2)
      .map(m => ({ role: m.role, content: m.content }))

    await streamChat(
      text,
      history,
      (chunk) => {
        assistantMsg.content += chunk
        scrollToBottom()
      },
      () => {
        assistantMsg.streaming = false
        isLoading.value = false
      },
      abortController.signal
    )
  } catch (err: unknown) {
    if (err instanceof Error && err.name !== 'AbortError') {
      assistantMsg.content = 'Der opstod en fejl. Prøv igen.'
      assistantMsg.streaming = false
    }
    isLoading.value = false
  }
}

function stopGeneration() {
  abortController?.abort()
  isLoading.value = false
  const last = messages.value[messages.value.length - 1]
  if (last?.streaming) last.streaming = false
}

function handleKeydown(e: KeyboardEvent) {
  if (e.key === 'Enter' && !e.shiftKey) {
    e.preventDefault()
    sendMessage()
  }
}

function autoResize(e: Event) {
  const el = e.target as HTMLTextAreaElement
  el.style.height = 'auto'
  el.style.height = Math.min(el.scrollHeight, 160) + 'px'
}

onUnmounted(() => abortController?.abort())
</script>

<template>
  <div class="chat-window">
    <div class="messages" ref="messagesContainer">
      <div v-if="messages.length === 0" class="empty-state">
        <p>Stil et spørgsmål om dine dokumenter ✦</p>
      </div>
      <MessageBubble
        v-for="(msg, i) in messages"
        :key="i"
        :role="msg.role"
        :content="msg.content"
        :streaming="msg.streaming"
      />
    </div>

    <div class="input-area">
      <textarea
        v-model="input"
        placeholder="Skriv dit spørgsmål..."
        rows="1"
        :disabled="isLoading"
        @keydown="handleKeydown"
        @input="autoResize"
      />
      <button v-if="!isLoading" @click="sendMessage" :disabled="!input.trim()">
        Send
      </button>
      <button v-else class="stop-btn" @click="stopGeneration">
        Stop
      </button>
    </div>
  </div>
</template>

<style scoped>
.chat-window {
  display: flex;
  flex-direction: column;
  height: 100%;
  background: #fff;
}

.messages {
  flex: 1;
  overflow-y: auto;
  padding: 24px 20px;
  scroll-behavior: smooth;
}

.empty-state {
  height: 100%;
  display: flex;
  align-items: center;
  justify-content: center;
  color: #aaa;
  font-size: 1rem;
}

.input-area {
  display: flex;
  gap: 10px;
  padding: 16px 20px;
  border-top: 1px solid #e5e5e5;
  background: #fafafa;
}

textarea {
  flex: 1;
  resize: none;
  border: 1px solid #d0d0d0;
  border-radius: 12px;
  padding: 10px 14px;
  font-size: 0.95rem;
  font-family: inherit;
  line-height: 1.5;
  outline: none;
  transition: border-color 0.2s;
  min-height: 42px;
  max-height: 160px;
  overflow-y: auto;
}

textarea:focus {
  border-color: #4f8ef7;
}

button {
  padding: 10px 20px;
  border: none;
  border-radius: 12px;
  background: #4f8ef7;
  color: #fff;
  font-size: 0.9rem;
  font-weight: 600;
  cursor: pointer;
  align-self: flex-end;
  transition: background 0.2s;
  white-space: nowrap;
}

button:hover:not(:disabled) {
  background: #3a78e0;
}

button:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.stop-btn {
  background: #e05555;
}

.stop-btn:hover {
  background: #c93a3a;
}
</style>
