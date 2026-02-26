# E-Shop-Engine Migration — Requirements Document

| Field | Value |
|---|---|
| Project | E-Shop-Engine Migration |
| Version | 1.0 |
| Status | Draft |
| Source System | ASP.NET MVC 5 / .NET Framework 4.7 |
| Target System | .NET 8 Microservices + Angular MFE |
| Date | 2026-02-26 |
| Based On | 00-inventory.md + 01-as-is-architecture.md + 02-domain-decomposition.md + 03-to-be-architecture.md |

---

## 2. Scope

### 2.1 In Scope

| Item | Description |
|---|---|
| CatalogService | .NET 8 microservice — product catalogue, category, subcategory management |
| CartService | .NET 8 microservice — cart and cart line management |
| OrderService | .NET 8 microservice — order lifecycle management |
| IdentityService | .NET 8 microservice — user identity, JWT, role management |
| PaymentService | .NET 8 microservice — payment initiation, callbacks, DotPay provider |
| SettingsService | .NET 8 microservice — shop settings, SMTP config, DotPay config |
| API Gateway | Ocelot-based gateway routing all traffic from Angular MFEs |
| Auth Migration | ASP.NET Identity 2 → JWT + refresh token via IdentityService |
| Database Decomposition | Single shared SQL Server DB → per-service databases (walk/run phases) |
| Angular Shell MFE | Host shell application loading all remote MFEs via Module Federation |
| Catalog MFE | Angular remote — product browsing, detail, search, special offers |
| Cart MFE | Angular remote — cart view, add/remove/update items |
| Order MFE | Angular remote — checkout flow, order history, order details |
| Auth MFE | Angular remote — login, register, profile, password management |
| Admin MFE | Angular remote — admin panel for all domains |
| Payment MFE | Angular remote — payment method selection, DotPay redirect |
| CI/CD Pipelines | Independent pipeline per microservice and per MFE |

### 2.2 Out of Scope

| Item | Reason |
|---|---|
| Business logic changes | Preserve existing behaviour exactly — no feature changes during migration |
| Database schema redesign | Migrate schema as-is in crawl phase; decompose in walk phase |
| New features during migration | Feature freeze enforced during active migration sprints |
| Third-party payment provider changes | DotPay integration preserved as-is |
| Email/SMTP service changes | Mailing behaviour preserved exactly |
| UI redesign beyond Bootstrap 4 → 5 | Visual parity with legacy Razor views required |
| AutoFac → other DI containers | Built-in .NET Core DI replaces AutoFac |
| AutoMapper | Mapster replaces AutoMapper |
| NLog | Serilog replaces NLog |

### 2.3 Assumptions

| ID | Assumption |
|---|---|
| A-001 | Legacy ASP.NET MVC 5 app remains in production during the full migration period |
| A-002 | No breaking changes to existing customer or order data |
| A-003 | Same SQL Server instance used in crawl phase (shared DB acceptable) |
| A-004 | Development team has working .NET 8 and Angular 17+ experience |
| A-005 | GitHub Copilot is used as the primary development accelerator throughout |
| A-006 | Docker and Docker Compose are available in all developer environments |
| A-007 | Existing admin credentials (Admin / Qwerty1!) are only used during migration setup |
| A-008 | DotPay sandbox and live URLs remain unchanged |
| A-009 | SMTP credentials are migrated via environment variables, not appsettings.json |
| A-010 | All legacy EF6 migrations have been applied before migration work starts |

---

## 3. Functional Requirements

### 3.1 CatalogService Requirements

Derived from: `ProductController`, `CategoryController`, `SubcategoryController`, `HomeController`, `ProductAdminController`, `CategoryAdminController`, `SubcategoryAdminController`

