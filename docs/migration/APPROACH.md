# How We Approached This Migration — Complete Walkthrough

> **Audience:** Developers joining mid-project + architects reviewing the methodology.  
> **How to read this doc:** Every section opens with a **TL;DR** (one sentence). If you are in a hurry, read only the TL;DR lines. The full narrative below each TL;DR explains the reasoning and shows exactly how each file in `.github/` and `docs/migration/` was used.

---

## The Big Picture

Before any code was written, we built a structured knowledge system in two layers:

- **`.github/` layer** — AI guardrails and a reusable migration playbook that kept every Copilot output consistent across sessions
- **`docs/migration/` layer** — four sequential documents that took us from "understand the legacy system" to "verified running code", each document feeding the next

The full chain looks like this:

```mermaid
flowchart LR
  A[".github/copilot-instructions.md\nCoding rules & conventions"] --> B
  B[".github/skills/SKILL.md\nMigration playbook"] --> C
  C["docs/migration/00-inventory.md\nWhat exists in the codebase"] --> D
  D["docs/migration/01-as-is-architecture.md\nHow it is wired together today"] --> E
  E["docs/migration/02-domain-decomposition.md\nHow to break it into services"] --> F
  F["docs/migration/03-to-be-architecture.md\nWhat the target looks like"] --> G
  G["docs/migration/04-requirements.md\nVerifiable requirement IDs per endpoint"] --> H
  H["src/ - .NET 8 microservices\nGenerated code stamped with requirement IDs"]

  style A fill:#f0f4ff,stroke:#4a90e2
  style B fill:#f0f4ff,stroke:#4a90e2
  style C fill:#fff8e1,stroke:#f9a825
  style D fill:#fff8e1,stroke:#f9a825
  style E fill:#fff8e1,stroke:#f9a825
  style F fill:#fff8e1,stroke:#f9a825
  style G fill:#fff8e1,stroke:#f9a825
  style H fill:#e8f5e9,stroke:#2e7d32
```

**Blue = AI guardrails set up before any document was written.**  
**Yellow = Analysis + planning documents written sequentially.**  
**Green = Implementation generated from the planning documents.**

---

## Section 1 — Teaching the AI the Rules First

> **TL;DR:** Everything Copilot generated in this project was constrained by `.github/copilot-instructions.md` — created before any code, it acts as a persistent spec that survives context window resets.

### The problem with out-of-the-box Copilot on a migration

Without explicit instructions, an AI assistant on a migration project will:
- Reach for `ControllerBase` because that is what most .NET training data contains
- Use `AutoMapper` because it is the historical default
- Write synchronous EF queries because they are simpler to generate
- Store JWT tokens in `localStorage` because examples do it that way

Every one of these would be the *wrong* choice for our target architecture. We needed Copilot to know our decisions *before* the first prompt — not through repeated correction.

### What `.github/copilot-instructions.md` contains

The file is structured in five blocks:

**1. What this project is** — One paragraph framing the migration: ASP.NET MVC 5 / .NET 4.7 IIS monolith → .NET 8 microservices + Angular 17+ MFEs. This context is injected into every Copilot session automatically by VS Code.

**2. Stack mapping table** — Side-by-side: legacy concept → modern equivalent. Examples:

| Legacy | Modern (our choice) |
|---|---|
| `Controller` returning `View()` | `FastEndpoints.Endpoint<TReq,TRes>` — one class per route |
| `AutoMapper` | `Mapster` — faster, no profile classes |
| `AppDbContext` (shared) | Per-service `DbContext` — one per microservice |
| `Web.config` | `appsettings.json` + environment variable overrides |
| `Forms Authentication` | JWT Bearer + HttpOnly refresh token cookie |
| `NLog` flat file | `Serilog` structured JSON → Seq (dev) / App Insights (prod) |

