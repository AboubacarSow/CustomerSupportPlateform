# Customer Support Platform

A self-hosted, bilingual (English/Turkish) RAG customer-support platform built with .NET 9.

The project turns Markdown, PDF, and DOCX knowledge documents into searchable vector data and exposes that knowledge through an embeddable chat widget and a React administration panel.

![.NET](https://img.shields.io/badge/.NET-9-512BD4?logo=dotnet&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-pgvector-4169E1?logo=postgresql)
![React](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)
![License](https://img.shields.io/badge/license-MIT-green)

## Current stage

The core platform is implemented and runnable as a Docker Compose stack. The following features are available:

- Document ingestion for `.md`, `.pdf`, and `.docx` files
- English and Turkish document/question handling
- Structure-aware Markdown chunking and content extraction
- Asynchronous indexing through domain events and an outbox processor
- PostgreSQL/pgvector embeddings and similarity search
- Azure Blob Storage through the Azurite Docker emulator for local development
- Ollama or OpenAI chat and embedding providers
- JWT authentication, refresh-token rotation, and role-based authorization
- Seeded `Admin` and `User` roles
- Public, rate-limited chat endpoints
- Persistent chat sessions and message history
- A Shadow DOM embeddable JavaScript widget
- A React administration panel for dashboard, documents, sessions, and users
- Docker images and GitHub Actions CI

This is currently an internship-stage, self-hosted implementation rather than a hardened multi-tenant SaaS.

## Features

### Knowledge management

- Upload documents as Markdown, PDF, or DOCX
- Specify a document title, description, and language
- Uploading the same file name and language updates existing document content
- Track ingestion status
- List, retrieve, and delete documents
- Store and retrieve vectors in PostgreSQL with `pgvector`
- Use language-aware retrieval to prefer chunks from the detected question language

### Chat

- Detect English or Turkish questions
- Generate a query embedding
- Retrieve the most relevant chunks
- Assemble a context-limited prompt
- Generate answers through Ollama or OpenAI
- Persist sessions and conversation messages
- Limit chat history and retrieval candidates through configuration
- Support public widget authentication with a shared API key
- Apply per-IP chat rate limiting

### Administration

The React admin panel provides:

- System dashboard metrics
- Document listing and upload
- Chat session listing and transcript viewing
- User listing
- User locking/unlocking
- Role assignment

Administrative routes require the `Admin` role.

## Architecture

```mermaid
flowchart LR
    W[Chat Widget] --> API[ASP.NET Core API]
    A[React Admin Panel] --> API

    API --> AUTH[Identity and JWT]
    API --> Q[Carter Endpoints / ConduitR]
    Q --> APP[Application Workflows]

    APP --> DB[(PostgreSQL + pgvector)]
    APP --> LOCAL[Temporary Local Storage]
    APP --> OUTBOX[Outbox Processor]

    OUTBOX --> EXTRACT[PDF / DOCX / Markdown Extraction]
    EXTRACT --> CHUNK[Semantic Chunking]
    CHUNK --> EMBED[Embedding Provider]
    EMBED --> DB

    DB --> SEARCH[Vector Similarity Search]
    SEARCH --> PROMPT[Prompt Assembly]
    PROMPT --> AI[Chat Provider]
    AI --> API
```

The backend follows a modular four-project structure:

```text
src/
├── CustomerSupportPlateform.API
├── CustomerSupportPlateform.Application
├── CustomerSupportPlateform.Domain
└── CustomerSupportPlateform.Infrastructure
tests/
└── CustomerSupportPlateform.Tests
admin-panel/
samples/
```

Key boundaries include:

- Carter endpoints and ConduitR handlers in the application layer
- EF Core entities and domain events in the domain/infrastructure layers
- `IEmbeddingGenerator` and `IChatCompletion` provider abstractions
- `IBlobStorage` storage abstraction backed locally by Azurite
- `IContentExtractor` implementations for Markdown, PDF, and DOCX
- A hosted outbox processor for reliable asynchronous indexing

## RAG workflow

### Document ingestion

1. An administrator uploads a document through `/api/knowledges`.
2. The file is stored in the `knowledges` Azure Blob container.
3. A knowledge document record is created or upgraded.
4. A domain event is persisted and processed by the outbox processor.
5. The file format is extracted to text.
6. Markdown structure is preserved where available and content is split into chunks.
7. Chunk embeddings are generated through Ollama or OpenAI.
8. Chunk vectors and metadata are stored in PostgreSQL.
9. The document indexing status is updated.

PDF and DOCX ingestion requires the selected infrastructure dependencies and valid document contents.

### Chat retrieval

1. Create or resolve a chat session.
2. Detect the question language.
3. Generate an embedding for the question.
4. Search stored vectors within the detected language.
5. Select up to `Rag:TopK` chunks within `Rag:MaxDistance`.
6. Include recent conversation history.
7. Send the assembled context to the selected chat provider.
8. Persist the question and answer as conversation messages.

## Technology stack

| Area | Technology |
| --- | --- |
| API | .NET 9, ASP.NET Core, Carter |
| Application workflows | ConduitR / CQRS-style handlers |
| Authentication | ASP.NET Core Identity, JWT, refresh tokens |
| Data access | Entity Framework Core |
| Database | PostgreSQL 16 |
| Vector search | pgvector |
| AI providers | Ollama, OpenAI-compatible implementations |
| Default chat model | Configurable; Compose example uses `qwen3:1.7b` |
| Default embedding model | `nomic-embed-text:latest` |
| Markdown extraction | Markdig |
| PDF/DOCX extraction | PDF and DOCX extractors |
| Chunking | Semantic Kernel text chunking |
| Background processing | EF outbox hosted service |
| Admin UI | React 19, React Router, Vite |
| Widget | Vanilla JavaScript, Shadow DOM |
| Containers | Docker Compose |
| CI | GitHub Actions |

## Repository layout

```text
.github/workflows/ci.yml       # Backend and admin-panel CI
.env.example                   # Docker Compose environment template
docker-compose.yml             # PostgreSQL, Azurite, Ollama, API, and admin UI
admin-panel/                   # React administration application
samples/                       # Embeddable widget demo
src/                           # API, application, domain, and infrastructure
tests/                         # xUnit test project
CustomerSupportPlateform.slnx
```

## Quick start with Docker Compose

### Prerequisites

- Docker Desktop
- .NET 9 SDK for local API development
- Node.js 22 for local admin-panel development

### 1. Create the environment file

Copy the example and replace all placeholder secrets:

```bash
copy .env.example .env
```

PowerShell:

```powershell
Copy-Item .env.example .env
```

At minimum, set:

- `JWT_SIGNING_KEY` to a random secret of at least 32 characters
- `ADMIN_SEED_PASSWORD` to a password of at least 8 characters
- `OLLAMA_CHAT_MODEL` to an available Ollama chat model

### 2. Start the stack

```bash
docker compose up --build -d
docker compose exec ollama ollama pull qwen3:1.7b
docker compose exec ollama ollama pull nomic-embed-text
```

Useful URLs:

| Service | URL |
| --- | --- |
| Admin panel | `http://localhost:3000` |
| API | `http://localhost:5077` |
| Swagger | `http://localhost:5077/swagger` |
| Health | `http://localhost:5077/health` |
| Ollama | `http://localhost:11434` |
| Azurite Blob endpoint | `http://localhost:10000` |

Compose starts Azurite as a local Azure Blob Storage emulator and persists its data in the `azurite_data` volume. The API connects to it over the Compose network. On startup, the API applies EF Core migrations and seeds the `Admin` and `User` roles plus the configured administrator account.

## Local development

### API

The API requires PostgreSQL and a Blob Storage endpoint; Ollama is also required when using the Ollama AI provider. If PostgreSQL and Azurite are running through Compose, configure a local API run with user secrets:

```bash
dotnet user-secrets init --project src/CustomerSupportPlateform.API
dotnet user-secrets set "Jwt:SigningKey" "<random secret of at least 32 characters>" --project src/CustomerSupportPlateform.API
dotnet user-secrets set "Chat:ApiKey" "<widget shared key>" --project src/CustomerSupportPlateform.API
dotnet user-secrets set "BlobStorage:ConnectionString" "UseDevelopmentStorage=true" --project src/CustomerSupportPlateform.API
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=customer_supportdb;Username=postgres;Password=<password>" --project src/CustomerSupportPlateform.API
dotnet user-secrets set "AdminSeed:Email" "admin@example.com" --project src/CustomerSupportPlateform.API
dotnet user-secrets set "AdminSeed:Password" "<strong password>" --project src/CustomerSupportPlateform.API
```

Start the API:

```bash
dotnet run --project src/CustomerSupportPlateform.API
```

### Admin panel

```bash
cd admin-panel
npm ci
npm run dev
```

The development panel expects the API through `/api`. Docker builds use Nginx configuration in `admin-panel/nginx.conf`.

### Widget demo

Open `samples/index.html` in a browser or serve the `samples` directory with a local static server.

Configure the widget's API URL and API key to match `Chat:ApiKey`.

## Configuration

The main settings are in `src/CustomerSupportPlateform.API/appsettings.json`. Compose variables are mapped in `docker-compose.yml`.

```json
{
  "Ai": {
    "Provider": "Ollama"
  },
  "Ollama": {
    "Endpoint": "http://localhost:11434",
    "ChatModel": "qwen3:1.7b",
    "EmbeddingModel": "nomic-embed-text:latest"
  },
  "Rag": {
    "TopK": 4,
    "MaxDistance": 0.35,
    "MaxHistoryMessages": 20,
    "NoAnswerMessage": "I don't have information about that in the knowledge base."
  },
  "Jwt": {
    "Issuer": "CustomerSupportPlateform",
    "Audience": "CustomerSupportPlateform.Clients",
    "AccessTokenMinutes": 15,
    "RefreshTokenDays": 14,
    "SigningKey": "<at least 32 characters>"
  },
  "Chat": {
    "ApiKey": "<optional shared widget key>"
  },
  "Cors": {
    "AllowedOrigins": []
  },
  "RateLimiting": {
    "ChatPermitsPerMinute": 20
  },
  "Outbox": {
    "BatchSize": 20,
    "PollingInterval": "00:00:10",
    "MaxAttempts": 5,
    "BaseBackoff": "00:00:30"
  },
  "BlobStorage": {
    "ConnectionString": "<Azurite or Azure Blob Storage connection string>"
  }
}
```

The supported AI provider values include `Ollama` and `OpenAI`. Provider selection and credentials are applied through `Ai:Provider` and the provider-specific configuration.
Use `UseDevelopmentStorage=true` when running the API on the host against locally running Azurite. Docker Compose supplies a connection string that addresses the Azurite service by its Compose DNS name.

When `Chat:ApiKey` is empty, the public widget-key check is disabled. Production deployments should configure a key and trusted CORS origins.

## API overview

| Method | Route | Authentication | Purpose |
| --- | --- | --- | --- |
| `POST` | `/api/auth/register` | Public | Register a user |
| `POST` | `/api/auth/login` | Public | Login and return token pair |
| `POST` | `/api/auth/refresh` | Public | Rotate refresh token |
| `POST` | `/api/auth/logout` | Bearer | Revoke refresh token |
| `GET` | `/api/account/me` | Bearer | Return current profile |
| `POST` | `/api/knowledges` | Admin | Upload/update a document |
| `GET` | `/api/knowledges` | Admin | List documents |
| `GET` | `/api/knowledges/{id}` | Admin | Get document status |
| `DELETE` | `/api/knowledges/{id}` | Admin | Delete document and chunks |
| `POST` | `/api/sessions` | Public | Create a chat session |
| `GET` | `/api/sessions/{id}/messages` | Bearer or session client | Get message history |
| `POST` | `/api/chat` | API key or bearer | Generate a chat answer |
| `GET` | `/api/admin/dashboard` | Admin | Dashboard metrics |
| `GET` | `/api/admin/users` | Admin | Search/list users |
| `PUT` | `/api/admin/users/{id}/lock` | Admin | Lock/unlock a user |
| `PUT` | `/api/admin/users/{id}/roles` | Admin | Replace user roles |
| `GET` | `/api/admin/sessions` | Admin | List sessions |
| `GET` | `/api/admin/sessions/{id}/messages` | Admin | Get a session transcript |
| `GET` | `/health` | Public | Database/Ollama health |

Authentication uses short-lived JWT access tokens and hashed, rotating refresh tokens. Send access tokens as:

```http
Authorization: Bearer <accessToken>
```

The embeddable widget can instead send:

```http
X-API-KEY: <shared widget key>
```

## Upload example

```http
POST /api/knowledges
Authorization: Bearer <accessToken>
Content-Type: multipart/form-data

Title=Password Policy
Description=Internal password requirements
Language=English
File=<policy.pdf>
```

Supported file extensions are `.md`, `.pdf`, and `.docx`.

An upload is returned after the file is stored and the knowledge record/event is persisted. The outbox processor completes chunking and embedding asynchronously. Poll `GET /api/knowledges/{id}` to inspect the document indexing status.

## Administration panel

The admin panel is available at `http://localhost:3000` in the Compose stack.

Sign in with the seeded administrator account or credentials configured in `ADMIN_SEED_EMAIL` and `ADMIN_SEED_PASSWORD`.

The panel can:

- View counts and system status
- Upload, inspect, and delete documents
- Search and browse chat sessions
- Read session transcripts
- Search users
- Lock or unlock accounts
- Change assigned roles

## Tests

Run the backend tests:

```bash
dotnet test tests/CustomerSupportPlateform.Tests/CustomerSupportPlateform.Tests.csproj
```

Run admin-panel checks:

```bash
cd admin-panel
npm ci
npm run lint
npm run build
```

The GitHub Actions workflow runs both the backend build/test suite and the admin-panel lint/build.

## Known limitations

- Local development uses Azurite. A production Azure Blob Storage account can be configured through `BLOB_STORAGE_CONNECTION_STRING`; Railway/S3 storage is not the active adapter.
- Documents already stored by earlier versions as local file paths must be re-uploaded or migrated into Blob Storage before indexing with this version.
- The platform is not a complete multi-tenant SaaS with organization isolation.
- Documents are shared through the knowledge base rather than owned by individual users.
- Language detection is heuristic and can misclassify very short or neutral text.
- Chat answers are non-streaming.
- No automated RAG retrieval/answer evaluation suite is included.
- CPU-only Ollama inference can be slow.
- No quota or usage billing system is implemented.
- Hosted provider credentials must be supplied manually and are not managed by the repository.
- A new file uses a domain event/outbox flow to decouple indexing from the HTTP upload; failed outbox work can remain subject to retry/backoff configuration.
- Production deployment, monitoring, backups, and secret rotation require additional operational configuration.

## Roadmap

### Completed

- [x] Markdown, PDF, and DOCX ingestion
- [x] Asynchronous outbox-based document indexing
- [x] PostgreSQL/pgvector retrieval
- [x] English/Turkish language-aware retrieval
- [x] Ollama and OpenAI provider abstractions
- [x] JWT authentication and refresh tokens
- [x] Admin and user roles
- [x] Document CRUD and indexing status
- [x] Persistent chat sessions and history
- [x] Public chat API key and per-IP rate limiting
- [x] React administration panel
- [x] Docker Compose stack
- [x] GitHub Actions CI

### Next

- [ ] Validate and document production S3/Railway bucket deployment
- [ ] Harden multi-tenant document and session ownership
- [ ] Add streaming chat responses
- [ ] Add document update/re-indexing controls
- [ ] Add retrieval and answer-quality evaluation
- [ ] Add user invitation/activation workflows
- [ ] Add usage quotas and client registration
- [ ] Improve production observability and backup procedures
- [ ] Add end-to-end and integration tests
- [ ] Add Kubernetes or managed-cloud deployment templates

## Security notes

- Never commit `.env`, signing keys, API keys, database passwords, or cloud credentials.
- Use strong JWT signing keys and rotate them through the deployment secret manager.
- Configure `Cors:AllowedOrigins` for widget hosts in deployed environments.
- Configure `Chat:ApiKey` for public widget deployments.
- Use HTTPS and an appropriate reverse proxy in production.
- Review production blob access policies, backups, and lifecycle policies.

## License

MIT. See `LICENSE` if one is present in the repository.