| ID | Requirement | Source (Legacy Action) | Priority | Acceptance Criteria |
|---|---|---|---|---|
| CAT-001 | System shall return paginated list of all active products | `HomeController.Index()` / `ProductController.ProductsToPagedList()` | Must Have | Returns `ProductResponse[]` with page + pageSize; supports sort; empty array if no products |
| CAT-002 | System shall return product details by ID | `ProductController.Details(id)` | Must Have | Returns single `ProductResponse`; 404 if not found |
| CAT-003 | System shall return products filtered by search term | `ProductController.Search(query)` | Must Have | Case-insensitive match on Name/Description; empty array if no match |
| CAT-004 | System shall return products by category ID with pagination | `CategoryController.Details(id)` | Must Have | Returns `ProductResponse[]` for given categoryId; 404 if category not found |
| CAT-005 | System shall return products by subcategory ID with pagination | `SubcategoryController.Details(id)` | Must Have | Returns `ProductResponse[]` for given subcategoryId; 404 if subcategory not found |
| CAT-006 | System shall return product image data by product ID | `ProductController.GetImage(id)` | Must Have | Returns binary image with correct MIME type; 404 if product or image not found |
| CAT-007 | System shall return special-offer products | `HomeController.GetSpecialOffers()` | Must Have | Returns products where `ShowAsSpecialOffer = true` |
| CAT-008 | System shall return homepage-featured products | `HomeController.GetSpecialOffersInDeck()` | Must Have | Returns products where `ShowAtMainPage = true` |
| CAT-009 | System shall return category navigation tree | `HomeController.NavList()` | Must Have | Returns `CategoryResponse[]` with nested subcategories; cached aggressively |
| CAT-010 | System shall return subcategories by category ID | `ProductAdminController.GetSubcategories(categoryId)` | Must Have | Returns `SubcategoryResponse[]`; used for admin product form dropdowns |
| CAT-011 | Admin shall return paginated list of all products including inactive | `ProductAdminController.Index()` | Must Have | Returns all products with sort and search support; requires Admin or Staff role |
| CAT-012 | Admin shall return product details by ID | `ProductAdminController.Details(id)` | Must Have | Returns full `ProductAdminResponse`; 404 if not found; requires Admin or Staff role |
| CAT-013 | Admin shall create a new product with image | `ProductAdminController.Create(POST)` | Must Have | Validates: name required, price > 0, categoryId valid; stores ImageData + ImageMimeType; returns 201 |
| CAT-014 | Admin shall edit an existing product | `ProductAdminController.Edit(POST)` | Must Have | Validates same rules as create; updates Edited timestamp; 404 if not found; returns 200 |
| CAT-015 | Admin shall delete a product | `ProductAdminController.Delete(POST)` | Must Have | 404 if not found; requires Admin or Staff role; returns 204 |
| CAT-016 | Admin shall return all categories with sort | `CategoryAdminController.Index()` | Must Have | Returns all categories; requires Admin or Staff role |
| CAT-017 | Admin shall return category details by ID | `CategoryAdminController.Details(id)` | Must Have | Returns single `CategoryAdminResponse`; 404 if not found |
| CAT-018 | Admin shall create a new category | `CategoryAdminController.Create(POST)` | Must Have | Validates name required, maxLength 50; returns 201 |
| CAT-019 | Admin shall edit a category | `CategoryAdminController.Edit(POST)` | Must Have | Validates same rules; 404 if not found; returns 200 |
| CAT-020 | Admin shall delete a category | `CategoryAdminController.Delete(POST)` | Must Have | 404 if not found; prevents delete if products exist (FK constraint); returns 204 |
| CAT-021 | Admin shall return all subcategories | `SubcategoryAdminController.Index()` | Must Have | Returns all subcategories with category name; requires Admin or Staff role |
| CAT-022 | Admin shall return subcategory details by ID | `SubcategoryAdminController.Details(id)` | Must Have | Returns single `SubcategoryAdminResponse`; 404 if not found |
| CAT-023 | Admin shall create a new subcategory | `SubcategoryAdminController.Create(POST)` | Must Have | Validates name required, categoryId valid; returns 201 |
| CAT-024 | Admin shall edit a subcategory | `SubcategoryAdminController.Edit(POST)` | Must Have | Validates same rules; 404 if not found; returns 200 |
| CAT-025 | Admin shall delete a subcategory | `SubcategoryAdminController.Delete(POST)` | Must Have | 404 if not found; prevents delete if products exist; returns 204 |

---

### 3.2 CartService Requirements

Derived from: `CartController`

| ID | Requirement | Source (Legacy Action) | Priority | Acceptance Criteria |
|---|---|---|---|---|
| CART-001 | System shall return current cart for authenticated user | `CartController.Details()` | Must Have | Returns `CartResponse` with lines and totals; empty cart response if none exists |
| CART-002 | System shall return cart item count for authenticated user | `CartController.CountItems()` | Must Have | Returns integer count; 0 if cart empty; used by navbar badge |
| CART-003 | System shall add a product to cart | `CartController.AddItem(POST)` | Must Have | Creates cart if not exists; increments quantity if product already in cart; validates productId valid |
| CART-004 | System shall remove a single unit of a product from cart | `CartController.RemoveItem(POST)` | Must Have | Decrements quantity by 1; removes line if quantity reaches 0 |
| CART-005 | System shall remove an entire cart line | `CartController.RemoveLine(POST)` | Must Have | Removes line matching productId regardless of quantity; 404 if line not found |

---

### 3.3 OrderService Requirements

Derived from: `OrderController`, `OrderAdminController`, `PaymentController`

| ID | Requirement | Source (Legacy Action) | Priority | Acceptance Criteria |
|---|---|---|---|---|
| ORD-001 | User shall initiate checkout (select payment method) | `PaymentController.Select(GET)` | Must Have | Returns available payment methods from SettingsService |
| ORD-002 | User shall submit checkout with payment method | `PaymentController.Process(POST)` | Must Have | Validates cart not empty, payment method selected; creates Order from cart snapshot |
| ORD-003 | System shall return order history for authenticated user | `OrderController.Index()` | Must Have | Returns paginated `OrderResponse[]` for current user |
| ORD-004 | User shall view order details | `OrderController.Details(id)` | Must Have | Returns single `OrderResponse` with lines; 404 if not found or not owned by user |
| ORD-005 | User shall create an order (checkout flow) | `OrderController.Checkout(POST)` | Must Have | Validates cart not empty; creates order; clears active cart; returns 201 with orderId |
| ORD-006 | Admin shall return paginated list of all orders | `OrderAdminController.Index()` | Must Have | Returns all orders with sort and search; requires Admin or Staff role |
| ORD-007 | Admin shall view order details | `OrderAdminController.Details(id)` | Must Have | Returns full `OrderAdminResponse`; 404 if not found |
| ORD-008 | Admin shall update order status | `OrderAdminController.Edit(POST)` | Must Have | Validates status is valid enum value; sends notification email on status change; 404 if not found |

