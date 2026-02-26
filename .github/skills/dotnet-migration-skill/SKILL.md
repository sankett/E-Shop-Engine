---
name: dotnet-migration
description: Complete guide for migrating legacy .NET 4.7 MVC monolithic applications to .NET Core microservices with Angular Micro Frontend (MFE) architecture, Bootstrap, and API Gateway. Use when planning, assessing, or executing migration from .NET Framework MVC to modern cloud-native stack including EF Core, Module Federation, JWT auth, and Ocelot/YARP gateway patterns.
metadata:
  author: sanket
  version: "1.1"
  domain: enterprise-modernization
---

# .NET 4.7 MVC → .NET Core + Angular MFE Migration Skill

This skill guides agents through a complete enterprise modernization migration. It covers architecture decisions, phased execution, code patterns, and validation checkpoints.

> **Detailed references:**
> - [Architecture & Patterns](references/ARCHITECTURE.md)
> - [Backend Migration](references/BACKEND.md)
> - [Frontend Migration](references/FRONTEND.md)
> - [Infrastructure](references/INFRASTRUCTURE.md)

---

## Quick Assessment Checklist

Before starting, assess the legacy app:

- [ ] Count controllers — each group is a microservice candidate
- [ ] Identify shared `DbContext` tables — plan DB decomposition
- [ ] Check for `Global.asax` event hooks — map to middleware
- [ ] List `Web.config` settings — migrate to `appsettings.json`
- [ ] Find any `ViewBag`/`ViewData` usage — replace with DTOs
- [ ] Check auth mechanism (Forms Auth / Windows Auth) — plan JWT migration
- [ ] Inventory NuGet packages — find EF Core equivalents

---

## Migration Strategy — Strangler Fig

Never rewrite all at once. Use the strangler fig pattern:

```
Phase 1 — Crawl   Setup new infrastructure + migrate one module end-to-end
Phase 2 — Walk    Migrate module by module, old app runs in parallel
Phase 3 — Run     All modules migrated, decommission legacy app
```

---

## Stack Mapping

```
Legacy (.NET 4.7 MVC)           Modern Stack
────────────────────────────────────────────────────
Global.asax                  →  Program.cs
Web.config                   →  appsettings.json + env vars
App_Start/RouteConfig.cs     →  app.UseRouting() middleware
App_Start/BundleConfig.cs    →  Angular CLI / Webpack build
App_Start/FilterConfig.cs    →  Middleware pipeline
Controller + View            →  FastEndpoints Endpoint class + Angular Component
One MVC monolith             →  Microservices + Angular MFE Shell
Entity Framework 6           →  EF Core (per service DbContext)
Forms Authentication         →  JWT / OAuth2 / Identity Server
jQuery + Razor views         →  Angular Components + Bootstrap
ScriptBundle / StyleBundle   →  Webpack Module Federation
packages.config              →  .csproj NuGet references
Shared _Layout.cshtml        →  Angular Shell App (MFE Host)
```

---

## Step-by-Step Execution

### Step 1 — Decompose Controllers into Service Candidates

Group controllers by domain:

```
ProductController   →  Product Microservice
OrderController     →  Order Microservice
AccountController   →  Auth/Identity Service
ReportController    →  Reporting Microservice
```

Each microservice gets: its own API project, DbContext, database, and deployment pipeline.
Each MVC controller **action** becomes one FastEndpoints endpoint class (REPR pattern).

### Step 2 — Set Up .NET Core Microservice Per Domain

See [Backend Migration Reference](references/BACKEND.md) for full structure and code patterns.

Minimum viable microservice structure:
```
ProductService/
├── Endpoints/
│   └── Products/
│       ├── GetAllProductsEndpoint.cs   # one class per action
│       ├── GetProductByIdEndpoint.cs
│       ├── CreateProductEndpoint.cs
│       ├── UpdateProductEndpoint.cs
│       └── DeleteProductEndpoint.cs
├── Models/
│   ├── Product.cs                      # EF Core entity
│   ├── ProductRequest.cs               # request DTOs per endpoint
│   └── ProductResponse.cs              # response DTOs
├── Services/IProductService.cs + ProductService.cs
├── Repositories/IProductRepository.cs + ProductRepository.cs
├── Data/ProductDbContext.cs
├── Middleware/ExceptionMiddleware.cs
├── appsettings.json
└── Program.cs
```

