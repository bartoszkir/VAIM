# VAIM — AI Prompt Marketplace API

A production-ready **ASP.NET Core 10** REST API that powers an AI Prompt Marketplace.  
Users can create, browse, tag, like and download AI prompts. Prompts can be grouped into **Bundles** — either curated manually or generated automatically from a natural language description using **Azure OpenAI (GPT-4o)**. A **hybrid search** endpoint combines fast DB full-text search with GPT-4o semantic search across both prompts and bundles.

---

## Table of Contents

- [Solution Structure](#solution-structure)
- [Tech Stack](#tech-stack)
- [Architecture](#architecture)
- [Authentication](#authentication)
- [API Reference](#api-reference)
  - [Auth](#auth-apíauth)
  - [Prompts](#prompts-apiprompts)
  - [Bundles](#bundles-apibundles)
  - [Search](#search-apisearch)
  - [Download](#download-apidownload)
  - [Tags](#tags-apitags)
- [Data Model](#data-model)
- [Configuration](#configuration)
- [Getting Started](#getting-started)
- [Database Migrations](#database-migrations)
- [AI Features](#ai-features)
- [Error Handling](#error-handling)

---

## Solution Structure

```
VAIM.sln
└── src/
    ├── VAIM/                   # Web host — entry point, middleware pipeline, DI wiring
    ├── Marketplace/            # Core domain — controllers, services, persistence, AI client
    └── UserIdentity/           # Authentication — Veracity OIDC integration
```

| Project | SDK | Responsibility |
|---|---|---|
| `VAIM` | `Microsoft.NET.Sdk.Web` | Host, `Program.cs`, configuration, CORS |
| `Marketplace` | `Microsoft.NET.Sdk` + AspNetCore | Domain logic, EF Core, Azure OpenAI client |
| `UserIdentity` | `Microsoft.NET.Sdk` | Veracity B2C OIDC, cookie auth, user identity |

---

## Tech Stack

| Concern | Technology |
|---|---|
| Framework | .NET 10 / ASP.NET Core 10 |
| Database | SQL Server via **Entity Framework Core 10** |
| AI | **Azure OpenAI** (GPT-4o) via `Azure.AI.OpenAI` |
| Authentication | **Veracity B2C** (OpenID Connect + Cookie) |
| Documentation | Swagger / Swashbuckle + XML comments |
| Result handling | **FluentResults** |
| JSON | `System.Text.Json` + `Newtonsoft.Json` (AI response parsing) |

---

## Architecture

```
HTTP Request
    │
    ▼
Controller          ← validates input, resolves current user, maps HTTP
    │
    ▼
Service             ← business logic, orchestration
    │
    ▼
MarketplaceContext  ← EF Core DbContext (direct injection, no repository layer)
    │
    ▼
SQL Server
```

Exceptions thrown in services bubble up to a single **`GlobalExceptionHandler`** (`IExceptionHandler`) which maps them to RFC 7807 `ProblemDetails` responses — controllers contain zero try/catch blocks.

---

## Authentication

All endpoints (except `SignIn`) require an active **Veracity session**.  
Authentication uses **OpenID Connect** with **cookie persistence**.

| Flow | Endpoint |
|---|---|
| Login | `GET /api/auth/SignIn` → redirects to Veracity identity provider |
| Logout | `GET /api/auth/SignOut` → clears cookie + OIDC session |
| Profile | `GET /api/auth/me` → returns Veracity user profile |

The current user identity is resolved in controllers via:

```csharp
var user = HttpContext.User.Identity!.AuthenticatedUser();
// user.VeracityUserId → Guid used as AuthorId / UserId
```

> **CORS** — credentials (`withCredentials: true`) are required on all frontend requests. Allowed origins are configured per environment via `Cors:AllowedOrigins` in `appsettings`.

---

## API Reference

### Auth — `/api/auth`

| Method | Route | Auth | Description |
|---|---|---|---|
| `GET` | `/api/auth/SignIn` | ❌ | Redirects to Veracity login |
| `GET` | `/api/auth/SignOut` | ✅ | Clears session, redirects to post-logout URI |
| `GET` | `/api/auth/me` | ✅ | Returns current user's Veracity profile and subscribes to service |

---

### Prompts — `/api/prompts`

All prompt endpoints require authentication.

| Method | Route | Description |
|---|---|---|
| `GET` | `/api/prompts/types` | Returns all prompt types (enum values) |
| `GET` | `/api/prompts/toolTypes` | Returns all tool types (enum values) |
| `GET` | `/api/prompts?type=&toolType=&tagIds=` | Returns all public prompts, optional filters |
| `GET` | `/api/prompts/paging?page=1&pageSize=20&type=&toolType=&tagIds=` | Paginated public prompts, optional filters |
| `GET` | `/api/prompts/{id}` | Single prompt by ID |
| `GET` | `/api/prompts/{id}/download` | Download prompt content as a `.md` file |
| `POST` | `/api/prompts/create` | Create a prompt manually |
| `POST` | `/api/prompts/create/markdown` | Create a prompt via AI parsing from markdown |
| `PUT` | `/api/prompts/{id}` | Update an existing prompt |
| `POST` | `/api/prompts/{id}/like` | Like a prompt (once per user) |
| `DELETE` | `/api/prompts/{id}/like` | Remove a like from a prompt |
| `GET` | `/api/prompts/my-likes` | Returns all prompt IDs liked by the current user |

#### `GET /api/prompts/types`
```json
[
  { "id": 1, "name": "Prompt" },
  { "id": 2, "name": "Agent" },
  { "id": 3, "name": "Instruction" },
  { "id": 4, "name": "Skill" }
]
```

#### `GET /api/prompts/toolTypes`
```json
[
  { "id": 1, "name": "Copilot" },
  { "id": 2, "name": "Claude" }
]
```

#### `GET /api/prompts` — optional query parameters

| Parameter | Type | Required | Description |
|---|---|---|---|
| `type` | `PromptType` | No | Filter by prompt type. Accepts numeric (`1`) or name (`Agent`). Omit for all. |
| `toolType` | `ToolType` | No | Filter by tool. Returns prompts whose `toolTypes` array contains this value. |
| `tagIds` | `Guid[]` | No | Filter by tags. Returns prompts tagged with **any** of the specified tag IDs. |

```
GET /api/prompts                                         → all
GET /api/prompts?type=Agent                              → Agents only
GET /api/prompts?toolType=Copilot                        → prompts supporting Copilot
GET /api/prompts?tagIds=guid1&tagIds=guid2               → prompts with either tag
GET /api/prompts?type=Skill&toolType=Claude&tagIds=guid1 → combined filters
```

#### `GET /api/prompts/paging` — query parameters

| Parameter | Type | Required | Description |
|---|---|---|---|
| `page` | `int` | No (default: `1`) | Page number, starting at 1. |
| `pageSize` | `int` | No (default: `20`) | Items per page, max `100`. |
| `type` | `PromptType` | No | Filter by prompt type. |
| `toolType` | `ToolType` | No | Filter by tool (prompts containing this tool). |
| `tagIds` | `Guid[]` | No | Filter by tags (prompts with any of these tags). |

```
GET /api/prompts/paging?page=1&pageSize=20
GET /api/prompts/paging?page=1&pageSize=20&type=Skill
GET /api/prompts/paging?page=1&pageSize=20&toolType=Copilot&tagIds=guid1&tagIds=guid2
```

Response shape:
```json
{
  "items": [ /* PromptDto[] */ ],
  "totalCount": 42,
  "page": 1,
  "pageSize": 20
}
```
> `totalCount` reflects the filtered count when `type` is provided.

#### `POST /api/prompts/create` — request body
```json
{
  "name": "Marketing GPT Prompt",
  "description": "Generates marketing campaigns",
  "content": "You are a marketing expert...",
  "type": 1,
  "toolTypes": [1, 2],
  "tagIds": ["3fa85f64-5717-4562-b3fc-2c963f66afa6"]
}
```

#### `POST /api/prompts/create/markdown` — request body
```json
{
  "markdownText": "# My Prompt\n\nThis prompt does X...",
  "type": 2,
  "toolTypes": [1]
}
```
> The markdown is sent to Azure OpenAI (GPT-4o). The LLM extracts `title`, `description`, `content` and `tags` automatically. Existing tags are matched by name; unrecognised tags are created.

#### `PromptDto` — response shape
```json
{
  "id": "3fa85f64-...",
  "name": "Marketing GPT Prompt",
  "description": "Generates marketing campaigns",
  "content": "You are a marketing expert...",
  "authorId": "3fa85f64-...",
  "authorDisplayName": "Unknown",
  "isPublic": false,
  "type": "Prompt",
  "toolTypes": ["Copilot", "Claude"],
  "createdAt": "2025-01-01T00:00:00Z",
  "updatedAt": null,
  "tags": [{ "id": "...", "name": "Marketing" }],
  "likesCount": 7
}
```
> `authorDisplayName` is **not stored in the database**. It will be resolved from Veracity subscriber services in a future iteration. Currently returns `"Unknown"`.

#### `PUT /api/prompts/{id}` — request body
```json
{
  "name": "Marketing GPT Prompt",
  "description": "Generates marketing campaigns",
  "content": "You are a marketing expert...",
  "type": 1,
  "toolTypes": [1, 2],
  "tagIds": ["3fa85f64-5717-4562-b3fc-2c963f66afa6"],
  "isPublic": true
}
```

#### `GET /api/prompts/{id}/download`
Returns the prompt `Content` field as a UTF-8 encoded `.md` file.

```
Content-Type: text/markdown
Content-Disposition: attachment; filename="{PromptName}.md"
```

#### `GET /api/prompts/my-likes`
Returns `Guid[]` — all prompt IDs liked by the authenticated user.  
Designed to be **fetched once on app load** and cached client-side:

```typescript
const likedIds = new Set(await fetch('/api/prompts/my-likes').then(r => r.json()));
const isLiked = (id: string) => likedIds.has(id); // O(1)
```

---

### Bundles — `/api/bundles`

All bundle endpoints require authentication.

A **Bundle** is a curated collection of prompt artifacts. Bundles can be created manually (static) or AI-generated (dynamic) from a natural language description.

| Method | Route | Description |
|---|---|---|
| `GET` | `/api/bundles/paging` | Paginated bundles with optional filters |
| `GET` | `/api/bundles/{id}` | Single bundle with all artifacts |
| `POST` | `/api/bundles/create` | Create a static bundle manually |
| `PUT` | `/api/bundles/{id}` | Update a bundle's metadata and artifacts |
| `POST` | `/api/bundles/generate` | AI-generate a bundle from a prompt |
| `GET` | `/api/bundles/{id}/download` | Download bundle as a ZIP of `.md` files |
| `POST` | `/api/bundles/download` | Download ZIP from explicit artifact IDs |

#### `GET /api/bundles/paging` — query parameters

| Parameter | Type | Required | Description |
|---|---|---|---|
| `page` | `int` | No (default: `1`) | Page number, starting at 1. |
| `pageSize` | `int` | No (default: `12`) | Items per page, max `100`. |
| `search` | `string` | No | Full-text filter on name and description. |
| `toolType` | `ToolType` | No | Filter bundles containing this tool. |
| `tagIds` | `Guid[]` | No | Filter bundles tagged with any of these tags. |

#### `POST /api/bundles/create` — request body
```json
{
  "name": "Secure Onboarding",
  "description": "Prompts for onboarding rollout",
  "artifactIds": ["9c2fe5f0-...", "4c6c0f95-..."],
  "toolTypes": [1, 2],
  "tagIds": ["1f4455f8-..."]
}
```

#### `PUT /api/bundles/{id}` — request body
Same shape as create. Replaces all artifacts and tags.

#### `POST /api/bundles/generate` — request body
```json
{ "prompt": "Build a secure onboarding bundle for frontend and API teams." }
```
> Sends the user’s description to GPT-4o. The model selects relevant public prompts from the database and returns a fully assembled `BundleDto` with `isDynamic: true`.

#### `BundleDto` — response shape
```json
{
  "id": "3fa85f64-...",
  "name": "Secure Onboarding",
  "description": "Prompts for onboarding rollout",
  "authorId": "3fa85f64-...",
  "authorDisplayName": "Unknown",
  "createdAt": "2025-01-01T00:00:00Z",
  "updatedAt": null,
  "isDynamic": false,
  "toolTypes": ["Copilot"],
  "tags": [{ "id": "...", "name": "Security" }],
  "artifacts": [
    {
      "id": "9c2fe5f0-...",
      "name": "Auth Prompt",
      "description": "Handles auth flows",
      "type": "Prompt",
      "toolTypes": ["Copilot"],
      "tags": [{ "id": "...", "name": "Auth" }]
    }
  ]
}
```

#### `GET /api/bundles/{id}/download` and `POST /api/bundles/download`

Both return a **ZIP archive** where each artifact is a `{PromptName}.md` file:

```markdown
# Prompt Name

Description text

---

Full prompt content here
```

```
Content-Type: application/zip
Content-Disposition: attachment; filename="bundle-{id}.zip"
```

The `POST /api/bundles/download` variant accepts a body of arbitrary artifact IDs (no saved bundle required):
```json
{ "artifactIds": ["9c2fe5f0-...", "4c6c0f95-..."] }
```

---

### Search — `/api/search`

A single endpoint that automatically selects the best search strategy based on query complexity.

| Method | Route | Description |
|---|---|---|
| `GET` | `/api/search?q={query}` | Hybrid search across prompts and bundles |

#### `GET /api/search` — query parameter

| Parameter | Type | Required | Description |
|---|---|---|---|
| `q` | `string` | **Yes** | Keyword or descriptive sentence to search for. |

**Search mode selection:**

| Condition | Mode | Backend |
|---|---|---|
| ≤3 words **and** ≤30 chars | `simple` | EF Core `.Contains()` on name, description and tags |
| >3 words **or** >30 chars | `ai` | GPT-4o semantic selection, falls back to simple on failure |

```
GET /api/search?q=UI                  → simple (1 word)
GET /api/search?q=React+hooks         → simple (2 words)
GET /api/search?q=I+want+a+prompt+to+create+UI+components  → ai
```

#### `SearchResult` — response shape
```json
{
  "prompts": [ /* PromptDto[] */ ],
  "bundles":  [ /* BundleDto[] */ ],
  "searchMode": "simple"
}
```

> `searchMode` is `"simple"` or `"ai"` — useful for the UI to show a badge or disclaimer.

---

### Download — `/api/download`

Multi-type ZIP download. The user selects any mix of individual prompts and bundles from the UI, sends their IDs and types, and receives a single ZIP.

| Method | Route | Description |
|---|---|---|
| `POST` | `/api/download` | Download a ZIP of selected prompts and/or bundles |

#### `POST /api/download` — request body
```json
{
  "items": [
    { "id": "9c2fe5f0-...", "type": 1 },
    { "id": "4c6c0f95-...", "type": 2 }
  ]
}
```

| `type` value | Meaning |
|---|---|
| `1` | Prompt — packed as `prompts/{name}.md` |
| `2` | Bundle — artifacts packed as `bundles/{bundle-name}/{artifact-name}.md` |

**ZIP structure example:**
```
download.zip
├── prompts/
│   ├── Marketing Prompt.md
│   └── UI Hooks.md
└── bundles/
    └── Secure Onboarding/
        ├── Auth Prompt.md
        └── API Design.md
```

Each `.md` file follows the format:
```markdown
# Prompt Name

Description text

---

Full prompt content here
```

```
Content-Type: application/zip
Content-Disposition: attachment; filename="download.zip"
```

---

### Tags — `/api/tags`

All tag endpoints require authentication.

| Method | Route | Description |
|---|---|---|
| `GET` | `/api/tags` | Returns all tags (alphabetical) |
| `POST` | `/api/tags` | Create a new tag |
| `PUT` | `/api/tags/{id}` | Rename an existing tag |
| `DELETE` | `/api/tags/{id}` | Delete a tag (blocked if used by prompts) |

#### `POST /api/tags` — request body
```json
{ "name": "Marketing" }
```

---

## Data Model

```
PromptEntity
├── Id (Guid, PK)
├── Name (nvarchar 200)
├── Description (nvarchar 1000)
├── Content (nvarchar max)
├── AuthorId (Guid)
├── IsPublic (bit)
├── Type (nvarchar 50)       ← stored as string: Prompt | Agent | Instruction | Skill
├── ToolTypes (nvarchar max) ← JSON array of strings: ["Copilot", "Claude"]
├── CreatedAt (datetime2)
├── UpdatedAt (datetime2, nullable)
├── PromptTags → PromptTagEntity (join)
└── Likes → PromptLikeEntity

PromptTagEntity
├── PromptId (FK → Prompt)
└── TagId (FK → Tag)

TagEntity
├── Id (Guid, PK)
└── Name (nvarchar)

PromptLikeEntity
├── PromptId (FK → Prompt)
├── UserId (Guid)
└── CreatedAt (datetime2)
```

> **Composite key** on `PromptLikeEntity (PromptId, UserId)` enforces the one-like-per-user rule at the database level.

```
BundleEntity
├── Id (Guid, PK)
├── Name (nvarchar 200, nullable)
├── Description (nvarchar 1000, nullable)
├── AuthorId (Guid)
├── IsDynamic (bit)         ← true = AI-generated, false = manually curated
├── ToolTypes (nvarchar max) ← JSON array of strings: ["Copilot", "Claude"]
├── CreatedAt (datetime2)
├── UpdatedAt (datetime2, nullable)
├── BundleArtifacts → BundleArtifactEntity (join → Prompt)
└── BundleTags → BundleTagEntity (join → Tag)

BundleArtifactEntity
├── BundleId (FK → Bundle) ← composite PK
└── PromptId (FK → Prompt) ← composite PK

BundleTagEntity
├── BundleId (FK → Bundle) ← composite PK
└── TagId (FK → Tag)     ← composite PK
```

Database schema: `VAIMDB`  
Migration history table: `__VAIMMigrationHistory`

---

## Configuration

### `appsettings.json` — base (all environments)
```json
{
  "AllowedHosts": "*",
  "Cors": {
    "AllowedOrigins": []
  }
}
```

### `appsettings.Development.json` — local overrides
```json
{
  "ConnectionStrings": {
    "DatabaseConnection": "<SQL Server connection string>"
  },
  "OpenAI": {
    "Endpoint": "<Azure OpenAI endpoint>",
    "ApiKey": "<Azure OpenAI key>",
    "Deployment": "gpt-4o"
  },
  "Veracity": {
    "ClientId": "<AAD B2C client id>",
    "ClientSecret": "<AAD B2C client secret>",
    "Tenant": "dnvglb2cprod.onmicrosoft.com",
    "TenantId": "<tenant guid>",
    "Instance": "https://login.veracity.com/",
    "RedirectUri": "http://localhost:5173"
  },
  "Cors": {
    "AllowedOrigins": [ "http://localhost:5173" ]
  }
}
```

> ⚠️ Never commit `appsettings.Development.json` with real secrets. Use **User Secrets** or **Azure Key Vault** in production.

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (local or Azure SQL)
- Azure OpenAI resource with a GPT-4o deployment
- Veracity application registration (ClientId + ClientSecret)

### Run locally

```powershell
# 1. Restore dependencies
dotnet restore

# 2. Apply database migrations
dotnet ef database update --project src\Marketplace --startup-project src\VAIM

# 3. Run the API (opens Swagger at https://localhost:7012/swagger)
dotnet run --project src\VAIM
```

Swagger UI is available at:
- **https://localhost:7012/swagger** (https profile)
- **http://localhost:5084/swagger** (http profile)

---

## Database Migrations

Migrations are managed in the `Marketplace` project.

```powershell
# Add a new migration
dotnet ef migrations add <MigrationName> --project src\Marketplace --startup-project src\VAIM

# Apply migrations
dotnet ef database update --project src\Marketplace --startup-project src\VAIM

# Revert last migration
dotnet ef migrations remove --project src\Marketplace --startup-project src\VAIM
```

---

## AI Features

### Prompt Parsing

`POST /api/prompts/create/markdown` sends the user's markdown to Azure OpenAI and parses the response into a structured prompt.

```
User markdown
    │
    ▼
PromptParserPromptBuilder   ← builds SystemMessage + UserMessage
    │
    ▼
AzurePromptParserClient     ← calls GPT-4o, deserialises JSON response
    │
    ▼
ParsedPromptDto
├── Title
├── Description
├── Content
├── Tags[]
│   ├── Name
│   └── NewTag (bool) ← true = create new tag, false = match existing
├── Category (optional)
└── Model (optional)
    │
    ▼
ResolveTags()               ← matches/creates TagEntity records
    │
    ▼
PromptEntity saved to DB
```

### Bundle Generation

`POST /api/bundles/generate` sends the user's description to Azure OpenAI which selects relevant prompts from the database and assembles a dynamic bundle.

```
User description
    │
    ▼
BundleGeneratorPromptBuilder  ← builds prompt with available public prompts as context
    │
    ▼
AzureBundleGeneratorClient    ← calls GPT-4o, deserialises JSON response
    │
    ▼
ParsedBundleDto
├── Name
├── Description
└── SelectedPromptIds[]
    │
    ▼
BundleEntity saved to DB with IsDynamic = true
```

### Hybrid Search

`GET /api/search?q=...` automatically routes to the appropriate backend strategy.

```
User query
    │
    ▼
SearchService.SearchAsync()
    │
    ├── IsComplexQuery? (≤4 words AND ≤30 chars) ───► SimpleSearchAsync()
    │                                                   │
    └── Complex query ────────────────────► AiSearchAsync()
                                                        │
                                                 SearchPromptBuilder
                                                        │
                                                 AzureAiSearchClient
                                                        │
                                                 GPT-4o selects IDs
                                                        │
                                          Fetch full entities from DB
                                                        │
                                          (fallback to simple on failure)
```

**AI search context sent to GPT-4o:**
- Up to 100 most recent public prompt summaries (id, name, description)
- Up to 100 most recent bundle summaries (id, name, description)

**Response from GPT-4o:**
```json
{ "promptIds": ["..."], "bundleIds": ["..."] }
```

---

## Error Handling

All exceptions are handled centrally by `GlobalExceptionHandler` (`IExceptionHandler`).  
Controllers contain **no try/catch** — exceptions propagate and are mapped to [RFC 7807 ProblemDetails](https://datatracker.ietf.org/doc/html/rfc7807).

| Exception | HTTP Status | Logged as |
|---|---|---|
| `EntityNotFoundException` | `404 Not Found` | Warning |
| `ConflictException` | `409 Conflict` | Warning |
| `InvalidOperationException` | `400 Bad Request` | Warning |
| Any other | `500 Internal Server Error` | **Error** (full stack trace) |

**500 responses never expose internal details** — the client receives:
```json
{
  "status": 500,
  "title": "Internal Server Error",
  "detail": "An unexpected error occurred. Please try again later."
}
```