---

### 3.4 IdentityService Requirements

Derived from: `AccountController`, `AccountAdminController`, `RoleAdminController`, ASP.NET Identity 2 setup

| ID | Requirement | Source (Legacy Action) | Priority | Acceptance Criteria |
|---|---|---|---|---|
| IDN-001 | User shall register a new account | `AccountController.Create(POST)` | Must Have | Validates email unique, password complexity, name/surname required; returns 201 |
| IDN-002 | User shall log in and receive JWT + refresh token | `AccountController.Login(POST)` | Must Have | Returns JWT in response body; refresh token in HttpOnly cookie; 401 if invalid credentials |
| IDN-003 | User shall refresh JWT using refresh token cookie | New — replaces Forms Auth session | Must Have | Returns new JWT; rotates refresh token; 401 if expired or invalid |
| IDN-004 | User shall log out and invalidate refresh token | `AccountController.Logout()` | Must Have | Clears HttpOnly cookie; invalidates refresh token server-side |
| IDN-005 | User shall change own password | `AccountController.ChangePassword(POST)` | Must Have | Validates current password correct, new password meets complexity; returns 200 |
| IDN-006 | User shall view own profile | `AccountController.Index()` | Must Have | Returns `UserProfileResponse` for authenticated user |
| IDN-007 | User shall update own profile | `AccountController.Edit(POST)` | Must Have | Validates name/surname required, maxLength; returns 200 |
| IDN-008 | User shall view own address | `AccountController.AddressDetails()` | Must Have | Returns `AddressResponse` for authenticated user |
| IDN-009 | User shall update own address | `AccountController.AddressEdit(POST)` | Must Have | Validates all address fields; returns 200 |
| IDN-010 | User shall view own order details (redirect) | `AccountController.Details(id)` | Must Have | Returns order reference; delegates detail to OrderService |
| IDN-011 | Admin shall return paginated list of all users | `AccountAdminController.Index()` | Must Have | Returns `UserAdminResponse[]` with sort support; Admin or Staff role |
| IDN-012 | Admin shall view user details | `AccountAdminController.Details(id)` | Must Have | Returns full user profile; 404 if not found |
| IDN-013 | Admin shall edit user | `AccountAdminController.Edit(POST)` | Must Have | Validates fields; 404 if not found; Admin role only |
| IDN-014 | Admin shall delete a user | `AccountAdminController.Delete(POST)` | Must Have | 404 if not found; prevents deleting own account; Admin role only |
| IDN-015 | Admin shall list all roles | `RoleAdminController.Index()` | Must Have | Returns all roles; Admin role only |
| IDN-016 | Admin shall create a role | `RoleAdminController.Create(POST)` | Should Have | Validates roleName unique; returns 201 |
| IDN-017 | Admin shall edit user role assignments | `RoleAdminController.Edit(POST)` | Must Have | Add/remove roles for a given userId; Admin role only |
| IDN-018 | System shall enforce Admin/Staff role on all admin routes | `[Authorize(Roles="Administrators,Staff")]` | Must Have | Non-admin receives 403; unauthenticated receives 401 |

---

### 3.5 PaymentService Requirements

Derived from: `BasePaymentController`, `DotPayController`, `DotPayPaymentService`

| ID | Requirement | Source (Legacy Action) | Priority | Acceptance Criteria |
|---|---|---|---|---|
| PAY-001 | System shall initiate DotPay payment and return redirect URL | `DotPayController.ProcessPayment(GET)` | Must Have | Returns DotPay payment URL with all required parameters; validates DotPayId configured |
| PAY-002 | System shall handle DotPay payment callback (URLC) | `DotPayController.ConfirmPayment(POST)` | Must Have | Validates DotPay PIN; publishes `PaymentCompletedEvent`; idempotent on re-delivery |
| PAY-003 | System shall return payment status for an order | Derived from `Order.IsPaid` + DotPay response | Must Have | Returns `PaymentStatusResponse` with isPaid, method, orderId |
| PAY-004 | System shall support pluggable payment providers | `BasePaymentController` abstract pattern | Must Have | New provider added by implementing `IPaymentService` without changes to OrderService |
| PAY-005 | DotPay sandbox mode shall be configurable without code change | `Settings.IsDotPaySandbox` | Must Have | Sandbox boolean read from SettingsService at runtime; toggles DotPay endpoint URL |

---

