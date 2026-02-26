# GitHub Copilot Instructions — E-Shop-Engine Migration

## What This Project Is

This repository is a migration of **E-Shop-Engine** — a legacy ASP.NET MVC 5 (.NET Framework 4.7)
e-commerce application — to a modern cloud-native stack.

**Every task you perform in this repo must align with the migration architecture defined below.**
Do not use legacy patterns in new code, even if they exist in the legacy codebase.

---

## Legacy Stack (Source — read only, do not replicate)

```
Framework        ASP.NET MVC 5 / .NET Framework 4.7
ORM              Entity Framework 6 (shared DbContext)
DI Container     AutoFac (AutoFacConfig.cs in App_Start)
Auth             ASP.NET Identity 2 (Forms Authentication)
Logging          NLog → App_Data/logs
Frontend         Razor Views (.cshtml) + jQuery + Bootstrap 4 + AJAX
Bundling         BundleConfig.cs (ScriptBundle / StyleBundle)
Config           Web.config + App_Data/connectionString.config
Entry Point      Global.asax → Application_Start
Payments         BasePaymentController (pluggable payment providers)
Pagination       X.PagedList
Mapping          AutoMapper
```

---

## Target Stack (Destination — all new code must use this)

```
Framework        .NET 8
Endpoints        FastEndpoints — NEVER use ControllerBase or [ApiController]
ORM              EF Core 8 — one DbContext per microservice
DI               Built-in .NET Core DI — never AutoFac
Auth             JWT Bearer + HttpOnly cookie refresh tokens
Logging          Serilog → structured logs (console + App Insights)
Validation       FluentValidation via FastEndpoints Validator<TRequest>
Frontend         Angular 17+ with Module Federation (MFE per domain)
CSS              Bootstrap 5 via npm — imported in styles.scss
API Entry        Ocelot API Gateway — Angular calls gateway only
Config           appsettings.json + environment variables
Mapping          Manual mapping or Mapster — no AutoMapper
Payments         Dedicated PaymentService microservice
```

---

## Domain Decomposition — Microservice Boundaries

Each legacy controller group maps to a microservice. Use these boundaries for all tasks:

| Microservice | Legacy Controllers | Owns |
|---|---|---|
| **ProductService** | ProductController, CategoryController | Products, Categories, Inventory |
| **OrderService** | OrderController, CartController | Orders, OrderItems, Cart |
| **AuthService** | AccountController, HomeController (auth parts) | Users, Roles, Identity |
| **AdminService** | AdminController, SettingsController | Settings, Admin operations |
| **PaymentService** | PaymentController, BasePaymentController | Payment providers, Transactions |

---

## FastEndpoints — Mandatory Pattern

**Never use controllers.** Every HTTP endpoint is its own class.

```
One MVC action = One FastEndpoints class + One Request DTO + One Response DTO + One Validator
```

### Folder structure per microservice:
```
ProductService/
├── Endpoints/
│   └── Products/
│       ├── GetAllProductsEndpoint.cs
│       ├── GetProductByIdEndpoint.cs
│       ├── CreateProductEndpoint.cs
│       ├── UpdateProductEndpoint.cs
│       └── DeleteProductEndpoint.cs
├── Models/
│   ├── Entities/Product.cs
│   ├── Requests/CreateProductRequest.cs
│   ├── Responses/ProductResponse.cs
│   └── Validators/CreateProductValidator.cs
├── Services/IProductService.cs + ProductService.cs
├── Repositories/IProductRepository.cs + ProductRepository.cs
├── Data/ProductDbContext.cs
└── Program.cs
```

### Endpoint template — always follow this shape:
```csharp
public class GetProductByIdEndpoint : Endpoint<GetProductByIdRequest, ProductResponse>
{
    private readonly IProductService _service;
    public GetProductByIdEndpoint(IProductService service) => _service = service;

    public override void Configure()
    {
        Get("/products/{id}");
        Roles("User", "Admin");   // or AllowAnonymous()
    }

    public override async Task HandleAsync(GetProductByIdRequest req, CancellationToken ct)
    {
        var product = await _service.GetByIdAsync(req.Id, ct);
        if (product is null) { await SendNotFoundAsync(ct); return; }
        await SendOkAsync(product.ToResponse(), ct);
    }
}
```

### Validator template — always include:
```csharp
public class GetProductByIdValidator : Validator<GetProductByIdRequest>
{
    public GetProductByIdValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Id must be positive");
    }
}
```

### Program.cs wiring:
```csharp
builder.Services.AddFastEndpoints();
// ...
app.UseFastEndpoints(c => { c.Endpoints.RoutePrefix = "api"; });
```

---

