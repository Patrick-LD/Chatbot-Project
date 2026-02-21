# Chatbot - Spec

## Overview

Lokal RAG-chatbot hvor brugeren kan stille spørgsmål som besvares ud fra indholdet af Markdown-filer.
Ingen cloud-afhængighed – alt kører lokalt via Ollama og Qdrant.

---

## Stack

| Lag | Teknologi |
|-----|-----------|
| Backend | ASP.NET Core 8 Web API (C#) |
| Frontend | Vue 3 + Vite + TypeScript |
| Chat LLM | Ollama – `mistral:7b` |
| Embedding | Ollama – `nomic-embed-text` |
| Vector DB | Qdrant (Docker) |
| Dokumenter | `.md`-filer i `documents/`-mappe |
| Auth | Ingen – åben for alle |

---

## Features

- Brugeren stiller spørgsmål i en chat-UI
- Svar genereres ud fra indholdet af lokale Markdown-filer (RAG)
- Streaming af svar i realtid
- Multi-turn samtalehistorik inden for en session
- Markdown-rendering af bot-svar
- Dokumentpanel med liste over indekserede filer
- "Genindeksér"-knap til at opdatere dokumentindekset

---

## Arkitektur

```
Chatbot-Project/
├── backend/
│   └── ChatbotApi/
│       ├── ChatbotApi.csproj
│       ├── Program.cs
│       ├── Controllers/
│       │   ├── ChatController.cs        ← POST /api/chat (SSE streaming)
│       │   └── DocumentController.cs   ← GET /api/documents, POST /api/documents/reindex
│       ├── Services/
│       │   ├── OllamaService.cs         ← chat completion + embeddings via HTTP
│       │   ├── QdrantService.cs         ← upsert + search vectors
│       │   ├── DocumentIngestionService.cs ← parse MD → chunk → embed → store
│       │   └── RagService.cs            ← orkestrerer RAG-pipeline
│       ├── Models/
│       │   ├── ChatModels.cs
│       │   └── DocumentModels.cs
│       └── appsettings.json
├── frontend/
│   ├── package.json
│   ├── vite.config.ts
│   └── src/
│       ├── App.vue
│       ├── main.ts
│       ├── components/
│       │   ├── ChatWindow.vue           ← chat UI + streaming
│       │   ├── MessageBubble.vue        ← markdown-rendering af svar
│       │   └── DocumentPanel.vue        ← vis indekserede docs + genindeksér-knap
│       └── services/
│           └── chatService.ts           ← fetch SSE-stream fra backend
├── docker-compose.yml                   ← starter Qdrant
└── documents/                           ← placer .md-filer her
```

---

## Backend – Services

### OllamaService
- `GetEmbeddingAsync(text)` → kalder `POST http://localhost:11434/api/embeddings`
- `StreamChatAsync(messages)` → kalder `POST http://localhost:11434/api/chat` med `stream: true`
- Modeller konfigureres i `appsettings.json`

### QdrantService
- Bruger **Qdrant.Client** NuGet-pakke
- `UpsertAsync(id, vector, payload)` → gemmer chunk med metadata (filnavn, chunk-tekst)
- `SearchAsync(queryVector, topK)` → returnerer top-K relevante chunks

### DocumentIngestionService
- Scanner `documents/`-mappen for `.md`-filer
- Chunker per header/afsnit (maks ~500 tokens pr. chunk)
- For hvert chunk: embed via Ollama → upsert i Qdrant
- Returnerer statistik (antal filer, antal chunks)

### RagService
- `AskAsync(userQuery, chatHistory)`:
  1. Embed user query
  2. Søg Qdrant (top 5 chunks)
  3. Byg system-prompt med kontekst fra chunks
  4. Stream svar fra Ollama med hele chat-historik

---

## API Endpoints

| Method | Endpoint | Beskrivelse |
|--------|----------|-------------|
| POST | `/api/chat` | Send besked, modtag SSE-stream |
| GET | `/api/documents` | List indekserede filer |
| POST | `/api/documents/reindex` | Trigger genindeksering af `documents/`-mappen |

### POST /api/chat
```json
Request:  { "message": "...", "history": [{ "role": "user/assistant", "content": "..." }] }
Response: text/event-stream (SSE)
```

---

## Frontend – Komponenter

### ChatWindow.vue
- Viser besked-historik i scroll-container
- Input-felt med send-knap (Enter sender)
- Streamer svar via Fetch ReadableStream
- Sender chat-historik med til backend

### MessageBubble.vue
- Renders markdown i bot-svar via **marked** + **DOMPurify**
- Bruger/bot skelnes visuelt

### DocumentPanel.vue
- Liste over indekserede `.md`-filer
- Knap: "Genindeksér dokumenter"
- Viser indekserings-status

---

## Konfiguration (appsettings.json)

```json
{
  "Ollama": {
    "BaseUrl": "http://localhost:11434",
    "ChatModel": "mistral:7b",
    "EmbeddingModel": "nomic-embed-text"
  },
  "Qdrant": {
    "Host": "localhost",
    "Port": 6334,
    "CollectionName": "documents"
  },
  "Documents": {
    "FolderPath": "../../documents"
  }
}
```

---

## Implementeringsplan

1. `docker-compose.yml` – Qdrant
2. Backend: Models → Services → Controllers → Program.cs
3. Frontend: chatService → MessageBubble → ChatWindow → DocumentPanel → App.vue

---

## Kørsel (lokalt)

```bash
# 1. Start Qdrant
docker compose up -d

# 2. Hent Ollama-modeller (første gang)
ollama pull mistral:7b
ollama pull nomic-embed-text

# 3. Start backend
cd backend/ChatbotApi
dotnet run

# 4. Start frontend
cd frontend
npm install
npm run dev
```

Åbn browseren på `http://localhost:5173`.
Placer `.md`-filer i `documents/`-mappen og klik "Genindeksér" i UI'en.