### 3.6 SettingsService Requirements

Derived from: `SettingsAdminController`, `Settings` entity

| ID | Requirement | Source (Legacy Action) | Priority | Acceptance Criteria |
|---|---|---|---|---|
| SET-001 | Admin shall view current shop settings | `SettingsAdminController.Edit(GET)` | Must Have | Returns `SettingsResponse` (ShopName, Currency, SMTP config, DotPay config, sandbox flag) |
| SET-002 | Admin shall update shop settings | `SettingsAdminController.Edit(POST)` | Must Have | Validates ShopName required; Currency required; SMTP host required; saves and returns 200 |
| SET-003 | Settings shall NOT expose SMTP credentials in API response | Migration `201811112214582` removed SMTP credentials from DB | Must Have | SMTP username/password never returned in `SettingsResponse`; supplied via env vars |
| SET-004 | System shall expose DotPay configuration for PaymentService | Derived from Settings entity | Must Have | `/api/settings/dotpay` returns DotPayId + IsDotPaySandbox |
| SET-005 | System shall expose SMTP configuration for mailing | Derived from Settings entity | Must Have | `/api/settings/smtp` returns SMTP host, port, SSL flag; no credentials |

---

## 4. Non-Functional Requirements

### 4.1 Performance Requirements

| ID | Requirement | Metric | Rationale |
|---|---|---|---|
| PERF-001 | All read API endpoints respond within acceptable time | p95 < 200ms | User experience |
| PERF-002 | All write API endpoints respond within acceptable time | p95 < 500ms | User experience |
| PERF-003 | No synchronous EF Core calls permitted | Zero `ToList()` / `FirstOrDefault()` / `SaveChanges()` sync calls | Throughput under load |
| PERF-004 | No N+1 queries | All collection queries use explicit `.Include()` for navigation properties | Database performance |
| PERF-005 | Bulk operations use `ExecuteUpdateAsync` | Zero load-modify-save patterns for batch operations | EF Core 8 best practice |
| PERF-006 | Angular MFEs load independently | Each MFE initial bundle < 500 KB gzipped | Page load time |
| PERF-007 | Module Federation shared dependencies loaded once | `@angular/core`, RxJS, Bootstrap 5 as Module Federation singletons | Bundle size |
| PERF-008 | Product image endpoint uses response caching | `Cache-Control: public, max-age=3600` on image responses | Reduce repeated image fetches |

### 4.2 Security Requirements

| ID | Requirement | Implementation | Rationale |
|---|---|---|---|
| SEC-001 | JWT stored in memory only | Angular service state — never `localStorage` or `sessionStorage` | XSS prevention |
| SEC-002 | Refresh token in HttpOnly cookie | `Secure` + `SameSite=Strict` cookie attributes | CSRF + XSS prevention |
| SEC-003 | No secrets in `appsettings.json` | Environment variables / Azure Key Vault | Secret management |
| SEC-004 | CORS configured at gateway only | Ocelot CORS policy; microservices reject direct browser origin | Single control point |
| SEC-005 | All endpoints require auth unless explicitly `AllowAnonymous` | FastEndpoints `Configure()` — authenticated by default | Security by default |
| SEC-006 | JWT validated at gateway before forwarding downstream | Ocelot JWT validation middleware on every inbound request | Microservice trust boundary |
| SEC-007 | Passwords meet minimum complexity | FluentValidation rules matching legacy ASP.NET Identity 2 password policy | Identity security |
| SEC-008 | Admin routes require `Roles("Administrators")` | FastEndpoints `Configure()` role policy | Authorization |
| SEC-009 | Staff routes require `Roles("Administrators", "Staff")` | FastEndpoints `Configure()` role policy | Authorization |
| SEC-010 | SMTP credentials never stored in or returned from database | Env variables only — aligns with migration `201811112214582` | Credential exposure prevention |
| SEC-011 | DotPay callback validates PIN signature before any state change | Signature check in `DotPayCallbackEndpoint` | Payment fraud prevention |

### 4.3 Scalability Requirements

| ID | Requirement | Rationale |
|---|---|---|
| SCAL-001 | Each microservice independently deployable | No coordinated releases across services |
| SCAL-002 | Each microservice independently scalable | Scale CatalogService under browse load without scaling IdentityService |
| SCAL-003 | Each MFE independently deployable | Frontend changes in one domain don't redeploy all MFEs |
| SCAL-004 | No shared in-process state between service instances | Stateless services enable horizontal scaling |
| SCAL-005 | Database per service in walk/run phases | Eliminate shared DB as scaling bottleneck |
| SCAL-006 | Session state removed entirely | JWT is stateless; no server-side ASP.NET session |

### 4.4 Reliability Requirements

