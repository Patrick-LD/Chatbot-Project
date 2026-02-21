<script setup lang="ts">
import { computed } from 'vue'
import { marked } from 'marked'
import DOMPurify from 'dompurify'

const props = defineProps<{
  role: 'user' | 'assistant'
  content: string
  streaming?: boolean
}>()

const renderedContent = computed(() => {
  if (props.role === 'user') return props.content
  const html = marked.parse(props.content) as string
  return DOMPurify.sanitize(html)
})
</script>

<template>
  <div :class="['message', role]">
    <div class="bubble">
      <div v-if="role === 'assistant'" class="markdown" v-html="renderedContent" />
      <div v-else class="user-text">{{ content }}</div>
      <span v-if="streaming" class="cursor">▋</span>
    </div>
  </div>
</template>

<style scoped>
.message {
  display: flex;
  margin-bottom: 16px;
}

.message.user {
  justify-content: flex-end;
}

.message.assistant {
  justify-content: flex-start;
}

.bubble {
  max-width: 75%;
  padding: 12px 16px;
  border-radius: 18px;
  line-height: 1.6;
  font-size: 0.95rem;
  position: relative;
}

.message.user .bubble {
  background: #4f8ef7;
  color: #fff;
  border-bottom-right-radius: 4px;
}

.message.assistant .bubble {
  background: #f0f0f0;
  color: #1a1a1a;
  border-bottom-left-radius: 4px;
}

.user-text {
  white-space: pre-wrap;
  word-break: break-word;
}

.cursor {
  animation: blink 0.8s step-end infinite;
  margin-left: 2px;
}

@keyframes blink {
  50% { opacity: 0; }
}

/* Markdown styles */
.markdown :deep(p) { margin: 0 0 8px; }
.markdown :deep(p:last-child) { margin-bottom: 0; }
.markdown :deep(pre) {
  background: #1e1e1e;
  color: #d4d4d4;
  padding: 12px;
  border-radius: 8px;
  overflow-x: auto;
  font-size: 0.875rem;
  margin: 8px 0;
}
.markdown :deep(code) {
  background: #e0e0e0;
  padding: 1px 5px;
  border-radius: 4px;
  font-family: 'Consolas', monospace;
  font-size: 0.875rem;
}
.markdown :deep(pre code) {
  background: none;
  padding: 0;
}
.markdown :deep(ul), .markdown :deep(ol) {
  padding-left: 20px;
  margin: 6px 0;
}
.markdown :deep(li) { margin: 3px 0; }
.markdown :deep(strong) { font-weight: 600; }
.markdown :deep(blockquote) {
  border-left: 3px solid #aaa;
  margin: 8px 0;
  padding-left: 12px;
  color: #555;
}
</style>
