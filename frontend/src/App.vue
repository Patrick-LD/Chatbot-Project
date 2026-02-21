<script setup lang="ts">
import ChatWindow from './components/ChatWindow.vue'
import DocumentPanel from './components/DocumentPanel.vue'
</script>

<template>
  <div class="app-layout">
    <header class="app-header">
      <h1>RAG Chatbot</h1>
    </header>
    <div class="app-body">
      <DocumentPanel />
      <main class="chat-area">
        <ChatWindow />
      </main>
    </div>
  </div>
</template>

<style>
*, *::before, *::after { box-sizing: border-box; }

body {
  margin: 0;
  font-family: 'Segoe UI', system-ui, sans-serif;
  background: #fff;
  color: #1a1a1a;
}
</style>

<style scoped>
.app-layout {
  display: flex;
  flex-direction: column;
  height: 100vh;
}

.app-header {
  height: 52px;
  display: flex;
  align-items: center;
  padding: 0 20px;
  background: #fff;
  border-bottom: 1px solid #e5e5e5;
  flex-shrink: 0;
}

.app-header h1 {
  font-size: 1.05rem;
  font-weight: 700;
  color: #1a1a1a;
  margin: 0;
}

.app-body {
  display: flex;
  flex: 1;
  overflow: hidden;
}

.chat-area {
  flex: 1;
  display: flex;
  flex-direction: column;
  overflow: hidden;
}
</style>