| ID | Requirement | Implementation |
|---|---|---|
| REL-001 | Service failure does not cascade to other services | Each service fails independently; Ocelot returns 502 for affected routes only |
| REL-002 | EF Core migrations run automatically at startup | `app.MigrateAsync()` in `Program.cs` for each service |
| REL-003 | Global exception handler on every service | FastEndpoints exception middleware returns RFC 7807 Problem Details |
| REL-004 | All error responses use Problem Details RFC 7807 format | Consistent `title`, `status`, `detail`, `traceId` structure |
| REL-005 | Health check endpoint on every service | `/health` returns 200 when DB reachable; 503 otherwise |
| REL-006 | DotPay payment callback is idempotent | Re-delivery of URLC does not double-mark payment or double-publish event |

### 4.5 Observability Requirements

| ID | Requirement | Implementation |
|---|---|---|
| OBS-001 | Structured logging on all services | Serilog with `ServiceName` enricher property on every log entry |
| OBS-002 | Correlation ID propagated across service calls | `TraceId` in all log entries; forwarded in `X-Correlation-Id` header |
| OBS-003 | Request/response logging at gateway | Ocelot request logging middleware logs route, upstream service, status, duration |
| OBS-004 | Log centralisation | Seq (dev — port 5341) / Azure Application Insights (prod) |
| OBS-005 | No sensitive data in logs | PII (email, name, address, passwords) excluded from all log properties |
| OBS-006 | Payment state transitions logged with orderId | Audit trail for all payment events |

### 4.6 Maintainability Requirements

| ID | Requirement | Rationale |
|---|---|---|
| MAIN-001 | One FastEndpoints class per HTTP route | Single responsibility; keeps PRs reviewable |
| MAIN-002 | Every endpoint has a `Validator<TRequest>` class | Validation logic separated from business logic |
| MAIN-003 | Business logic in service layer only | Not in endpoint handlers or repository methods |
| MAIN-004 | EF Core entities never exposed directly in API responses | DTOs used in all responses; entities are internal to the service |
| MAIN-005 | Built-in .NET Core DI only — no AutoFac | Reduces framework dependency surface |
| MAIN-006 | No EF Core lazy loading | Explicit `.Include()` always; no `virtual` navigation properties |
| MAIN-007 | Mapster used for all object mapping — no AutoMapper | Faster, compile-time safety, simpler config |

---

## 5. Technical Constraints

### 5.1 Backend Constraints

| Constraint | Value | Non-Negotiable? |
|---|---|---|
| Runtime | .NET 8 | Yes |
| Endpoint framework | FastEndpoints (never `ControllerBase`) | Yes |
| ORM | EF Core 8 | Yes |
| Validation | FluentValidation via FastEndpoints | Yes |
| DI Container | Built-in .NET Core DI | Yes |
| Logging | Serilog | Yes |
| Object mapping | Mapster (no AutoMapper) | Yes |
| API Gateway | Ocelot | Yes |
| Database | SQL Server | Yes |
| Auth tokens | JWT Bearer + HttpOnly refresh token cookie | Yes |

### 5.2 Frontend Constraints

| Constraint | Value | Non-Negotiable? |
|---|---|---|
| Framework | Angular 17+ (standalone components) | Yes |
| MFE approach | Module Federation (Webpack 5) | Yes |
| CSS framework | Bootstrap 5 | Yes |
| Component library | ng-bootstrap | Yes |
| JWT storage | Memory only — never `localStorage` or `sessionStorage` | Yes |
| API calls | Via Ocelot gateway only — never direct service URL | Yes |
| Angular version | Same version across all MFEs and shell | Yes |

### 5.3 Infrastructure Constraints

| Constraint | Value | Non-Negotiable? |
|---|---|---|
| Containerisation | Docker per service | Yes |
| Local orchestration | Docker Compose | Yes |
| CI/CD | Independent pipeline per microservice and per MFE | Yes |
| Config management | `appsettings.json` + environment variable overrides | Yes |
| Secrets | Environment variables / Azure Key Vault — never in source control | Yes |
| Port allocation | CatalogService:5001, CartService:5002, OrderService:5003, IdentityService:5004, PaymentService:5005, SettingsService:5006, Gateway:5000 | Yes |

---

## 6. Migration Constraints

### 6.1 Behavioural Constraints

| Constraint | Description |
|---|---|
| Data preservation | No existing customer, order, or product data loss or corruption |
| Business logic parity | All existing business behaviour preserved exactly — no logic changes during migration |
| User accounts | All existing `AppUser` records and hashed passwords migrate intact to IdentityService |
| Order history | All historical orders remain accessible post-migration |
| Payment records | All `IsPaid`, `PaymentMethod`, and `TransactionNumber` data preserved on orders |
| Admin functionality | Every admin capability in legacy Admin Area preserved in Admin MFE |
| Category/subcategory hierarchy | Product → Subcategory → Category relationships preserved exactly |

### 6.2 Process Constraints

| Constraint | Description |
|---|---|
| Parallel running | Legacy ASP.NET MVC 5 app runs in production alongside new stack during full migration |
| Strangler fig | One domain at a time — never cut over all services simultaneously |
| Identity migrated last | ASP.NET Identity 2 → JWT migration is the final migration step |
| Crawl phase DB | Shared SQL Server database is acceptable in crawl phase only |
| Walk phase DB | Database separation begins in walk phase — separate databases per service |
| Feature freeze | No new features added during active migration sprints |
| Rollback plan | Every service cutover must have a documented rollback procedure before go-live |
| Smoke test gate | Every new endpoint smoke-tested via Ocelot gateway before traffic switchover |