**3. Non-negotiable rules (10 DOs + 10 DON'Ts)** — Examples of hard constraints Copilot must never violate:
- ✅ One `Endpoint<TReq,TRes>` class per HTTP route. No exceptions.
- ✅ All EF queries must be `async`. Use `.ToListAsync()`, `.FirstOrDefaultAsync()`, never their sync versions.
- ✅ JWT must be stored in Angular memory only, never `localStorage` or `sessionStorage`.
- ❌ Never use `ControllerBase`, `ApiController`, or `[Route]` attributes. FastEndpoints only.
- ❌ Never introduce lazy loading. All navigation properties must be loaded via explicit `.Include()`.
- ❌ Never register AutoFac — use built-in .NET Core DI only.

**4. Domain → microservice routing table** — Maps every legacy controller to the service that owns it:

| Microservice | Owns | Legacy Controllers |
|---|---|---|
| CatalogService | Products, Categories, Subcategories | ProductController, CategoryController, SubcategoryController, Home (catalog actions) |
| CartService | Carts, CartLines | CartController |
| OrderService | Orders, OrderLines | OrderController, OrderAdminController |
| IdentityService | Users, Roles, Identity tables | AccountController, AccountAdminController, RoleAdminController |
| PaymentService | Payment records, DotPay adapter | PaymentController, BasePaymentController |
| SettingsService | App settings | SettingsAdminController |

**5. Per-task workflow** — An ordered checklist Copilot follows for every implementation task: models → repository interface → repository implementation → service interface → service implementation → endpoints → validators → `Program.cs` DI wiring → `appsettings.json` → Dockerfile.

### Why this file lives in `.github/`

VS Code Copilot automatically injects `.github/copilot-instructions.md` into the system context of every chat session in this repository. Unlike a regular Markdown file you have to attach manually, it is always present — even when the conversation history is cleared. This is the mechanism that makes the guardrails persistent.

---

## Section 2 — The Migration Playbook (SKILL.md + Reference Files)

> **TL;DR:** The skill files gave Copilot institutional knowledge about .NET 4.7→.NET 8 migrations — strategy, patterns, pitfalls — so we did not have to re-explain the approach every session.

### What is a "Copilot Skill"?

A skill is a self-contained knowledge package placed in `.github/skills/<skill-name>/`. It consists of:
- A `SKILL.md` — the strategy and execution guide
- Reference files — deep pattern libraries for specific topics
- Assets — machine-readable and template files

Skills can be referenced by name in a prompt (`@dotnet-migration`) or Copilot discovers them automatically through the instructions file. They are designed to be *reusable across projects* — the same skill could be applied to any .NET 4.7 → .NET 8 migration.

### `.github/skills/dotnet-migration-skill/SKILL.md`

The master strategy document. Key sections:

**Quick Assessment Checklist** — Ten questions to ask before starting any migration:
1. How many controllers and actions exist? (Drives effort estimate)
2. Is there a shared `DbContext`? (Determines decomposition complexity)
3. What does `Global.asax Application_Start` do? (Maps to `Program.cs`)
4. Which `Web.config` keys need migration? (Maps to `appsettings.json` sections)
5. How much `ViewBag` / `TempData` is used? (Measures Razor coupling)
6. What authentication mechanism is in use? (Forms Auth → JWT complexity)
7. What NuGet packages are direct dependencies? (Compatibility risk)

**Migration Strategy — Strangler Fig with three phases:**

```mermaid
flowchart LR
  subgraph Crawl["🐛 Crawl Phase\n(Prove the pattern)"]
    C1[One service live\nCatalogService first\nRead-heavy, low risk]
  end
  subgraph Walk["🚶 Walk Phase\n(Migrate domain by domain)"]
    W1[Cart + Order + Payment\nCore business flows\nAuth last]
  end
  subgraph Run["🏃 Run Phase\n(Decommission legacy)"]
    R1[All traffic through\nnew stack\nLegacy turned off]
  end
  Crawl --> Walk --> Run
```

- **Crawl** — one service end-to-end, proves all patterns work (Ocelot → FastEndpoints → EF Core → per-service DB). CatalogService was chosen because it is read-heavy, has no auth complexity, and is the highest-traffic domain.
- **Walk** — migrate domain by domain with the legacy app still serving traffic. Each new service is added to the Ocelot gateway; traffic is cut over route by route.
- **Run** — all traffic through the new stack. Legacy application decommissioned.

**Key Decision Points table** — 8 technology decisions with *why we chose this over the alternative*:

| Decision | Chosen | Alternative Considered | Why |
|---|---|---|---|
| API framework | FastEndpoints (REPR pattern) | Minimal APIs or MVC | One class per route enforces single responsibility; scales to 80+ endpoints without becoming a mega-controller |
| Frontend architecture | Angular MFEs via Module Federation | SPA monolith | Each domain team can deploy independently; no full-app rebuild for a single domain change |
| API Gateway | Ocelot | YARP, NGINX, Azure APIM | Native .NET, `ocelot.json` is readable JSON, no separate infrastructure dependency in development |
| Auth tokens | JWT in memory + HttpOnly cookie refresh | JWT in localStorage | Eliminates XSS token theft; refresh cookie is httpOnly so inaccessible to JavaScript |
| ORM | EF Core 8 with explicit `.Include()` | Dapper or lazy loading EF | Type safety + migrations; explicit includes make N+1 queries visible at code review |

**Common Pitfalls section** — documented traps to avoid:
- N+1 queries: calling `GetByIdAsync` inside a loop instead of a join
- Fat controllers: migrating one MVC action as one FastEndpoints class vs. migrating a controller as one class (the wrong approach)
- Shared DbContext: new services talking to the same database via a shared EF context — defeats the point of microservices
- CORS at service level: CORS should be configured at the gateway only
- Module Federation version mismatch: Angular version in Shell must match Angular version in every MFE

### Reference Files — Deep Pattern Libraries

Four files in `.github/skills/dotnet-migration-skill/references/` that Copilot pulled from during code generation:

**[ARCHITECTURE.md](../.github/skills/dotnet-migration-skill/references/ARCHITECTURE.md)** — Full system architecture diagram, Strangler Fig stages, inter-service communication rules (REST via gateway for sync; Azure Service Bus / RabbitMQ for async cross-domain events — services never call each other directly), data decomposition stages (Phase 1: shared DB → Phase 2: per-service DBs), security architecture (JWT flow, refresh token rotation).

**[BACKEND.md](../.github/skills/dotnet-migration-skill/references/BACKEND.md)** — The canonical microservice folder structure that every service must follow, full `Program.cs` wiring example, old MVC vs FastEndpoints REPR comparison, EF Core differences from EF6 (no lazy loading, `ExecuteUpdateAsync` for bulk updates, migration CLI commands).

**[FRONTEND.md](../.github/skills/dotnet-migration-skill/references/FRONTEND.md)** — Angular MFE project structure, `webpack.config.js` for both remote (exposes modules) and shell (loads remotes), `shared` singleton config for Angular + Bootstrap, JWT auth interceptor (in-memory only), Razor-to-Angular component mapping table.

**[INFRASTRUCTURE.md](../.github/skills/dotnet-migration-skill/references/INFRASTRUCTURE.md)** — Ocelot setup end-to-end, full 9-step JWT auth flow, Docker multi-stage build pattern, `docker-compose.yml` template, per-service CI/CD GitHub Actions trigger (only triggers when that service's folder changes), Serilog → App Insights observability setup.

### Assets — Machine-Readable Crosswalk

**[stack-mapping.csv](../.github/skills/dotnet-migration-skill/assets/stack-mapping.csv)** — 30-row CSV mapping every legacy concept to its modern equivalent. Used as input when Copilot needs to translate a legacy pattern it finds in the codebase.

**[migration-checklist-template.md](../.github/skills/dotnet-migration-skill/assets/migration-checklist-template.md)** — Reusable per-module checklist with 17 backend checkboxes (project created → FastEndpoints installed → Endpoints folder → one class per action → DTOs → validators → service layer → repository → DbContext → migrations → appsettings → unit tests → integration tests → Dockerfile → CI/CD → Ocelot route added) and 10 frontend checkboxes. Used to track completion of each domain, not just "does it compile".

---

## Section 3 — Understand Before You Move: The Inventory

> **TL;DR:** No legacy action is left unmapped. `00-inventory.md` catalogues all 15 controllers and ~80 actions before a single line of new code is written.

### Why an inventory document?

Starting a migration without knowing exactly what you are migrating leads to:
- Missing endpoints that are called by the frontend but were "forgotten"
- Incorrect effort estimates
- Wrong service boundaries (you can't decompose what you haven't fully seen)

### What `00-inventory.md` contains

**Controller + Action table** — Every MVC action across all 15 controllers documented with: HTTP method, route, return type, `[Authorize]` status, roles required. Example excerpt:

| Controller | Action | Method | Route | Auth | Roles |
|---|---|---|---|---|---|
| ProductController | `Index` | GET | `/Product` | No | — |
| ProductController | `Details` | GET | `/Product/Details/{id}` | No | — |
| ProductAdminController | `Create` | POST | `/Admin/Product/Create` | Yes | Administrators |
| AccountController | `Register` | GET/POST | `/Account/Register` | No | — |

**Domain entity inventory** — All 9 domain entities (`Product`, `Category`, `Subcategory`, `Cart`, `CartLine`, `Order`, `Address`, `Settings`, Identity tables) with their properties and FK relationships — sourced directly from the EF6 `AppDbContext` configuration files.

**NuGet package inventory** — All packages across the 4 legacy projects (`E-Shop-Engine.Domain`, `.Services`, `.Website`, `.UnitTests`) with version numbers and migration path (keep / replace / drop).

**How the inventory feeds the next documents:** The action count per controller became the input for the domain decomposition service sizing. The auth requirements per action became requirement IDs in `04-requirements.md`. The entity list became the domain entities in each service's `Domain/Entities/` folder.

```mermaid
flowchart TD
  INV["00-inventory.md\nController + Action tables\nEntity list\nPackage list"]
  INV --> DEC["Informs 02-domain-decomposition.md\nController groups → service boundaries"]
  INV --> REQ["Informs 04-requirements.md\nEach action → a REQ ID (e.g. CAT-013)"]
  INV --> IMP["Informs src/ implementation\nDomain entities copied and modernised\nPackages replaced per stack-mapping.csv"]
```

---

## Section 4 — Formalising "What Is": The AS-IS Architecture

> **TL;DR:** Pain points documented in `01-as-is-architecture.md` map *directly* to technology decisions in `03-to-be-architecture.md` — each decision is a direct response to a documented problem.

### What `01-as-is-architecture.md` documents

**Technology stack table** — Exact versions of everything running in production: ASP.NET MVC 5 / .NET 4.7, IIS, EF6 Code First, SQL Server, ASP.NET Identity 2, AutoFac 4.x, NLog 4.5, AutoMapper 7.0, jQuery 3.3.1 + Bootstrap 4.1.3, Razor Views, DotPay payment gateway.

**High-level architecture diagram** — Shows the full IIS request pipeline: `Client → IIS → Global.asax → App_Start configs (AutoFac, RouteConfig, BundleConfig, FilterConfig, AutoMapper) → Controllers → Services/Repositories → Single AppDbContext → SQL Server`.

**Pain points section** — The core problems that justify the migration cost:

| Pain Point | Documented In AS-IS | Addressed By |
|---|---|---|
| Single shared `AppDbContext` — each controller touches every table | Tight coupling, every deploy risks unrelated regressions | Per-service `DbContext` in TO-BE; each service owns its tables only |
| Fat controllers — 16 actions in `AccountController`, 9 in `ProductAdminController` | Hard to test, hard to reason about | FastEndpoints REPR: one class = one route = one concern |
| Synchronous EF calls — `db.Products.FirstOrDefault()` throughout | Threads block under load; limits scalability | `async`-only EF Core rule in copilot-instructions.md |
| `Global.asax Application_Start` bootstrap chain | Fragile ordering, slow startup, hard to unit-test startup code | `Program.cs` minimal host model |
| AutoFac as IoC container | Additional package dependency, unfamiliar to new team members | Built-in .NET Core DI (zero extra packages) |
| BundleConfig.cs for JS/CSS | Webpack has superseded this; poor dev experience | Angular CLI + Webpack 5 |
| Forms Authentication | Cannot be used from mobile/SPA clients; CSRF complexity | JWT Bearer + HttpOnly cookie refresh |
| NLog → flat log files | No structured search; correlating requests across controllers is manual | Serilog structured JSON → Seq (dev) / App Insights (prod) |

**Request flow analysis** — Documents the full synchronous call stack for a typical product page: `BrowseController.Index() → ProductRepository.GetAll() → AppDbContext.Products.Include(c).Include(s).ToList()` — this synchronous, single-DbContext pattern is what we replace with an async, per-service DbContext in the new stack.

---

## Section 5 — Breaking the Monolith: Domain Decomposition

> **TL;DR:** Each new service owns its data exclusively. `02-domain-decomposition.md` documents exactly which tables go to which service and how cross-domain dependencies are resolved.

### How we decomposed the monolith

The decomposition follows **bounded context** principles from Domain-Driven Design: group controllers by the domain entity they primarily operate on, then assign database table ownership accordingly.

```mermaid
flowchart TD
  MONO["Legacy Monolith\nSingle AppDbContext\nAll 15 controllers\nAll 9 entity tables"]
  
  MONO --> CAT["CatalogService\nOwns: Products, Categories, Subcategories\nDerived from: ProductController, CategoryController,\nSubcategoryController, Home(catalog actions),\n+ Admin variants"]
  MONO --> CART["CartService\nOwns: Carts, CartLines\nDerived from: CartController"]
  MONO --> ORD["OrderService\nOwns: Orders, OrderLines, OrderAddresses\nDerived from: OrderController, OrderAdminController"]
  MONO --> IDN["IdentityService\nOwns: AspNetUsers, Roles, UserAddresses\nDerived from: AccountController, AccountAdminController,\nRoleAdminController\n⚠️ Migrated LAST — highest risk"]
  MONO --> PAY["PaymentService\nOwns: PaymentRecords\nDerived from: PaymentController, BasePaymentController"]
  MONO --> SET["SettingsService\nOwns: Settings\nDerived from: SettingsAdminController"]
```

### Key decomposition decisions documented in `02-domain-decomposition.md`

**Why CartLine stores denormalised product data:** A `CartLine` in the new CartService stores `ProductName`, `CatalogNumber`, and `UnitPrice` at the time of adding — not a foreign key pointing at CatalogService's `Products` table. This is intentional: it preserves the price the customer saw when they added the item (not the current price if it has changed since), and it makes CartService independently deployable (no runtime dependency on CatalogService for every get-cart request).

**The shared `Addresses` table split:** The legacy system has one `Addresses` table shared between shipping addresses (on orders) and user profile addresses (on accounts). In the new system this is split: shipping addresses are flattened into `Order` columns in OrderService; profile addresses are columns on `AppUser` in IdentityService. No FK relationship crosses service boundaries.

**Why IdentityService is migrated last:**
- It owns all authentication — any failure breaks every other service
- ASP.NET Identity 2 → ASP.NET Core Identity schema migration is complex (breaking changes in Identity table structure)
- During the transition period, the legacy `AccountController` continues handling auth; new services accept the same JWT format via a compatibility shim
- This is the **highest-risk, highest-impact** service — it is migrated only after all other services are proved stable

**Cross-domain communication rules:**
- Services never call each other directly (no `HttpClient` pointing from OrderService to CatalogService)
- Synchronous reads that need data from another domain go via the Ocelot gateway (client-orchestrated)
- Cross-domain state changes use async events (e.g. `payment.completed` event published by PaymentService → consumed by OrderService to update order status)

---

## Section 6 — Designing "What Will Be": The TO-BE Architecture

> **TL;DR:** `03-to-be-architecture.md` is the single source of truth for all technology choices — every technology in `src/` was approved here before the first file was created.

### What `03-to-be-architecture.md` contains

**System overview narrative** — The full migration story in one paragraph: Razor+jQuery → Angular 17+ Shell + 6 MFEs via Module Federation; MVC monolith → 6 FastEndpoints microservices (.NET 8); single `AppDbContext` → 6 per-service EF Core 8 DbContexts; RouteConfig → Ocelot Gateway; ASP.NET Identity 2 Forms Auth → JWT Bearer + HttpOnly cookie refresh; NLog flat file → Serilog structured JSON → Seq (dev) / App Insights (prod).

**Technology Decision Table (20 decisions with rationale)** — Key examples:

| Technology | Chosen | Version | Why This vs. Alternative |
|---|---|---|---|
| API endpoint framework | FastEndpoints | 5.x | REPR pattern forces one class per route; no fat controller trap; built-in FluentValidation and response caching |
| ORM | EF Core | 8.x | Type safety + `dotnet ef migrations`; EF Core 8 bulk operations avoid loading entities for updates |
| Mapping | Mapster | 7.x | Faster than AutoMapper; no profile classes; inline mapping with `Adapt<T>()` |
| Logging | Serilog | 8.x | Structured JSON; enrichers (ServiceName, CorrelationId); pluggable sinks |
| Validation | FluentValidation | 11.x | Native FastEndpoints integration; testable validators; better error messages than DataAnnotations |
| Testing | xUnit + NSubstitute | latest | NSubstitute is simpler than Moq for pure interface mocking; xUnit is the .NET 8 default |
| Integration testing | TestContainers | latest | Spins up real SQL Server in Docker for integration tests; no in-memory EF compromise |
| Frontend testing | Playwright | latest | Cross-browser E2E; much better DX than Selenium |

**Full system architecture diagram** — The canonical diagram in `03-to-be-architecture.md` (reproduced here for reference) shows the complete target topology:

```
Browser
  └─► Angular Shell (port 4200)
        ├── Catalog MFE (4201)
        ├── Cart MFE (4202)
        ├── Order MFE (4203)
        ├── Identity MFE (4204)
        ├── Payment MFE (4205)
        └── Settings MFE (4206)
              │
              ▼ (all calls through gateway)
       Ocelot API Gateway (port 5000)
       [JWT validation, rate limiter, CORS]
              │
    ┌─────────┼──────────────────────────┐
    ▼         ▼          ▼               ▼
CatalogSvc  CartSvc  OrderSvc    IdentitySvc  PaymentSvc  SettingsSvc
  :5001      :5002    :5003         :5004        :5005       :5006
  [EF Core] [EF Core] [EF Core]  [Identity]   [EF Core]   [EF Core]
    │          │        │            │            │           │
  CatalogDb CartDb  OrderDb    IdentityDb    PaymentDb  SettingsDb
              │
         Message Broker
    (payment.completed → OrderSvc)
    (order.created → PaymentSvc)
```

**Port allocation** — Fixed ports documented here and used consistently across `ocelot.json`, `docker-compose.yml`, and every service's `appsettings.json`:

| Service | Internal Port | Exposed Dev Port |
|---|---|---|
| Ocelot API Gateway | 8080 | 5000 |
| CatalogService | 8080 | 5001 |
| CartService | 8080 | 5002 |
| OrderService | 8080 | 5003 |
| IdentityService | 8080 | 5004 |
| PaymentService | 8080 | 5005 |
| SettingsService | 8080 | 5006 |
| Seq (dev) | 80 | 5341 |

### How the TO-BE doc was used during implementation

Every FastEndpoints class, every `appsettings.json` section, every `Dockerfile`, and the entire `docker-compose.yml` was generated against the technology choices in this document. When Copilot generated code, `copilot-instructions.md` said "use FastEndpoints" and `03-to-be-architecture.md` provided the exact package version and pattern to use.

---

## Section 7 — Making It Verifiable: Formal Requirements

> **TL;DR:** Every endpoint has a requirement ID (e.g. `// CAT-013`) stamped as a comment, traceable back to a specific legacy MVC action in `00-inventory.md`.

### What `04-requirements.md` contains

**Scope declaration** — Explicit in-scope and out-of-scope list. Key out-of-scope items: business logic changes, UI redesign beyond Bootstrap 4→5 parity, any new features. The migration is a technical lift — feature parity, not feature expansion.

**Assumptions** — 10 explicit assumptions the team agreed on before writing any code. Critical ones:
- The legacy application stays in production throughout the migration (no big-bang cutover)
- Same SQL Server in the crawl phase — separate DBs per service in walk/run phase
- Feature freeze enforced during migration (no new features added to legacy while migration is in progress)

**Functional Requirement IDs per service** — Each action from `00-inventory.md` becomes a numbered requirement:

| Req ID | Summary | Legacy Source | HTTP Route |
|---|---|---|---|
| CAT-001 | List all products paginated | `ProductController.Index` | `GET /api/catalog/products` |
| CAT-003 | Search products by term | `HomeController.Search` | `GET /api/catalog/products/search` |
| CAT-013 | Create product (admin) | `ProductAdminController.Create POST` | `POST /api/catalog/admin/products` |
| CAT-015 | Delete product (admin) | `ProductAdminController.Delete POST` | `DELETE /api/catalog/admin/products/{id}` |
| CART-002 | Add item to cart | `CartController.AddToCart` | `POST /api/cart/items` |
| ORD-003 | Place a new order | `OrderController.Create POST` | `POST /api/orders` |
| IDN-001 | Register new user | `AccountController.Register POST` | `POST /api/identity/register` |
| IDN-002 | Login + receive JWT | `AccountController.Login POST` | `POST /api/identity/login` |
| PAY-001 | Initiate payment | `PaymentController.Payment` | `POST /api/payment/initiate` |
| PAY-002 | DotPay callback (URLC) | `PaymentController.Confirmation` | `POST /api/payment/callback` |
| SET-001 | View public store settings | `HomeController.Index` (settings read) | `GET /api/settings` |

**Totals:** 25 catalog + 5 cart + 8 order + 18 identity + 5 payment + 5 settings = **66 requirement IDs** covering every legacy action.

**Non-Functional Requirements** — Quantified targets derived from the pain points in `01-as-is-architecture.md`:
- `PERF-001`: p95 read latency < 200ms at 100 RPS per service
- `PERF-002`: p95 write latency < 500ms at 50 RPS per service
- `PERF-003`: Zero synchronous EF calls — all must be `async`/`await`
- `SEC-001`: JWT signing key minimum 32 bytes, injected via environment variable, never in `appsettings.json`
- `OBS-001`: Every request logged with `ServiceName`, `CorrelationId`, and duration by Serilog

### How requirement IDs are stamped in code

Every `Endpoint` class in `src/` has its requirement ID as a comment on the class declaration:

```csharp
// CAT-013: Create product (admin)
public class CreateProductEndpoint(IProductService productService)
    : Endpoint<CreateProductRequest, ProductAdminResponse>
{
    public override void Configure()
    {
        Post("/api/catalog/admin/products");
        Roles("Administrators", "Staff");
```

This creates a closed traceability loop: `00-inventory.md` action → requirement ID in `04-requirements.md` → comment in `.cs` file. Any developer can search `CAT-013` across the codebase and find both the spec and the implementation.

---

## Section 8 — Implementation: Copilot Executing Against the Spec

> **TL;DR:** CatalogService is the complete reference implementation. Every other service follows the same folder structure and pattern — only the domain entities and endpoint routes change.

### Implementation order and rationale

```mermaid
flowchart LR
  CAT["1. CatalogService\n✅ Complete\n25 endpoints\nProves the pattern\nLowest risk"] 
  --> CART["2. CartService\n✅ Complete\n5 endpoints\nNo auth complexity"]
  --> ORD["3. OrderService\n✅ Complete\n8 endpoints\nIntro user auth claims"]
  --> PAY["4. PaymentService\n✅ Complete\n5 endpoints\nCallback webhook pattern"]
  --> SET["5. SettingsService\n✅ Complete\n5 endpoints\nFile upload pattern"]
  --> IDN["6. IdentityService\n✅ Complete\n18 endpoints\nASP.NET Core Identity\nMigrated last"]
  --> GW["7. ApiGateway\n✅ Complete\nOcelot routes all 6 services"]
  --> DC["8. docker-compose.yml\n✅ Complete\nFull local stack"]
```

**Why CatalogService first** — It is read-heavy (most endpoints are `GET`, anonymous), has no auth token complexity, no cross-domain dependencies, and covers the most requirement IDs (25). Getting CatalogService right means we have a working template for everything that follows.

**Why IdentityService last** — It owns auth. If it is broken, nothing else works. It also has the most complex migration (ASP.NET Identity 2 → ASP.NET Core Identity schema changes) and the most endpoints (18). All other services were built against a fixed JWT contract so that IdentityService can be introduced without changing any other service code.

### The canonical service folder structure

Every service follows this layout (CatalogService is the reference):

```
<ServiceName>/
├── <ServiceName>.csproj         # FastEndpoints, EF Core, Mapster, Serilog, JWT
├── Program.cs                   # All DI wiring, middleware pipeline, auto-migrate
├── appsettings.json             # ConnectionStrings, Jwt, Seq, Cors config keys
├── appsettings.Development.json # Debug log levels
├── Dockerfile                   # Multi-stage build: sdk:8.0 → aspnet:8.0
├── Domain/
│   └── Entities/                # Clean .NET 8 classes — no virtual nav props
├── Infrastructure/
│   ├── Data/
│   │   ├── <Name>DbContext.cs   # EF Core DbContext, OnModelCreating with Fluent API
│   │   ├── <Name>DbContextFactory.cs  # Design-time factory for 'dotnet ef migrations add'
│   │   └── Configurations/      # One IEntityTypeConfiguration<T> per entity
│   └── Repositories/            # Async implementations of repository interfaces
├── Application/
│   ├── Contracts/               # IRepository and IService interfaces
│   ├── Services/                # Business logic — calls IRepository, returns DTOs
│   └── Mapping/                 # Mapster TypeAdapterConfig registrations
├── Models/
│   ├── Requests/                # One request DTO per endpoint
│   └── Responses/               # One response DTO per endpoint
└── Endpoints/
    ├── <EntityName>Endpoint.cs  # Public endpoints — AllowAnonymous()
    └── Admin/
        └── <Entity>AdminEndpoints.cs  # Admin endpoints — Roles("Administrators","Staff")
```

### Program.cs wiring pattern

Every `Program.cs` follows the same sequence — order matters:

```csharp
// 1. Bootstrap logger (before everything else — catches startup failures)
Log.Logger = new LoggerConfiguration()...CreateBootstrapLogger();

// 2. UseSerilog() — replaces default ASP.NET logging
builder.Host.UseSerilog((ctx, services, cfg) => cfg
    .Enrich.WithProperty("ServiceName", "<ServiceName>")   // identifies service in Seq
    .WriteTo.Seq(ctx.Configuration["Seq:ServerUrl"]));

// 3. DbContext — SQL Server with retry on failure
builder.Services.AddDbContext<CatalogDbContext>(opts =>
    opts.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(3)));

// 4. DI registrations — repositories then services
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IProductService, ProductService>();

// 5. Mapster — register config, then ServiceMapper
var mapsterConfig = TypeAdapterConfig.GlobalSettings;
CatalogMappingConfig.Register(mapsterConfig);
builder.Services.AddSingleton(mapsterConfig);
builder.Services.AddScoped<MapsterMapper.IMapper, ServiceMapper>();

// 6. JWT Bearer auth
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opts => { /* validate issuer, audience, lifetime, signature */ });

// 7. FastEndpoints + Swagger
builder.Services.AddFastEndpoints();
builder.Services.SwaggerDocument();

// 8. Health checks — always include DB check
builder.Services.AddHealthChecks().AddDbContextCheck<CatalogDbContext>("catalog-db");

// 9. Auto-run EF migrations at startup
await db.Database.MigrateAsync();

// 10. Middleware pipeline — order is fixed
app.UseSerilogRequestLogging();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseFastEndpoints(cfg => cfg.Errors.UseProblemDetails());
app.MapHealthChecks("/health");
```

### Ocelot gateway configuration

The gateway is the only service that has CORS configured. All microservices set CORS to allow only the gateway's origin (`http://localhost:5000` / Docker hostname). The Angular frontend calls `http://localhost:5000` only — never a service directly.

`ocelot.json` (production — Docker hostnames) and `ocelot.Development.json` (localhost ports) are separate files. The correct one is loaded based on `ASPNETCORE_ENVIRONMENT`.

### docker-compose.yml structure

```
sql-server    ← SQL Server 2022, health-checked
seq           ← Serilog log aggregator (dev)
catalog-service  ←┐
cart-service     ←|  all depend_on sql-server: service_healthy
order-service    ←|  JWT_SIGNING_KEY injected from .env file
identity-service ←|
payment-service  ←|
settings-service ←┘
api-gateway    ← depends_on all 6 services
```

JWT signing key is never hardcoded — it is injected via `${JWT_SIGNING_KEY}` from a `.env` file. See [.env.example](../../src/.env.example).

---

## Section 9 — The Virtuous Loop: Spec-as-Code

> **TL;DR:** Every generated file is traceable back to a decision in `docs/migration/`. Change a requirement → find the endpoint by ID → change the code.

### The traceability chain

```mermaid
flowchart LR
  A["Legacy action\nProductAdminController.Create POST\n(00-inventory.md)"]
  --> B["Technology decision\n'Use FastEndpoints REPR'\n(03-to-be-architecture.md)"]
  --> C["Service ownership\n'Admin product ops → CatalogService'\n(02-domain-decomposition.md)"]
  --> D["Requirement ID\nCAT-013: Create product (admin)\n(04-requirements.md)"]
  --> E["Endpoint class\n// CAT-013\nCreateProductEndpoint.cs\n(src/CatalogService/Endpoints/Products/Admin/)"]
```

To trace any endpoint back to its origin: find the `// CAT-013` comment → look up `CAT-013` in `04-requirements.md` → follow the "Legacy Source" column to `00-inventory.md` → find the original MVC action.

To understand *why* that endpoint is a `FastEndpoints` class instead of a `Controller` → read `03-to-be-architecture.md` Technology Decision Table row for "API endpoint framework".

To understand *why* it is in `CatalogService` and not `OrderService` → read `02-domain-decomposition.md` service boundary table.

### What "spec-as-code" means in practice

The skill files in `.github/` + the migration docs in `docs/migration/` together form a **persistent, queryable specification** that:

1. **Survives context resets** — Copilot reads `copilot-instructions.md` on every session start; it does not need the previous conversation
2. **Is queryable** — "Which service owns CartLines?" → `02-domain-decomposition.md`. "Why Mapster not AutoMapper?" → `03-to-be-architecture.md` decision table.
3. **Is verifiable** — Count the requirement IDs in `04-requirements.md`, count the endpoint classes in `src/` — they must match
4. **Is changeable** — Update a requirement in `04-requirements.md` → find the endpoint by comment ID → change exactly that class

### What comes next

The backend scaffold is complete. The remaining work follows the same spec-as-code discipline:

| Phase | Work | Driven By |
|---|---|---|
| EF Migrations | `dotnet ef migrations add Init` per service | `CatalogDbContextFactory.cs` etc. enable this without running the app |
| Angular Shell + MFEs | 6 Angular apps with Module Federation | `FRONTEND.md` reference file in `.github/skills/` |
| CI/CD | Per-service GitHub Actions workflows | `INFRASTRUCTURE.md` reference file; triggers only on changed service folder |
| Integration Tests | TestContainers-based per service | `migration-checklist-template.md` checklist items |
| Legacy cutover | Route by route via Ocelot | Strangler Fig Walk phase in `SKILL.md` |
| IdentityService production | Dual-auth transition period | `02-domain-decomposition.md` IdentityService migration notes |

The `.github/` and `docs/migration/` files do not change during implementation — they are the specification. Only the `src/` folder grows. When a tech lead reviews a pull request, they verify against the requirement ID in the PR and the corresponding spec row, not just "does it compile and pass tests".

---

## Quick Reference: File → Purpose Map

| File | Purpose | When to consult |
|---|---|---|
| `.github/copilot-instructions.md` | Coding conventions + non-negotiable rules | Before starting any coding task in this repo |
| `.github/skills/SKILL.md` | Migration strategy + Strangler Fig phases + pitfalls | When planning phase transitions or onboarding to the project |
| `.github/skills/references/ARCHITECTURE.md` | System topology + inter-service communication rules | When adding a new service or designing a cross-domain feature |
| `.github/skills/references/BACKEND.md` | FastEndpoints patterns + EF Core patterns | When implementing any endpoint or repository |
| `.github/skills/references/FRONTEND.md` | Angular MFE patterns + JWT interceptor | When implementing any Angular MFE |
| `.github/skills/references/INFRASTRUCTURE.md` | Ocelot + Docker + CI/CD patterns | When adding gateway routes, Dockerfiles, or pipelines |
| `.github/skills/assets/stack-mapping.csv` | Legacy concept → modern equivalent crosswalk | When encountering an unfamiliar legacy pattern |
| `.github/skills/assets/migration-checklist-template.md` | Per-module completion checklist | When declaring a service "done" |
| `docs/migration/00-inventory.md` | Complete catalogue of legacy actions + entities | When verifying nothing was missed |
| `docs/migration/01-as-is-architecture.md` | Legacy system architecture + pain points | When explaining "why we migrated" |
| `docs/migration/02-domain-decomposition.md` | Service boundary decisions + data ownership | When debating ownership of a table or feature |
| `docs/migration/03-to-be-architecture.md` | Target architecture + technology decisions | When choosing a library or pattern |
| `docs/migration/04-requirements.md` | Requirement IDs + acceptance criteria | When reviewing a PR or writing a test |
| `src/EShopMigration.sln` | .NET 8 solution — all 7 projects | Entry point for development |
| `src/docker-compose.yml` | Full local dev stack | `docker compose up` to run everything locally |
| `src/.env.example` | Environment variable template | Copy to `.env`, fill in `JWT_SIGNING_KEY` |