### Step 3 — Set Up Angular Shell + MFE Apps

See [Frontend Migration Reference](references/FRONTEND.md) for Module Federation config.

```
shell-app/         (Angular host, loads MFEs)
product-mfe/       (Product domain MFE)
order-mfe/         (Order domain MFE)
auth-mfe/          (Auth/Login MFE)
```

### Step 4 — Set Up API Gateway

See [Infrastructure Reference](references/INFRASTRUCTURE.md) for Ocelot/YARP config.

Gateway handles: routing, auth validation, CORS, rate limiting, SSL termination.

### Step 5 — Migrate Module by Module

Per module migration checklist:
- [ ] Count MVC controller actions — one FastEndpoints class per action
- [ ] Create `Endpoints/` folder grouped by domain
- [ ] Create request + response DTO per endpoint
- [ ] Create `Validator<TRequest>` per endpoint (FluentValidation)
- [ ] Create EF Core DbContext for this domain
- [ ] Write service + repository layer with DI
- [ ] Wire FastEndpoints in Program.cs (`AddFastEndpoints` + `UseFastEndpoints`)
- [ ] Add route to API Gateway config
- [ ] Create Angular MFE, expose module via Module Federation
- [ ] Register remote in Shell app routing
- [ ] Replace old Razor view traffic with new Angular MFE
- [ ] Validate, then remove old MVC controller/view

### Step 6 — Migrate Auth Last

Auth is highest risk. Keep legacy auth running until all modules are migrated, then cut over to JWT in one coordinated release.

---

## Key Decision Points

| Decision | Recommended Choice | Notes |
|---|---|---|
| **Endpoint pattern** | **FastEndpoints (REPR)** | **One class per route — replaces ControllerBase** |
| MFE framework | Webpack 5 Module Federation | Native Angular support via `@angular-architects/module-federation` |
| API Gateway | Ocelot (lightweight) or YARP (code-first) | Ocelot for JSON config simplicity |
| Auth | JWT + Azure AD or Keycloak | Identity Server if full OIDC needed |
| DB strategy | One DB per service (eventually) | Shared DB acceptable as crawl phase |
| Inter-service comms | REST for sync, Service Bus for async | Avoid direct service-to-service HTTP where possible |
| ORM | EF Core with explicit `.Include()` | Disable lazy loading, use async throughout |
| CSS framework | Bootstrap 5 via Angular | Import in `styles.scss`, use ng-bootstrap for components |

---

## Common Pitfalls

**N+1 queries** — EF Core lazy loading is opt-in but dangerous if enabled. Always use `.Include()` explicitly.

**Fat controllers** — Don't migrate fat MVC controllers as-is. Each action becomes one FastEndpoints class. Extract business logic into the service layer first, then create one endpoint per action.

**FastEndpoints action count** — Count actions not controllers when estimating effort. A controller with 8 actions = 8 endpoint classes + 8 request DTOs + 8 validators.

**Shared DB** — Acceptable in crawl phase but plan decomposition. Shared DB creates tight coupling between services.

**CORS** — Handle at API Gateway only. Don't configure CORS in individual microservices.

**JWT storage** — Never localStorage. Use HttpOnly cookies or in-memory with refresh token rotation.

**Module Federation version mismatch** — All MFEs and Shell must share the same Angular version via `shared` config in webpack.

---

## Validation Gates (Per Phase)

**Crawl complete when:**
- One module running end-to-end on new stack
- CI/CD pipeline builds and deploys microservice + MFE independently
- API Gateway routing verified
- JWT auth working for migrated module

**Walk complete when:**
- All domain modules migrated
- Old MVC app receiving zero production traffic
- Each microservice has independent deployment
- All MFEs load correctly in Shell

**Run complete when:**
- Legacy .NET 4.7 app decommissioned
- All services containerized and deployed
- Observability (logging, tracing, metrics) in place
- Load testing passed