### 6.3 Team Constraints

| Constraint | Description |
|---|---|
| Tooling | GitHub Copilot used as primary development accelerator for all implementation work |
| Workflow | Plan → Implement → Review → Repeat per user story |
| Story size | One FastEndpoints class per story to keep PRs reviewable |
| Test coverage | Unit tests required for all service layer methods; integration tests required per endpoint |
| Definition of done | All checklist items in §7 must be complete before a story is closed |

---

## 7. Acceptance Criteria Per Service

### 7.1 Definition of Done — Per Endpoint

An endpoint is done when:
- [ ] FastEndpoints class created with `Configure()` + `HandleAsync()`
- [ ] Request DTO created with all required properties
- [ ] Response DTO created (no EF entity exposed directly)
- [ ] `Validator<TRequest>` created with all validation rules
- [ ] Service layer method implemented
- [ ] Repository method implemented (if new query needed)
- [ ] EF Core query uses fully async methods + explicit `.Include()` for all navigation properties
- [ ] Unit tests written for service layer method
- [ ] Integration tests written for the endpoint
- [ ] All tests pass in CI
- [ ] Code reviewed and approved by at least one other developer
- [ ] Route added to Ocelot `ocelot.json`
- [ ] Smoke tested via API Gateway with valid JWT
- [ ] Legacy controller action traffic switched to new endpoint (or cutover date agreed)

### 7.2 Definition of Done — Per MFE Component

A component is done when:
- [ ] Angular standalone component created with TypeScript class + template
- [ ] Angular service created pointing to `environment.apiUrl` (never hardcoded URL)
- [ ] JWT auth interceptor attached to all authenticated API calls
- [ ] Bootstrap 5 utility classes used (not custom CSS where Bootstrap 5 covers the case)
- [ ] Component tested in isolation (Jest unit test)
- [ ] Component tested inside shell via Module Federation loading
- [ ] Visual output matches legacy Razor view behaviour
- [ ] Responsive layout verified across Bootstrap 5 breakpoints (sm, md, lg, xl)
- [ ] Reviewed and approved

### 7.3 Definition of Done — Per Microservice

A microservice is done when:
- [ ] All endpoints for the domain complete per §7.1
- [ ] All MFE components for the domain complete per §7.2
- [ ] EF Core migrations run cleanly on a fresh database
- [ ] Docker build succeeds with no errors
- [ ] CI/CD pipeline runs fully green
- [ ] `/health` endpoint returns HTTP 200 with DB connectivity confirmed
- [ ] Structured logging verified in Seq (dev environment)
- [ ] Basic load test run (minimum: 50 concurrent users, no errors)
- [ ] Legacy controller group in MVC 5 app decommissioned (or cutover date documented)
- [ ] Migration checklist signed off by tech lead

### 7.4 Definition of Done — Full Migration

Migration is complete when:
- [ ] All six microservices done per §7.3
- [ ] All six Angular MFEs deployed and accessible from Shell
- [ ] Legacy ASP.NET MVC 5 app receiving zero production traffic
- [ ] All databases separated — no shared `DbContext` across services
- [ ] Auth fully migrated to JWT — no Forms Authentication cookies in production
- [ ] All CI/CD pipelines green on main branch
- [ ] Performance benchmarks met per §4.1
- [ ] Security review passed (OWASP Top 10 reviewed)
- [ ] Legacy .NET 4.7 app and IIS configuration decommissioned
- [ ] Architecture documentation updated to reflect final deployed state

---

## 8. Traceability Matrix