## EF Core Rules — Strictly Enforced

- **No lazy loading** — always use `.Include()` explicitly
- **Async only** — always `await`, never `.ToList()` or `.Find()`
- **One DbContext per microservice** — never share across services
- **Bulk updates** via `ExecuteUpdateAsync()` not load-modify-save

```csharp
// ✅ Correct
var products = await context.Products
    .Include(p => p.Category)
    .Where(p => p.IsActive)
    .ToListAsync(ct);

// ❌ Never do this
var products = context.Products.ToList();
```

---

## Angular MFE Rules

- Shell app at `frontend/shell-app/` — hosts all MFEs via Module Federation
- One MFE per microservice domain: `product-mfe`, `order-mfe`, `auth-mfe`, etc.
- Angular services always call `environment.apiUrl` (API Gateway) — **never** direct service URLs
- JWT stored in memory (component state) — **never localStorage or sessionStorage**
- Refresh token in HttpOnly cookie — Angular never reads it directly
- Bootstrap 5 imported via `styles.scss` — shared via Module Federation `shared` config

```typescript
// ✅ Correct — calls gateway
getProducts() {
  return this.http.get<Product[]>(`${environment.apiUrl}/api/products`);
}

// ❌ Never do this — bypasses gateway
getProducts() {
  return this.http.get<Product[]>('http://localhost:5001/api/products');
}
```

---

## Migration Reference Documents

Always read the relevant doc before planning or implementing any task:

| File | When to read |
|---|---|
| `docs/migration/00-inventory.md` | Understanding what legacy code does |
| `docs/migration/01-as-is-architecture.md` | Understanding legacy structure |
| `docs/migration/02-domain-decomposition.md` | Service boundaries + effort |
| `docs/migration/03-to-be-architecture.md` | Target architecture decisions |
| `docs/migration/04-requirements.md` | Functional + non-functional requirements |
| `docs/migration/BACKEND.md` | FastEndpoints patterns + EF Core |
| `docs/migration/FRONTEND.md` | Angular MFE + Module Federation |
| `docs/migration/INFRASTRUCTURE.md` | Ocelot gateway + JWT + Docker |

---

## Per-Task Workflow — Always Follow This Order

### When expanding a user story:
1. Read the legacy controller action(s) the story relates to
2. Read `docs/migration/02-domain-decomposition.md` for service boundary
3. List the FastEndpoints classes needed (one per legacy action)
4. List the Angular MFE components needed
5. Identify edge cases from legacy code to preserve
6. Write expanded story with acceptance criteria

### When planning implementation:
1. List exact files to create with full paths
2. List exact files to modify and what changes
3. Specify EF Core migration steps if schema changes
4. Specify test cases (unit + integration)
5. Specify order of implementation (entities → services → endpoints → tests → frontend)

### When implementing:
1. Models + EF Core entities first
2. Repository layer second
3. Service layer third (with unit tests)
4. FastEndpoints classes fourth (with integration tests)
5. Angular MFE component last

---

## Non-Negotiable Rules

```
✅ FastEndpoints only — no ControllerBase ever
✅ One endpoint class per HTTP route
✅ Every endpoint has a Validator<TRequest>
✅ EF Core async only — no sync calls
✅ No lazy loading — explicit .Include()
✅ Built-in .NET DI only — no AutoFac
✅ Serilog for logging — no NLog
✅ JWT in memory — no localStorage
✅ Angular calls gateway only — no direct service URLs
✅ Bootstrap 5 — not Bootstrap 4
✅ One DbContext per microservice
```

```
❌ No ControllerBase
❌ No [ApiController] attribute
❌ No [HttpGet] / [HttpPost] attributes on methods
❌ No AutoFac registrations
❌ No NLog references
❌ No AutoMapper (use manual mapping or Mapster)
❌ No lazy loading in EF Core
❌ No sync EF calls (.ToList(), .Find(), .SaveChanges())
❌ No direct service-to-service HTTP calls from Angular
❌ No localStorage / sessionStorage for auth tokens
```

---

## Effort Estimation Guide

When estimating story effort, count by actions not controllers:

```
Legacy MVC action count per domain → FastEndpoints classes to build

ProductController (~8 actions)   → 8 endpoints + 8 requests + 8 validators
OrderController   (~6 actions)   → 6 endpoints + 6 requests + 6 validators
AccountController (~5 actions)   → 5 endpoints + 5 requests + 5 validators
AdminController   (~4 actions)   → 4 endpoints + 4 requests + 4 validators
PaymentController (~3 actions)   → 3 endpoints + 3 requests + 3 validators
```

Multiply by ~0.5 days per endpoint for a senior developer including unit + integration tests.