| Req ID | Legacy Source | FastEndpoints Class | Service Method | Test Class |
|---|---|---|---|---|
| CAT-001 | `HomeController.Index()` / `ProductController.ProductsToPagedList()` | `GetAllProductsEndpoint` | `ProductService.GetAllAsync()` | `GetAllProductsEndpointTests` |
| CAT-002 | `ProductController.Details(id)` | `GetProductByIdEndpoint` | `ProductService.GetByIdAsync()` | `GetProductByIdEndpointTests` |
| CAT-003 | `ProductController.Search()` | `SearchProductsEndpoint` | `ProductService.SearchAsync()` | `SearchProductsEndpointTests` |
| CAT-004 | `CategoryController.Details(id)` | `GetProductsByCategoryEndpoint` | `ProductService.GetByCategoryAsync()` | `GetProductsByCategoryTests` |
| CAT-005 | `SubcategoryController.Details(id)` | `GetProductsBySubcategoryEndpoint` | `ProductService.GetBySubcategoryAsync()` | `GetProductsBySubcategoryTests` |
| CAT-006 | `ProductController.GetImage(id)` | `GetProductImageEndpoint` | `ProductService.GetImageAsync()` | `GetProductImageTests` |
| CAT-007 | `HomeController.GetSpecialOffers()` | `GetSpecialOffersEndpoint` | `ProductService.GetSpecialOffersAsync()` | `GetSpecialOffersTests` |
| CAT-008 | `HomeController.GetSpecialOffersInDeck()` | `GetFeaturedProductsEndpoint` | `ProductService.GetFeaturedAsync()` | `GetFeaturedProductsTests` |
| CAT-009 | `HomeController.NavList()` | `GetCategoryTreeEndpoint` | `CategoryService.GetTreeAsync()` | `GetCategoryTreeTests` |
| CAT-010 | `ProductAdminController.GetSubcategories(id)` | `GetSubcategoriesByCategoryEndpoint` | `SubcategoryService.GetByCategoryAsync()` | `GetSubcategoriesTests` |
| CAT-013 | `ProductAdminController.Create(POST)` | `CreateProductEndpoint` | `ProductService.CreateAsync()` | `CreateProductEndpointTests` |
| CAT-014 | `ProductAdminController.Edit(POST)` | `UpdateProductEndpoint` | `ProductService.UpdateAsync()` | `UpdateProductEndpointTests` |
| CAT-015 | `ProductAdminController.Delete(POST)` | `DeleteProductEndpoint` | `ProductService.DeleteAsync()` | `DeleteProductEndpointTests` |
| CAT-018 | `CategoryAdminController.Create(POST)` | `CreateCategoryEndpoint` | `CategoryService.CreateAsync()` | `CreateCategoryEndpointTests` |
| CAT-019 | `CategoryAdminController.Edit(POST)` | `UpdateCategoryEndpoint` | `CategoryService.UpdateAsync()` | `UpdateCategoryEndpointTests` |
| CAT-020 | `CategoryAdminController.Delete(POST)` | `DeleteCategoryEndpoint` | `CategoryService.DeleteAsync()` | `DeleteCategoryEndpointTests` |
| CAT-023 | `SubcategoryAdminController.Create(POST)` | `CreateSubcategoryEndpoint` | `SubcategoryService.CreateAsync()` | `CreateSubcategoryEndpointTests` |
| CAT-024 | `SubcategoryAdminController.Edit(POST)` | `UpdateSubcategoryEndpoint` | `SubcategoryService.UpdateAsync()` | `UpdateSubcategoryEndpointTests` |
| CAT-025 | `SubcategoryAdminController.Delete(POST)` | `DeleteSubcategoryEndpoint` | `SubcategoryService.DeleteAsync()` | `DeleteSubcategoryEndpointTests` |
| CART-001 | `CartController.Details()` | `GetCartEndpoint` | `CartService.GetCartAsync()` | `GetCartEndpointTests` |
| CART-002 | `CartController.CountItems()` | `GetCartItemCountEndpoint` | `CartService.GetItemCountAsync()` | `GetCartItemCountTests` |
| CART-003 | `CartController.AddItem(POST)` | `AddItemToCartEndpoint` | `CartService.AddItemAsync()` | `AddItemToCartTests` |
| CART-004 | `CartController.RemoveItem(POST)` | `RemoveItemFromCartEndpoint` | `CartService.RemoveItemAsync()` | `RemoveItemFromCartTests` |
| CART-005 | `CartController.RemoveLine(POST)` | `RemoveCartLineEndpoint` | `CartService.RemoveLineAsync()` | `RemoveCartLineTests` |
| ORD-002 | `PaymentController.Process(POST)` | `CreateOrderEndpoint` | `OrderService.CreateFromCartAsync()` | `CreateOrderEndpointTests` |
| ORD-003 | `OrderController.Index()` | `GetOrderHistoryEndpoint` | `OrderService.GetHistoryAsync()` | `GetOrderHistoryTests` |
| ORD-004 | `OrderController.Details(id)` | `GetOrderByIdEndpoint` | `OrderService.GetByIdAsync()` | `GetOrderByIdEndpointTests` |
| ORD-006 | `OrderAdminController.Index()` | `GetAllOrdersAdminEndpoint` | `OrderService.GetAllForAdminAsync()` | `GetAllOrdersAdminTests` |
| ORD-008 | `OrderAdminController.Edit(POST)` | `UpdateOrderStatusEndpoint` | `OrderService.UpdateStatusAsync()` | `UpdateOrderStatusTests` |
| IDN-001 | `AccountController.Create(POST)` | `RegisterEndpoint` | `AuthService.RegisterAsync()` | `RegisterEndpointTests` |
| IDN-002 | `AccountController.Login(POST)` | `LoginEndpoint` | `AuthService.AuthenticateAsync()` | `LoginEndpointTests` |
| IDN-003 | New — replaces Forms Auth | `RefreshTokenEndpoint` | `AuthService.RefreshAsync()` | `RefreshTokenEndpointTests` |
| IDN-004 | `AccountController.Logout()` | `LogoutEndpoint` | `AuthService.LogoutAsync()` | `LogoutEndpointTests` |
| IDN-005 | `AccountController.ChangePassword(POST)` | `ChangePasswordEndpoint` | `AuthService.ChangePasswordAsync()` | `ChangePasswordEndpointTests` |
| IDN-006 | `AccountController.Index()` | `GetProfileEndpoint` | `UserService.GetProfileAsync()` | `GetProfileEndpointTests` |
| IDN-007 | `AccountController.Edit(POST)` | `UpdateProfileEndpoint` | `UserService.UpdateProfileAsync()` | `UpdateProfileEndpointTests` |
| IDN-008 | `AccountController.AddressDetails()` | `GetAddressEndpoint` | `UserService.GetAddressAsync()` | `GetAddressEndpointTests` |
| IDN-009 | `AccountController.AddressEdit(POST)` | `UpdateAddressEndpoint` | `UserService.UpdateAddressAsync()` | `UpdateAddressEndpointTests` |
| IDN-011 | `AccountAdminController.Index()` | `GetAllUsersAdminEndpoint` | `UserService.GetAllAsync()` | `GetAllUsersAdminTests` |
| IDN-013 | `AccountAdminController.Edit(POST)` | `UpdateUserAdminEndpoint` | `UserService.AdminUpdateAsync()` | `UpdateUserAdminTests` |
| IDN-014 | `AccountAdminController.Delete(POST)` | `DeleteUserAdminEndpoint` | `UserService.DeleteAsync()` | `DeleteUserAdminTests` |
| IDN-017 | `RoleAdminController.Edit(POST)` | `UpdateUserRolesEndpoint` | `RoleService.UpdateUserRolesAsync()` | `UpdateUserRolesTests` |
| SET-001 | `SettingsAdminController.Edit(GET)` | `GetSettingsEndpoint` | `SettingsService.GetAsync()` | `GetSettingsEndpointTests` |
| SET-002 | `SettingsAdminController.Edit(POST)` | `UpdateSettingsEndpoint` | `SettingsService.UpdateAsync()` | `UpdateSettingsEndpointTests` |
| PAY-001 | `DotPayController.ProcessPayment(GET)` | `InitiateDotPayEndpoint` | `DotPayService.InitiateAsync()` | `InitiateDotPayEndpointTests` |
| PAY-002 | `DotPayController.ConfirmPayment(POST)` | `DotPayCallbackEndpoint` | `DotPayService.HandleCallbackAsync()` | `DotPayCallbackEndpointTests` |

---

## 9. Open Questions

| ID | Question | Impact If Unresolved | Status |
|---|---|---|---|
| OQ-001 | Does DotPay require a specific public URLC callback URL format in production? | `DotPayCallbackEndpoint` route must match what is registered with DotPay | Open |
| OQ-002 | Should existing `AppUser` password hashes (ASP.NET Identity 2 PBKDF2) be re-hashed on first login, or is a one-time migration script with a custom `PasswordHasher` compatibility shim preferred? | IdentityService password verification strategy during cutover | Open |
| OQ-003 | Is X.PagedList 1-based page numbering required to be preserved in API responses, or can APIs use 0-based index and Angular handle the offset? | All paginated endpoints — response contract breaking change risk | Open |
| OQ-004 | Are there any DotPay transactions in-flight at time of PaymentService cutover? | PaymentService cutover timing and callback routing during transition | Open |
| OQ-005 | Should product images be migrated to Azure Blob Storage in the walk/run phase, or remain as binary columns in CatalogService database? | CatalogService schema design + `GetProductImageEndpoint` implementation + storage costs | Open |
| OQ-006 | Is the `Settings` table single-row by design (only one shop configuration per deployment)? | `SettingsService.GetAsync()` implementation — singleton pattern vs. keyed lookup | Open |
| OQ-007 | Should `UpdateOrderStatus` (ORD-008) trigger a customer notification email, or only on payment completion? | OrderService → mailing integration scope and SettingsService SMTP dependency | Open |
| OQ-008 | Are any non-standard roles beyond "Administrators" and "Staff" in use in production data? | IdentityService role seeding and `RoleAdminController` migration | Open |
| OQ-009 | Are `ContactEmailAddress` and `AdminEmailAddress` the same field renamed (migration `201810101728266` adds `AdminEmailAddress`) — should both be mapped to one field in SettingsService? | `SettingsResponse` DTO field naming and data migration script | Open |
| OQ-010 | Is the `Created` date on `AppUser` required to be preserved exactly, or is it acceptable for migrated users to show the migration date? | Data migration script for user records in IdentityService | Open |
| OQ-011 | Should `CartService` call `CatalogService` synchronously to validate product prices on add-to-cart, or trust the productId and price sent by the client? | CartService → CatalogService synchronous dependency; service coupling trade-off | Open |
| OQ-012 | The legacy `OrderStatus` enum has values `WaitingForPayment`, `Processing`, `Delivery`, `Pending` — should these be preserved exactly or normalised to `WaitingForPayment`, `Processing`, `Shipped`, `Delivered`, `Cancelled`? | OrderService `UpdateOrderStatusEndpoint` validation and Admin MFE display | Open |
