# E-Shop Engine — TO-BE Architecture

**Status:** Approved  
**Date:** 2026-02-25  
**Previous:** [02-domain-decomposition.md](02-domain-decomposition.md)  
**Next:** [04-crawl-phase.md](04-crawl-phase.md)

---

## 1. System Overview

The migrated E-Shop Engine is a **cloud-native, containerised microservices application** composed of independently deployable backend services, an Angular micro-frontend shell, and a centralised API gateway. It preserves every existing business capability — product browsing, cart management, checkout, payment processing, order tracking, user accounts, and admin management — while fundamentally replacing the technology used to deliver them.

**Frontend:** The single monolithic Razor view engine, with its jQuery AJAX partial updates and server-side `ViewBag` state, is replaced by an **Angular 17+ Shell Application** running at port 4200. The shell is a thin host that loads domain-specific **Micro-Frontend (MFE) modules** on demand using **Webpack 5 Module Federation**. Each MFE is an independently deployed Angular application (CatalogMFE, CartMFE, OrderMFE, AuthMFE, AdminMFE, PaymentMFE) that exposes a single `NgModule` via a `remoteEntry.js` handshake. The Angular Material / Bootstrap 5 CSS framework is loaded once in the shell and shared across all MFEs, so users experience a consistent UI with no style duplication. The `_Layout.cshtml` sidebar navigation, cart badge partial, and `NavList` child action are replaced by Angular route-driven components with reactive state (NgRx or lightweight Signals store).

**Backend:** The single `E_Shop_Engine.Website` ASP.NET MVC 5 IIS application is decomposed into six focused **.NET 8 FastEndpoints microservices**: CatalogService, CartService, OrderService, PaymentService, IdentityService, and SettingsService. Each service owns its domain, its database, and its deployment lifecycle. The monolithic `AppDbContext` with all eight `DbSet<T>` properties is replaced by six separate **EF Core 8 DbContext** classes, each containing only the tables that belong to that domain. The AutoFac DI container, NLog file logger, and DataAnnotations validators are replaced by **built-in .NET Core DI**, **Serilog structured logging** (to Seq in development, Application Insights in production), and **FluentValidation** wired natively into FastEndpoints.

**API Gateway:** Direct IIS URL routing (`RouteConfig.cs`) is replaced by an **Ocelot API Gateway** running at port 5000. Ocelot is the single entry point for all API traffic: it validates JWT bearer tokens, routes requests to the correct downstream microservice, aggregates responses where needed, and enforces rate limiting. The Angular shell and all MFEs call only `http://localhost:5000/api/...` — they have no knowledge of individual service ports.

**Authentication:** ASP.NET Identity 2 Forms Authentication (cookie-based, server-side session) is replaced by **JWT Bearer tokens** issued by IdentityService. On login, IdentityService returns a short-lived JWT (15 minutes) stored in Angular memory (never `localStorage`) and a long-lived refresh token stored in an **HttpOnly Secure cookie** (immune to XSS). The Ocelot gateway validates JWT signatures on every request before forwarding downstream. Individual microservices trust the gateway and verify the forwarded JWT claims. The `[Authorize]` MVC filter is replaced by FastEndpoints' `AuthSchemes` and `Roles` configuration on each endpoint class.

**What stays the same:** The business domain model (Products, Categories, Subcategories, Carts, CartLines, Orders, Addresses, Users, Roles, Settings), the DotPay payment integration, the admin management workflows, and all application data in SQL Server. Users will experience the same capabilities; the change is invisible to them.

**What fundamentally changes:** Every service deploys independently inside a Docker container via a CI/CD pipeline triggered by changes to its specific folder. A performance issue in OrderService can be fixed and deployed without touching CatalogService. CatalogService can be scaled to 10 replicas during a product launch while AuthService remains at 1. Integration tests use **TestContainers** with real SQL Server instances, eliminating the need for mocked repositories. The `App_Data/logs/app.log` flat file becomes structured JSON log events queryable in Seq. `Web.config` XML is replaced by `appsettings.json` with environment variable overrides and Azure Key Vault for secrets.

---

## 2. Technology Decision Table

| Concern | Chosen Technology | Version | Replaces | Reason |
|---------|-------------------|---------|----------|--------|
| **Backend framework** | FastEndpoints | 5.x | ASP.NET MVC 5 Controllers | REPR pattern (Request-Endpoint-Response) enforces one class per use case. Eliminates fat controllers like `ProductAdminController` with 8+ mixed actions. ~4× faster than MVC Controller in benchmarks. Built-in FluentValidation and test helpers. |
| **ORM** | EF Core | 8.x | Entity Framework 6 (`AppDbContext`) | Cross-platform (.NET 8), full async support (`SaveChangesAsync`), compiled queries, per-service bounded `DbContext`, no `System.Data.Entity` dependency. EF6 is Windows/.NET Framework only. |
| **API Gateway** | Ocelot | Latest (.NET 8 build) | IIS `RouteConfig.cs` + `WebApiConfig.cs` | Pure .NET, JSON-driven configuration, JWT validation middleware, rate limiting, load balancing, request aggregation. Runs as a standard .NET 8 minimal API host — no new runtime to learn. Alternative YARP considered but Ocelot has richer gateway features out of the box. |
| **Frontend framework** | Angular | 17+ | Razor Views + jQuery 3.3.1 + AJAX | Typed component model (TypeScript), reactive forms, RxJS for async data, Angular CLI for consistent tooling, strong enterprise adoption. React considered but Angular's opinionated structure suits a team migrating from a structured MVC pattern. |
| **MFE composition** | Webpack 5 Module Federation | Webpack 5 | `BundleConfig.cs` monolith JS/CSS bundles | Only production-grade browser-native MFE solution. Each domain team deploys `remoteEntry.js` independently. Shell dynamically loads domain modules at runtime without a full redeploy. Single-SPA considered but adds abstraction layer over an already-supported Webpack feature. |
| **CSS framework** | Bootstrap | 5.x | Bootstrap 4 (via `BundleConfig`) | Drops jQuery dependency entirely (Bootstrap 5 is vanilla JS). Modern CSS utilities, improved grid, CSS custom properties. Loaded once in Angular shell, shared via Module Federation `shared` config to avoid duplication. |
| **Authentication tokens** | JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`) | .NET 8 built-in | ASP.NET Identity 2 Forms Authentication + OWIN cookies | Stateless — no server-side session store. Each microservice validates the token independently using the shared signing key. Works across Docker containers with no sticky sessions. Refresh token in HttpOnly cookie prevents XSS token theft. |
| **Identity provider** | ASP.NET Core Identity | .NET 8 | ASP.NET Identity 2 (`Microsoft.AspNet.Identity`) | Same conceptual model (`UserManager`, `SignInManager`, `RoleManager`) but .NET 8 native, async, works with EF Core. Password hashes are PBKDF2-compatible with Identity 2 (with custom `PasswordHasher` compatibility shim if needed during migration). |
| **DI Container** | Built-in .NET Core DI (`Microsoft.Extensions.DependencyInjection`) | .NET 8 | AutoFac (`AutofacConfig.cs`, `AutofacDependencyResolver`) | Zero extra dependency. `.NET 8` DI supports keyed services, `IServiceCollection` extensions, and scoped/transient/singleton lifetimes covering all patterns AutoFac was used for in `AutofacConfig.cs`. Simpler `Program.cs` registration removes the OWIN startup complexity. |
| **Logging** | Serilog | 3.x | NLog (`NLogConfig.cs`, flat file target) | Structured logging (JSON properties, not string messages). Rich sink ecosystem: `Serilog.Sinks.Seq` (dev), `Serilog.Sinks.ApplicationInsights` (prod), `Serilog.Sinks.Console`. Enrichers add `ServiceName`, `TraceId`, `UserId` to every log event automatically. |
| **Validation** | FluentValidation (via FastEndpoints native integration) | 11.x | `DataAnnotations` on ViewModels | Validation rules are classes, not attributes — separately testable, composable, no reflection at runtime. FastEndpoints calls validators automatically before `HandleAsync`. |
| **Object mapping** | Mapster | 7.x | AutoMapper (`AutoMapperConfig.cs` with 15+ mappings) | 2–10× faster than AutoMapper in benchmarks. Simpler config. Code generation option produces explicit mapping code. Eliminates the complex `ForMember` chains in `AutoMapperConfig.cs`. |
| **Database per service** | SQL Server | 2022 (Docker) | Single `ShopEngineDb` database | Service autonomy — each service can evolve its schema independently. EF Core migrations per service. In local dev: shared SQL Server container with separate databases. In prod: separate Azure SQL databases per service. |
| **Testing — unit** | xUnit + NSubstitute | Latest | MSTest + Moq | xUnit is the .NET 8 default. NSubstitute has cleaner mock syntax. FastEndpoints provides `TestServer` helper for endpoint-level unit tests without spinning up full host. |
| **Testing — integration** | TestContainers for .NET | Latest | None (no integration tests in legacy) | Spins up real SQL Server Docker container per test suite. EF Core migrations run against it. Tests call real FastEndpoints via `HttpClient`. No mocked repositories. |
| **Testing — E2E** | Playwright | Latest | None | Browser automation tests for Angular MFE user flows. Runs in CI pipeline against Docker Compose stack. |
| **Message broker** | Azure Service Bus / RabbitMQ | Managed / 3.x | None (tight synchronous coupling) | Async event-driven communication between services. `PaymentCompletedEvent`, `OrderCreatedEvent`, `StockChangedEvent`. RabbitMQ for local dev via Docker; Azure Service Bus for production. |
| **Secret management** | Azure Key Vault / Docker secrets | Latest | `Web.config` `<appSettings>` (DotPay PIN, SMTP password) | No secrets in source control or `appsettings.json`. Local dev uses `dotnet user-secrets`. |
| **Health checks** | `Microsoft.AspNetCore.Diagnostics.HealthChecks` | .NET 8 built-in | None | Each service exposes `/health/live` and `/health/ready`. Ocelot gateway and Docker `HEALTHCHECK` use these. |
| **API documentation** | FastEndpoints Swagger integration | Built-in | None | Auto-generated OpenAPI 3.0 spec per service. Swagger UI at `/swagger` in development. |
| **Containerisation** | Docker + Docker Compose | 24.x | IIS on Windows Server | Each service is a `FROM mcr.microsoft.com/dotnet/aspnet:8.0` image. `docker-compose.yml` for local dev. Enables deployment to any cloud or on-prem Kubernetes. |

---

## 3. High-Level TO-BE Architecture Diagram

```mermaid
graph TD
    subgraph BrowserLayer["🌐 Browser Layer"]
        User(["👤 Customer / Admin User"])
    end

    subgraph FrontendLayer["Angular Frontend  ── localhost:4200"]
        subgraph ShellApp["🏠 Angular Shell App (port 4200)"]
            AppRouter["App Router\n/products → CatalogMFE\n/cart → CartMFE\n/orders → OrderMFE\n/auth → AuthMFE\n/admin → AdminMFE"]
            AuthInterceptor["JWT Auth Interceptor\nAttaches Bearer token\nHandles 401 → refresh"]
            SharedStore["Shared State\nNgRx / Signals Store\nuser$ · cart$"]
            Bootstrap5["Bootstrap 5\nShared design system\nLoaded once in shell"]
        end

        subgraph MFELayer["📦 Micro-Frontends (Module Federation remotes)"]
            CatalogMFE["catalog-mfe\nport 4201\n./CatalogModule\nProduct list, details\nCategory navigation"]
            CartMFE["cart-mfe\nport 4202\n./CartModule\nCart view\nAdd/remove items"]
            OrderMFE["order-mfe\nport 4203\n./OrderModule\nOrder history\nOrder details"]
            AuthMFE["auth-mfe\nport 4204\n./AuthModule\nLogin · Register\nProfile · Password"]
            AdminMFE["admin-mfe\nport 4205\n./AdminModule\nProduct admin\nOrder admin\nUser admin\nSettings"]
            PaymentMFE["payment-mfe\nport 4206\n./PaymentModule\nPayment method select\nCheckout redirect"]
        end

        AppRouter -->|"loadRemoteModule()"| CatalogMFE
        AppRouter -->|"loadRemoteModule()"| CartMFE
        AppRouter -->|"loadRemoteModule()"| OrderMFE
        AppRouter -->|"loadRemoteModule()"| AuthMFE
        AppRouter -->|"loadRemoteModule()"| AdminMFE
        AppRouter -->|"loadRemoteModule()"| PaymentMFE

        CatalogMFE & CartMFE & OrderMFE & AuthMFE & AdminMFE & PaymentMFE -->|"HttpClient\nBearer token"| AuthInterceptor
        Bootstrap5 -.->|"shared libs"| CatalogMFE & CartMFE & OrderMFE & AuthMFE & AdminMFE & PaymentMFE
        SharedStore -.->|"user$ cart$"| CatalogMFE & CartMFE & OrderMFE & AuthMFE & AdminMFE & PaymentMFE
    end

    User --> ShellApp

    subgraph GatewayLayer["🔀 API Gateway Layer"]
        subgraph OcelotGW["Ocelot API Gateway  ── localhost:5000"]
            OcelotRouter["Route Matching\n/api/catalog/** → :5001\n/api/cart/** → :5002\n/api/orders/** → :5003\n/api/identity/** → :5004\n/api/payment/** → :5005\n/api/settings/** → :5006"]
            JWTMiddleware["JWT Validation\nMiddleware\nHS256 signature\nExpiry check\nRole claims extract"]
            RateLimiter["Rate Limiter\n100 req/min public\n1000 req/min auth"]
            CORSMiddleware["CORS Middleware\nAllow: localhost:4200–4206\nCredentials: true"]
        end
    end

    AuthInterceptor -->|"HTTP + Bearer JWT\nlocalhost:5000/api/..."| OcelotGW
    OcelotRouter --> JWTMiddleware --> RateLimiter --> CORSMiddleware

    subgraph MicroservicesLayer["⚙️ Microservices Layer"]

        subgraph CatalogSvc["📦 CatalogService  ── :5001"]
            CatalogEndpoints["FastEndpoints\nGetAllProductsEndpoint\nGetProductByIdEndpoint\nGetCategoryTreeEndpoint\nCreateProductEndpoint\nUpdateProductEndpoint\nDeleteProductEndpoint\n+ 17 more endpoints"]
            CatalogServices["ICatalogService\nIProductRepository"]
            CatalogCtx["CatalogDbContext\n(EF Core 8)"]
        end
        subgraph CatalogDB["🗄️ CatalogDb"]
            CatalogTables[("Products\nCategories\nSubcategories")]
        end

        subgraph CartSvc["🛒 CartService  ── :5002"]
            CartEndpoints["FastEndpoints\nGetCartEndpoint\nAddItemToCartEndpoint\nUpdateCartItemEndpoint\nRemoveItemFromCartEndpoint\nGetCartItemCountEndpoint\nClearCartEndpoint"]
            CartServices["ICartService\nICartRepository"]
            CartCtx["CartDbContext\n(EF Core 8)"]
        end
        subgraph CartDB["🗄️ CartDb"]
            CartTables[("Carts\nCartLines")]
        end

        subgraph OrderSvc["📋 OrderService  ── :5003"]
            OrderEndpoints["FastEndpoints\nGetUserOrdersEndpoint\nGetOrderByIdEndpoint\nCreateOrderFromCartEndpoint\nUpdateOrderStatusEndpoint\nSendOrderNotificationEndpoint\n+ 6 more endpoints"]
            OrderServices["IOrderService\nIOrderRepository\nIOrderEventPublisher"]
            OrderCtx["OrderDbContext\n(EF Core 8)"]
        end
        subgraph OrderDB["🗄️ OrderDb"]
            OrderTables[("Orders\nOrderAddresses")]
        end

        subgraph IdentitySvc["🔐 IdentityService  ── :5004"]
            IdentityEndpoints["FastEndpoints\nLoginEndpoint\nRegisterEndpoint\nRefreshTokenEndpoint\nLogoutEndpoint\nChangePasswordEndpoint\nGetProfileEndpoint\nUpdateProfileEndpoint\n+ 11 more endpoints"]
            IdentityServices["ITokenService\nIAppUserService"]
            IdentityCtx["AppIdentityDbContext\n(ASP.NET Core Identity)"]
        end
        subgraph IdentityDB["🗄️ IdentityDb"]
            IdentityTables[("AppUsers\nAppRoles\nAspNetUserRoles\nAspNetUserClaims\nAspNetUserLogins\nUserAddresses")]
        end

        subgraph PaymentSvc["💳 PaymentService  ── :5005"]
            PaymentEndpoints["FastEndpoints\nInitiateDotPayPaymentEndpoint\nDotPayCallbackEndpoint\nGetPaymentStatusEndpoint"]
            PaymentServices["IDotPayPaymentService\n(stateless adapter)"]
        end

        subgraph SettingsSvc["⚙️ SettingsService  ── :5006"]
            SettingsEndpoints["FastEndpoints\nGetAllSettingsEndpoint\nUpdateSettingsEndpoint\nGetSettingByKeyEndpoint\nGetDotPayConfigEndpoint\nGetSMTPConfigEndpoint"]
            SettingsServices["ISettingsService\nISettingsRepository"]
            SettingsCtx["SettingsDbContext\n(EF Core 8)"]
        end
        subgraph SettingsDB["🗄️ SettingsDb"]
            SettingsTables[("Settings")]
        end

        CatalogEndpoints --> CatalogServices --> CatalogCtx --> CatalogTables
        CartEndpoints --> CartServices --> CartCtx --> CartTables
        OrderEndpoints --> OrderServices --> OrderCtx --> OrderTables
        IdentityEndpoints --> IdentityServices --> IdentityCtx --> IdentityTables
        PaymentEndpoints --> PaymentServices
        SettingsEndpoints --> SettingsServices --> SettingsCtx --> SettingsTables
    end

    OcelotRouter -->|"/api/catalog/**"| CatalogEndpoints
    OcelotRouter -->|"/api/cart/**"| CartEndpoints
    OcelotRouter -->|"/api/orders/**"| OrderEndpoints
    OcelotRouter -->|"/api/identity/**"| IdentityEndpoints
    OcelotRouter -->|"/api/payment/**"| PaymentEndpoints
    OcelotRouter -->|"/api/settings/**"| SettingsEndpoints

    CartSvc -->|"GET /api/catalog/products/batch"| CatalogSvc
    OrderSvc -->|"GET /api/catalog/products/validate-stock"| CatalogSvc
    OrderSvc -->|"GET /api/cart"| CartSvc
    OrderSvc -->|"DELETE /api/cart"| CartSvc
    PaymentSvc -->|"GET /api/settings/dotpay"| SettingsSvc

    subgraph MessageBroker["📨 Message Broker  ── RabbitMQ (dev) / Azure Service Bus (prod)"]
        PaymentCompletedTopic["payment.completed"]
        OrderCreatedTopic["order.created"]
        StockChangedTopic["catalog.stock-changed"]
    end

    PaymentSvc -->|"publish PaymentCompletedEvent"| PaymentCompletedTopic
    PaymentCompletedTopic -->|"subscribe"| OrderSvc
    OrderSvc -->|"publish OrderCreatedEvent"| OrderCreatedTopic
    OrderCreatedTopic -->|"subscribe"| CatalogSvc
    CatalogSvc -->|"publish StockChangedEvent"| StockChangedTopic
    StockChangedTopic -->|"subscribe"| CartSvc

    DotPayGateway(["🏦 DotPay Payment Gateway\nexternal"])
    PaymentSvc <-->|"HTTPS payment flow\ncallback POST"| DotPayGateway

    subgraph InfraLayer["🏗️ Infrastructure"]
        ProductImages[("Azure Blob Storage\nproducts/ container")]
        KeyVault["Azure Key Vault\nSMTP · DotPay PIN\nJWT signing key · DB strings"]
        SeqDev["Seq  port 5341\n(dev log viewer)"]
        AppInsights["Application Insights\n(production)"]
        DevSQL["SQL Server 2022\nport 1433\nDev: shared instance\nProd: per-service Azure SQL"]
    end

    CatalogSvc -->|"Upload/download images"| ProductImages
    CatalogSvc & CartSvc & OrderSvc & IdentityEndpoints & PaymentSvc & SettingsSvc -->|"Serilog structured logs"| SeqDev
    IdentitySvc & PaymentSvc & SettingsSvc -->|"fetch secrets"| KeyVault
    DevSQL --- CatalogTables & CartTables & OrderTables & IdentityTables & SettingsTables

    classDef service fill:#dbeafe,stroke:#1d4ed8,stroke-width:2px
    classDef db fill:#dcfce7,stroke:#15803d,stroke-width:2px
    classDef frontend fill:#fef9c3,stroke:#a16207,stroke-width:2px
    classDef gateway fill:#fce7f3,stroke:#9d174d,stroke-width:2px
    classDef infra fill:#f3f4f6,stroke:#4b5563,stroke-width:1px
    classDef external fill:#fff7ed,stroke:#c2410c,stroke-width:2px
    classDef broker fill:#ede9fe,stroke:#6d28d9,stroke-width:2px

    class CatalogSvc,CartSvc,OrderSvc,IdentitySvc,PaymentSvc,SettingsSvc service
    class CatalogDB,CartDB,OrderDB,IdentityDB,SettingsDB db
    class ShellApp,MFELayer,CatalogMFE,CartMFE,OrderMFE,AuthMFE,AdminMFE,PaymentMFE frontend
    class OcelotGW,JWTMiddleware,OcelotRouter gateway
    class InfraLayer,ProductImages,KeyVault,SeqDev,AppInsights,DevSQL infra
    class DotPayGateway,User external
    class MessageBroker,PaymentCompletedTopic,OrderCreatedTopic,StockChangedTopic broker
```

---

## 4. Detailed Component Architecture

### 4.1 Angular Shell + MFE Architecture

#### MFE Routing Table

| Route | MFE | Exposed Module | Remote Entry URL (dev) | Lazy Load |
|-------|-----|----------------|------------------------|-----------|
| `/` | catalog-mfe | `./CatalogModule` | `http://localhost:4201/remoteEntry.js` | Yes |
| `/products` | catalog-mfe | `./CatalogModule` | `http://localhost:4201/remoteEntry.js` | Yes |
| `/products/:id` | catalog-mfe | `./CatalogModule` | `http://localhost:4201/remoteEntry.js` | Yes |
| `/categories/:id` | catalog-mfe | `./CatalogModule` | `http://localhost:4201/remoteEntry.js` | Yes |
| `/cart` | cart-mfe | `./CartModule` | `http://localhost:4202/remoteEntry.js` | Yes |
| `/orders` | order-mfe | `./OrderModule` | `http://localhost:4203/remoteEntry.js` | Yes |
| `/orders/:id` | order-mfe | `./OrderModule` | `http://localhost:4203/remoteEntry.js` | Yes |
| `/auth/login` | auth-mfe | `./AuthModule` | `http://localhost:4204/remoteEntry.js` | Yes |
| `/auth/register` | auth-mfe | `./AuthModule` | `http://localhost:4204/remoteEntry.js` | Yes |
| `/auth/profile` | auth-mfe | `./AuthModule` | `http://localhost:4204/remoteEntry.js` | Yes |
| `/auth/change-password` | auth-mfe | `./AuthModule` | `http://localhost:4204/remoteEntry.js` | Yes |
| `/admin` | admin-mfe | `./AdminModule` | `http://localhost:4205/remoteEntry.js` | Yes |
| `/admin/products` | admin-mfe | `./AdminModule` | `http://localhost:4205/remoteEntry.js` | Yes |
| `/admin/orders` | admin-mfe | `./AdminModule` | `http://localhost:4205/remoteEntry.js` | Yes |
| `/admin/users` | admin-mfe | `./AdminModule` | `http://localhost:4205/remoteEntry.js` | Yes |
| `/admin/settings` | admin-mfe | `./AdminModule` | `http://localhost:4205/remoteEntry.js` | Yes |
| `/payment` | payment-mfe | `./PaymentModule` | `http://localhost:4206/remoteEntry.js` | Yes |

#### Angular Shell + MFE Architecture Diagram

```mermaid
graph TD
    subgraph Shell["🏠 Angular Shell App  ── localhost:4200"]
        AppModule["AppModule\napp.module.ts"]
        AppRouter["AppRoutingModule\nRoutes with loadRemoteModule()"]
        AppComponent["AppComponent\nNavbar · cart-badge · router-outlet"]

        subgraph SharedInShell["Shared in Shell (singletons)"]
            AuthService_sh["AuthService\nJWT in memory\nRefresh via HttpOnly cookie"]
            CartStateService["CartStateService\nItems count signal"]
            JWTInterceptor["JwtInterceptor\n(HTTP_INTERCEPTORS)\nAttach Bearer header\nCatch 401 → refresh"]
            AuthGuard["AuthGuard / AdminGuard\nCanActivate"]
            SharedNgMods["SharedModule\nCommonModule · FormsModule\nReactiveFormsModule\nBootstrap 5 wrappers"]
        end

        AppModule --> AppRouter --> AppComponent --> SharedInShell
    end

    subgraph ModFed["Webpack 5 Module Federation"]
        RemoteCatalog["remoteEntry.js\ncatalog-mfe  :4201"]
        RemoteCart["remoteEntry.js\ncart-mfe  :4202"]
        RemoteOrder["remoteEntry.js\norder-mfe  :4203"]
        RemoteAuth["remoteEntry.js\nauth-mfe  :4204"]
        RemoteAdmin["remoteEntry.js\nadmin-mfe  :4205"]
        RemotePayment["remoteEntry.js\npayment-mfe  :4206"]
    end

    AppRouter -->|"loadRemoteModule('./CatalogModule')"| RemoteCatalog
    AppRouter -->|"loadRemoteModule('./CartModule')"| RemoteCart
    AppRouter -->|"loadRemoteModule('./OrderModule')"| RemoteOrder
    AppRouter -->|"loadRemoteModule('./AuthModule')"| RemoteAuth
    AppRouter -->|"loadRemoteModule('./AdminModule')"| RemoteAdmin
    AppRouter -->|"loadRemoteModule('./PaymentModule')"| RemotePayment

    subgraph SharedDeps["Shared Dependencies (Module Federation 'shared' config)"]
        SharedAngular["@angular/core · @angular/common\n@angular/router · @angular/forms\nsingleton: true  strictVersion: true"]
        SharedBootstrap["bootstrap@5  singleton: true"]
        SharedRxJS["rxjs  singleton: true"]
    end

    RemoteCatalog & RemoteCart & RemoteOrder & RemoteAuth & RemoteAdmin & RemotePayment -.->|"federated singletons"| SharedDeps

    subgraph CatalogMFEDetail["catalog-mfe internals"]
        ProductListComp["ProductListComponent\n← HomeController.Index Razor view"]
        ProductDetailComp["ProductDetailComponent\n← ProductController.Details"]
        CategoryViewComp["CategoryViewComponent\n← CategoryController.Details"]
        NavCategoryComp["NavCategoryComponent\n← HomeController.NavList partial"]
        CatalogApiSvc["CatalogApiService\nGET /api/catalog/products\nGET /api/catalog/categories"]
    end
    RemoteCatalog --> CatalogMFEDetail

    subgraph AuthMFEDetail["auth-mfe internals"]
        LoginComp["LoginComponent\n← AccountController.Login"]
        RegisterComp["RegisterComponent\n← AccountController.Create"]
        ProfileComp["ProfileComponent\n← AccountController.Index"]
        AuthApiSvc["AuthApiService\nPOST /api/identity/auth/login\nPOST /api/identity/auth/refresh"]
    end
    RemoteAuth --> AuthMFEDetail

    classDef shell fill:#fef9c3,stroke:#a16207,stroke-width:2px
    classDef mfe fill:#dbeafe,stroke:#1d4ed8,stroke-width:1px
    classDef shared fill:#f3f4f6,stroke:#6b7280,stroke-width:1px,stroke-dasharray:5

    class Shell,AppModule,AppRouter,AppComponent shell
    class RemoteCatalog,RemoteCart,RemoteOrder,RemoteAuth,RemoteAdmin,RemotePayment mfe
    class SharedDeps,SharedAngular,SharedBootstrap,SharedRxJS shared
```

---

### 4.2 API Gateway Routing Table

| Upstream Path | HTTP Methods | Downstream Service | Downstream Port | Auth Required | Rate Limit | Notes |
|--------------|-------------|-------------------|-----------------|---------------|------------|-------|
| `/api/catalog/products/{everything}` | GET | CatalogService | 5001 | No (public) | 100/min | Public product browsing |
| `/api/catalog/products/{everything}` | POST, PUT, DELETE | CatalogService | 5001 | Yes (Staff/Admin) | 50/min | Admin product management |
| `/api/catalog/categories/{everything}` | GET | CatalogService | 5001 | No (public) | 100/min | Public category browsing |
| `/api/catalog/categories/{everything}` | POST, PUT, DELETE | CatalogService | 5001 | Yes (Admin) | 50/min | Admin category management |
| `/api/catalog/subcategories/{everything}` | GET, POST, PUT, DELETE | CatalogService | 5001 | Partial | 100/min | GET public, write = Admin |
| `/api/cart/{everything}` | GET, POST, PUT, DELETE | CartService | 5002 | Yes | 200/min | Cart requires authentication |
| `/api/orders/{everything}` | GET, POST | OrderService | 5003 | Yes | 50/min | User order history + checkout |
| `/api/admin/orders/{everything}` | GET, PUT | OrderService | 5003 | Yes (Admin/Staff) | 100/min | Admin order management |
| `/api/identity/auth/{everything}` | POST | IdentityService | 5004 | No | 20/min | Login, register, refresh (rate-limited) |
| `/api/identity/account/{everything}` | GET, PUT | IdentityService | 5004 | Yes | 100/min | User profile management |
| `/api/admin/users/{everything}` | GET, POST, PUT, DELETE | IdentityService | 5004 | Yes (Admin) | 100/min | Admin user management |
| `/api/admin/roles/{everything}` | GET, POST, PUT, DELETE | IdentityService | 5004 | Yes (Admin) | 100/min | Admin role management |
| `/api/payment/initiate` | POST | PaymentService | 5005 | Yes | 20/min | Initiate DotPay payment |
| `/api/payment/dotpay/callback` | POST | PaymentService | 5005 | No (DotPay server) | None | IP allowlist instead of JWT |
| `/api/payment/{everything}` | GET | PaymentService | 5005 | Yes | 50/min | Payment status |
| `/api/settings/{everything}` | GET, PUT | SettingsService | 5006 | Yes (Admin) | 50/min | Read/update settings |
| `/health` | GET | Ocelot self | 5000 | No | None | Gateway health check |

**`ocelot.json` sample:**
```json
{
  "Routes": [
    {
      "UpstreamPathTemplate": "/api/catalog/{everything}",
      "UpstreamHttpMethod": [ "GET" ],
      "DownstreamPathTemplate": "/api/catalog/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [
        { "Host": "catalogservice", "Port": 80 }
      ],
      "RateLimitOptions": {
        "EnableRateLimiting": true,
        "Period": "1m",
        "Limit": 100
      }
    },
    {
      "UpstreamPathTemplate": "/api/identity/auth/{everything}",
      "UpstreamHttpMethod": [ "POST" ],
      "DownstreamPathTemplate": "/api/identity/auth/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [
        { "Host": "identityservice", "Port": 80 }
      ],
      "RateLimitOptions": {
        "EnableRateLimiting": true,
        "Period": "1m",
        "Limit": 20
      }
    }
  ],
  "GlobalConfiguration": {
    "BaseUrl": "http://localhost:5000"
  }
}
```

---

### 4.3 Microservice Internal Architecture

#### CatalogService Internal Structure

```mermaid
graph TD
    subgraph CatalogServiceInternal["CatalogService  ── :5001"]
        subgraph EndpointLayer["FastEndpoints Layer"]
            EP1["GetAllProductsEndpoint\nGET /api/catalog/products"]
            EP2["GetProductByIdEndpoint\nGET /api/catalog/products/{id}"]
            EP3["SearchProductsEndpoint\nGET /api/catalog/products/search"]
            EP4["GetProductBatchEndpoint\nGET /api/catalog/products/batch"]
            EP5["CreateProductEndpoint\nPOST /api/catalog/products [Admin/Staff]"]
            EP6["UpdateProductEndpoint\nPUT /api/catalog/products/{id}"]
            EP7["DeleteProductEndpoint\nDELETE /api/catalog/products/{id}"]
            EP8["GetCategoryTreeEndpoint\nGET /api/catalog/categories/tree"]
            EP9["GetAllCategoriesEndpoint\nGET /api/catalog/categories"]
            EP10["CreateCategoryEndpoint\nPOST /api/catalog/categories"]
            EP11["UpdateCategoryEndpoint\nPUT /api/catalog/categories/{id}"]
            EP12["DeleteCategoryEndpoint\nDELETE /api/catalog/categories/{id}"]
            EP13["GetSubcategoriesByCategoryEndpoint\nGET /api/catalog/categories/{id}/subcategories"]
            EP14["CreateSubcategoryEndpoint\nPOST /api/catalog/subcategories"]
            EP15["UpdateSubcategoryEndpoint\nPUT /api/catalog/subcategories/{id}"]
            EP16["UploadProductImageEndpoint\nPOST /api/catalog/products/{id}/image"]
            EP17["ValidateStockEndpoint\nPOST /api/catalog/products/validate-stock"]
            EP18["ReserveStockEndpoint\nPOST /api/catalog/products/reserve-stock"]
            EP19["ReleaseStockEndpoint\nPOST /api/catalog/products/release-stock"]
        end

        subgraph ValidatorLayer["FluentValidation Validators"]
            V1["CreateProductValidator\nName NotEmpty MaxLen 200\nPrice GreaterThan 0\nStock ≥ 0 · CategoryID exists"]
            V2["UpdateProductValidator\nSame as Create + ID must exist"]
            V3["CreateCategoryValidator\nName NotEmpty MaxLen 50"]
            V4["SearchProductsValidator\nPageNumber ≥ 1 · PageSize 1–50"]
        end

        subgraph ServiceLayer["Service Layer"]
            IS1["ICatalogService\nGetProductsAsync()\nGetProductByIdAsync()\nCreateProductAsync()\nValidateStockAsync()\nReserveStockAsync()"]
            S1["CatalogService\nimplements ICatalogService\nBusiness logic + Stock mgmt"]
            IS2["IBlobStorageService\nUploadImageAsync()\nGetImageUrlAsync()"]
            S2["AzureBlobStorageService\nReplaces Products.ImageData byte[]"]
        end

        subgraph RepoLayer["Repository Layer"]
            IR1["IProductRepository\nGetAllAsync() · GetByIdAsync()\nGetBatchAsync() · CreateAsync()\nUpdateAsync() · DeleteAsync()"]
            R1["ProductRepository\nEF Core implementation"]
            IR2["ICategoryRepository"]
            R2["CategoryRepository"]
            IR3["ISubcategoryRepository"]
            R3["SubcategoryRepository"]
        end

        subgraph DbContextLayer["EF Core Layer"]
            DbCtx["CatalogDbContext : DbContext\nDbSet Products\nDbSet Categories\nDbSet Subcategories\nFluent API config"]
        end

        EP1 & EP2 & EP3 & EP4 & EP5 & EP6 & EP7 --> IS1
        EP8 & EP9 & EP10 & EP11 & EP12 & EP13 & EP14 & EP15 --> IS1
        EP16 --> IS2
        V1 & V2 & V3 & V4 -.->|"auto-invoked by FastEndpoints"| EP5 & EP6 & EP10 & EP3

        IS1 --> S1 --> IR1 --> R1 --> DbCtx
        S1 --> IS2 --> S2
        IR2 --> R2 --> DbCtx
        IR3 --> R3 --> DbCtx
    end

    subgraph CatalogDB_int["CatalogDb  (SQL Server)"]
        Products_t[("Products\nID · Name · Description · Price\nNumberInStock · ImageUrl\nCategoryID · SubcategoryID")]
        Categories_t[("Categories\nID · Name · Description")]
        Subcategories_t[("Subcategories\nID · Name · Description · CategoryID")]
    end

    DbCtx --> Products_t & Categories_t & Subcategories_t
```

**CatalogService Layer Table:**

| Layer | Class / Interface | Responsibility |
|-------|------------------|----------------|
| Endpoint | `GetAllProductsEndpoint` | `GET /api/catalog/products` — paged product list |
| Endpoint | `GetProductByIdEndpoint` | `GET /api/catalog/products/{id}` — product details |
| Endpoint | `GetProductBatchEndpoint` | `GET /api/catalog/products/batch?ids=1,2,3` — bulk fetch for CartService |
| Endpoint | `SearchProductsEndpoint` | `GET /api/catalog/products/search?q=&categoryId=` |
| Endpoint | `CreateProductEndpoint` | `POST /api/catalog/products` — admin create |
| Endpoint | `UpdateProductEndpoint` | `PUT /api/catalog/products/{id}` — admin update |
| Endpoint | `DeleteProductEndpoint` | `DELETE /api/catalog/products/{id}` — admin delete |
| Endpoint | `UploadProductImageEndpoint` | `POST /api/catalog/products/{id}/image` — blob storage upload |
| Endpoint | `ValidateStockEndpoint` | `POST /api/catalog/products/validate-stock` — internal: called by OrderService |
| Endpoint | `ReserveStockEndpoint` | `POST /api/catalog/products/reserve-stock` — internal: called by OrderService |
| Endpoint | `GetCategoryTreeEndpoint` | `GET /api/catalog/categories/tree` — replaces `HomeController.NavList` partial |
| Validator | `CreateProductValidator` | Name not empty MaxLen 200; Price > 0; Stock ≥ 0; CategoryID exists |
| Validator | `UpdateProductValidator` | Same as Create + ID must exist |
| Validator | `CreateCategoryValidator` | Name not empty MaxLen 50 |
| Validator | `SearchProductsValidator` | PageNumber ≥ 1; PageSize 1–50 |
| Service | `ICatalogService` | Business logic contract |
| Service | `CatalogService` | Coordinates repo + blob storage; enforces stock rules |
| Service | `IBlobStorageService` | Product image storage contract |
| Service | `AzureBlobStorageService` | Azure Blob Storage implementation; replaces `Product.ImageData byte[]` |
| Repository | `IProductRepository` | Data access contract (CRUD + batch) |
| Repository | `ProductRepository` | EF Core 8 implementation |
| Repository | `ICategoryRepository` | Category data access |
| Repository | `CategoryRepository` | EF Core 8 implementation |
| DbContext | `CatalogDbContext` | Owns `Products`, `Categories`, `Subcategories` tables |
| Mapping | `CatalogMappingConfig` | Mapster: `Product → ProductDto`, `Category → CategoryDto` |

---

#### IdentityService Layer Table

| Layer | Class / Interface | Responsibility |
|-------|------------------|----------------|
| Endpoint | `LoginEndpoint` | `POST /api/identity/auth/login` — validates credentials, issues JWT + refresh cookie |
| Endpoint | `RegisterEndpoint` | `POST /api/identity/auth/register` — creates `AppUser` via `UserManager` |
| Endpoint | `RefreshTokenEndpoint` | `POST /api/identity/auth/refresh` — validates HttpOnly refresh cookie, issues new JWT |
| Endpoint | `LogoutEndpoint` | `POST /api/identity/auth/logout` — revokes refresh token, clears cookie |
| Endpoint | `ChangePasswordEndpoint` | `PUT /api/identity/account/change-password` |
| Endpoint | `GetProfileEndpoint` | `GET /api/identity/account/profile` |
| Endpoint | `UpdateProfileEndpoint` | `PUT /api/identity/account/profile` |
| Endpoint | `GetUserAddressEndpoint` | `GET /api/identity/account/address` |
| Endpoint | `UpdateUserAddressEndpoint` | `PUT /api/identity/account/address` |
| Endpoint | `GetAllUsersAdminEndpoint` | `GET /api/admin/users` — paged user list |
| Endpoint | `UpdateUserAdminEndpoint` | `PUT /api/admin/users/{id}` |
| Endpoint | `DeleteUserEndpoint` | `DELETE /api/admin/users/{id}` |
| Endpoint | `GetAllRolesEndpoint` | `GET /api/admin/roles` |
| Endpoint | `CreateRoleEndpoint` | `POST /api/admin/roles` |
| Endpoint | `AssignRoleEndpoint` | `POST /api/admin/users/{id}/roles` |
| Validator | `LoginValidator` | Email format; Password not empty |
| Validator | `RegisterValidator` | Email not taken; Password complexity; Name MaxLen 100 |
| Service | `ITokenService` | JWT generation + refresh token management |
| Service | `JwtTokenService` | Creates HS256 JWT with `sub`, `email`, `role`, `exp` claims |
| Service | `IAppUserService` | User CRUD wrapping ASP.NET Core Identity |
| Service | `AppUserService` | Delegates to `UserManager<AppUser>` and `SignInManager<AppUser>` |
| DbContext | `AppIdentityDbContext` | Extends `IdentityDbContext<AppUser, AppRole, string>`; owns all Identity tables + `UserAddresses` |

---

#### OrderService Layer Table

| Layer | Class / Interface | Responsibility |
|-------|------------------|----------------|
| Endpoint | `GetUserOrdersEndpoint` | `GET /api/orders` — paged user order history |
| Endpoint | `GetOrderByIdEndpoint` | `GET /api/orders/{id}` — order details |
| Endpoint | `CreateOrderFromCartEndpoint` | `POST /api/orders/checkout` — full checkout orchestration saga |
| Endpoint | `ConfirmOrderPaymentEndpoint` | `PUT /api/orders/{id}/payment` — called after payment confirmation |
| Endpoint | `GetAllOrdersAdminEndpoint` | `GET /api/admin/orders` — paged admin order list |
| Endpoint | `UpdateOrderStatusEndpoint` | `PUT /api/admin/orders/{id}` — admin status update |
| Endpoint | `SendOrderNotificationEndpoint` | `POST /api/admin/orders/{id}/notify` — triggers email notification |
| Service | `IOrderService` | Order business logic |
| Service | `OrderService` | Checkout saga: validate stock → reserve → create order → clear cart → initiate payment |
| Service | `IOrderEventHandler` | Subscribes to `PaymentCompletedEvent` from message broker |
| Client | `ICatalogServiceClient` | HTTP client to CatalogService |
| Client | `ICartServiceClient` | HTTP client to CartService |
| Client | `IPaymentServiceClient` | HTTP client to PaymentService |
| DbContext | `OrderDbContext` | Owns `Orders`, `OrderAddresses` tables |

---

### 4.4 Authentication Flow

```mermaid
sequenceDiagram
    participant Browser
    participant AngularShell as Angular Shell (Auth Interceptor)
    participant AuthMFE as auth-mfe (LoginComponent)
    participant OcelotGW as Ocelot Gateway :5000
    participant IdentitySvc as IdentityService :5004
    participant CatalogSvc as CatalogService :5001

    rect rgb(219, 234, 254)
        Note over Browser, IdentitySvc: ① INITIAL LOGIN FLOW
        Browser->>AngularShell: Navigate to /auth/login
        AngularShell->>AuthMFE: loadRemoteModule('./AuthModule')
        Browser->>AuthMFE: Submit { email, password }
        AuthMFE->>OcelotGW: POST /api/identity/auth/login (no auth header)
        OcelotGW->>IdentitySvc: POST /api/identity/auth/login (rate-limited: 20/min)
        IdentitySvc->>IdentitySvc: UserManager.FindByEmailAsync()<br/>SignInManager.CheckPasswordAsync()
        IdentitySvc->>IdentitySvc: Generate JWT (15min) HS256 signed<br/>Generate RefreshToken (7 days) stored as hash
        IdentitySvc-->>OcelotGW: 200 OK { accessToken, expiresIn: 900 }<br/>Set-Cookie: refreshToken=xxx; HttpOnly; Secure; SameSite=Strict
        OcelotGW-->>AuthMFE: 200 OK (forwards response + cookie)
        AngularShell->>AngularShell: Store JWT in memory (NgRx/Signal — NOT localStorage)<br/>Schedule refresh at t-60s before expiry
        AngularShell-->>Browser: Redirect to /products · Show user name in navbar
    end

    rect rgb(220, 252, 231)
        Note over Browser, CatalogSvc: ② AUTHENTICATED REQUEST FLOW
        Browser->>AngularShell: Navigate to /admin/products
        AngularShell->>AngularShell: AdminGuard: checks role='Administrators' in JWT claims
        AngularShell->>OcelotGW: GET /api/catalog/products<br/>Authorization: Bearer eyJhbG...
        OcelotGW->>OcelotGW: Verify HS256 signature · Check exp · Extract role claims
        OcelotGW->>CatalogSvc: GET /api/catalog/products (forwarded with Bearer token)
        CatalogSvc->>CatalogSvc: Validate role from JWT claims (no DB lookup)
        CatalogSvc-->>OcelotGW: 200 OK { products, totalCount, page }
        OcelotGW-->>AngularShell: 200 OK
        AngularShell-->>Browser: Render ProductListComponent
    end

    rect rgb(254, 243, 199)
        Note over Browser, IdentitySvc: ③ TOKEN REFRESH FLOW (silent)
        AngularShell->>AngularShell: JWT expiry timer fires (t-60s)<br/>OR JwtInterceptor catches 401
        AngularShell->>OcelotGW: POST /api/identity/auth/refresh<br/>Cookie: refreshToken=xxx (HttpOnly, auto-sent)
        OcelotGW->>IdentitySvc: POST /api/identity/auth/refresh
        IdentitySvc->>IdentitySvc: Validate refresh token hash · Check not revoked
        IdentitySvc->>IdentitySvc: Issue new JWT · Rotate refresh token (old revoked)
        IdentitySvc-->>OcelotGW: 200 OK { accessToken: new JWT }<br/>Set-Cookie: refreshToken=yyy (rotated)
        OcelotGW-->>AngularShell: 200 OK
        AngularShell->>AngularShell: Replace JWT in memory · Reschedule refresh
    end

    rect rgb(254, 226, 226)
        Note over Browser, IdentitySvc: ④ LOGOUT FLOW
        Browser->>AngularShell: Click "Log Out"
        AngularShell->>OcelotGW: POST /api/identity/auth/logout<br/>Authorization: Bearer eyJhbG...<br/>Cookie: refreshToken=xxx
        OcelotGW->>IdentitySvc: POST /api/identity/auth/logout
        IdentitySvc->>IdentitySvc: Revoke refresh token in DB
        IdentitySvc-->>OcelotGW: 200 OK  Set-Cookie: refreshToken=; Max-Age=0
        OcelotGW-->>AngularShell: 200 OK
        AngularShell->>AngularShell: Clear JWT from memory · Cancel refresh timer
        AngularShell-->>Browser: Redirect to /auth/login
    end
```

---

## 5. Infrastructure Architecture

### 5.1 Docker Compose Structure

```yaml
# filepath: docker-compose.yml
version: "3.9"

networks:
  eshop-network:
    driver: bridge

volumes:
  sqlserver-data:
  rabbitmq-data:
  seq-data:
  blob-data:

services:

  # ── ANGULAR FRONTEND ──────────────────────────

  angular-shell:
    build:
      context: ./frontend/shell
      dockerfile: Dockerfile
    ports:
      - "4200:80"
    depends_on:
      - ocelot-gateway
    networks:
      - eshop-network

  catalog-mfe:
    build: { context: ./frontend/catalog-mfe, dockerfile: Dockerfile }
    ports: ["4201:80"]
    networks: [eshop-network]

  cart-mfe:
    build: { context: ./frontend/cart-mfe, dockerfile: Dockerfile }
    ports: ["4202:80"]
    networks: [eshop-network]

  order-mfe:
    build: { context: ./frontend/order-mfe, dockerfile: Dockerfile }
    ports: ["4203:80"]
    networks: [eshop-network]

  auth-mfe:
    build: { context: ./frontend/auth-mfe, dockerfile: Dockerfile }
    ports: ["4204:80"]
    networks: [eshop-network]

  admin-mfe:
    build: { context: ./frontend/admin-mfe, dockerfile: Dockerfile }
    ports: ["4205:80"]
    networks: [eshop-network]

  payment-mfe:
    build: { context: ./frontend/payment-mfe, dockerfile: Dockerfile }
    ports: ["4206:80"]
    networks: [eshop-network]

  # ── API GATEWAY ────────────────────────────────

  ocelot-gateway:
    build:
      context: ./backend/OcelotGateway
      dockerfile: Dockerfile
    ports:
      - "5000:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - Jwt__SecretKey=${JWT_SECRET_KEY}
      - Jwt__Issuer=eshop-identity
      - Jwt__Audience=eshop-clients
    volumes:
      - ./backend/OcelotGateway/ocelot.Development.json:/app/ocelot.json:ro
    depends_on:
      catalog-service: { condition: service_healthy }
      cart-service: { condition: service_healthy }
      order-service: { condition: service_healthy }
      identity-service: { condition: service_healthy }
      payment-service: { condition: service_healthy }
      settings-service: { condition: service_healthy }
    networks:
      - eshop-network
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:80/health"]
      interval: 15s
      timeout: 5s
      retries: 5

  # ── MICROSERVICES ──────────────────────────────

  catalog-service:
    build:
      context: ./backend/CatalogService
      dockerfile: Dockerfile
    ports:
      - "5001:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - ConnectionStrings__CatalogDb=Server=sqlserver,1433;Database=CatalogDb;User Id=sa;Password=${SA_PASSWORD};TrustServerCertificate=true
      - BlobStorage__ConnectionString=${BLOB_STORAGE_CONNECTION}
      - BlobStorage__ContainerName=products
      - Jwt__SecretKey=${JWT_SECRET_KEY}
      - Serilog__SeqUrl=http://seq:5341
    depends_on:
      sqlserver: { condition: service_healthy }
    networks:
      - eshop-network
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:80/health/live"]
      interval: 15s
      timeout: 5s
      retries: 5
      start_period: 30s

  cart-service:
    build:
      context: ./backend/CartService
      dockerfile: Dockerfile
    ports:
      - "5002:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - ConnectionStrings__CartDb=Server=sqlserver,1433;Database=CartDb;User Id=sa;Password=${SA_PASSWORD};TrustServerCertificate=true
      - ServiceUrls__CatalogService=http://catalog-service:80
      - Jwt__SecretKey=${JWT_SECRET_KEY}
      - Serilog__SeqUrl=http://seq:5341
    depends_on:
      sqlserver: { condition: service_healthy }
      catalog-service: { condition: service_healthy }
    networks:
      - eshop-network
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:80/health/live"]
      interval: 15s
      timeout: 5s
      retries: 5
      start_period: 30s

  order-service:
    build:
      context: ./backend/OrderService
      dockerfile: Dockerfile
    ports:
      - "5003:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - ConnectionStrings__OrderDb=Server=sqlserver,1433;Database=OrderDb;User Id=sa;Password=${SA_PASSWORD};TrustServerCertificate=true
      - ServiceUrls__CatalogService=http://catalog-service:80
      - ServiceUrls__CartService=http://cart-service:80
      - ServiceUrls__PaymentService=http://payment-service:80
      - MessageBroker__Host=rabbitmq
      - MessageBroker__Username=guest
      - MessageBroker__Password=${RABBITMQ_PASSWORD}
      - Jwt__SecretKey=${JWT_SECRET_KEY}
      - Serilog__SeqUrl=http://seq:5341
    depends_on:
      sqlserver: { condition: service_healthy }
      rabbitmq: { condition: service_healthy }
      catalog-service: { condition: service_healthy }
      cart-service: { condition: service_healthy }
    networks:
      - eshop-network
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:80/health/live"]
      interval: 15s
      retries: 5
      start_period: 30s

  identity-service:
    build:
      context: ./backend/IdentityService
      dockerfile: Dockerfile
    ports:
      - "5004:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - ConnectionStrings__IdentityDb=Server=sqlserver,1433;Database=IdentityDb;User Id=sa;Password=${SA_PASSWORD};TrustServerCertificate=true
      - Jwt__SecretKey=${JWT_SECRET_KEY}
      - Jwt__Issuer=eshop-identity
      - Jwt__Audience=eshop-clients
      - Jwt__AccessTokenExpiryMinutes=15
      - Jwt__RefreshTokenExpiryDays=7
      - Email__SmtpHost=${SMTP_HOST}
      - Email__SmtpPort=${SMTP_PORT}
      - Email__Username=${SMTP_USERNAME}
      - Email__Password=${SMTP_PASSWORD}
      - Serilog__SeqUrl=http://seq:5341
    depends_on:
      sqlserver: { condition: service_healthy }
    networks:
      - eshop-network
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:80/health/live"]
      interval: 15s
      retries: 5
      start_period: 30s

  payment-service:
    build:
      context: ./backend/PaymentService
      dockerfile: Dockerfile
    ports:
      - "5005:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - ServiceUrls__SettingsService=http://settings-service:80
      - MessageBroker__Host=rabbitmq
      - MessageBroker__Username=guest
      - MessageBroker__Password=${RABBITMQ_PASSWORD}
      - Jwt__SecretKey=${JWT_SECRET_KEY}
      - Serilog__SeqUrl=http://seq:5341
    depends_on:
      rabbitmq: { condition: service_healthy }
      settings-service: { condition: service_healthy }
    networks:
      - eshop-network
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:80/health/live"]
      interval: 15s
      retries: 3

  settings-service:
    build:
      context: ./backend/SettingsService
      dockerfile: Dockerfile
    ports:
      - "5006:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - ConnectionStrings__SettingsDb=Server=sqlserver,1433;Database=SettingsDb;User Id=sa;Password=${SA_PASSWORD};TrustServerCertificate=true
      - Jwt__SecretKey=${JWT_SECRET_KEY}
      - Serilog__SeqUrl=http://seq:5341
    depends_on:
      sqlserver: { condition: service_healthy }
    networks:
      - eshop-network
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:80/health/live"]
      interval: 15s
      retries: 3

  # ── INFRASTRUCTURE ─────────────────────────────

  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    ports:
      - "1433:1433"
    environment:
      - ACCEPT_EULA=Y
      - SA_PASSWORD=${SA_PASSWORD}
      - MSSQL_PID=Developer
    volumes:
      - sqlserver-data:/var/opt/mssql
    networks:
      - eshop-network
    healthcheck:
      test: ["CMD-SHELL", "/opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P ${SA_PASSWORD} -Q 'SELECT 1'"]
      interval: 15s
      timeout: 10s
      retries: 10
      start_period: 30s

  rabbitmq:
    image: rabbitmq:3.12-management-alpine
    ports:
      - "5672:5672"
      - "15672:15672"
    environment:
      - RABBITMQ_DEFAULT_USER=guest
      - RABBITMQ_DEFAULT_PASS=${RABBITMQ_PASSWORD}
    volumes:
      - rabbitmq-data:/var/lib/rabbitmq
    networks:
      - eshop-network
    healthcheck:
      test: ["CMD", "rabbitmq-diagnostics", "ping"]
      interval: 15s
      retries: 5

  seq:
    image: datalust/seq:latest
    ports:
      - "5341:80"
    environment:
      - ACCEPT_EULA=Y
    volumes:
      - seq-data:/data
    networks:
      - eshop-network

  # Local Azure Blob Storage emulator (replaces Products.ImageData binary column)
  azurite:
    image: mcr.microsoft.com/azure-storage/azurite:latest
    ports:
      - "10000:10000"
      - "10001:10001"
    volumes:
      - blob-data:/data
    command: "azurite --blobHost 0.0.0.0 --queueHost 0.0.0.0"
    networks:
      - eshop-network
```

**`.env.example` (commit this; never commit `.env`):**
```bash
SA_PASSWORD=YourStrong!Passw0rd
JWT_SECRET_KEY=your-256-bit-secret-minimum-32-chars-long
RABBITMQ_PASSWORD=guest
SMTP_HOST=smtp.example.com
SMTP_PORT=587
SMTP_USERNAME=notifications@eshop.com
SMTP_PASSWORD=your-smtp-password
BLOB_STORAGE_CONNECTION=DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=...;BlobEndpoint=http://azurite:10000/devstoreaccount1
```

---

### 5.2 Port Allocation Table

| Service | Local Dev Port | Docker Internal Port | Base Image | Notes |
|---------|---------------|----------------------|------------|-------|
| **Angular Shell** | 4200 | 80 | `node:20-alpine` + `nginx:alpine` | Host app; loads all MFEs |
| **catalog-mfe** | 4201 | 80 | `node:20-alpine` + `nginx:alpine` | `remoteEntry.js` served here |
| **cart-mfe** | 4202 | 80 | `node:20-alpine` + `nginx:alpine` | `remoteEntry.js` served here |
| **order-mfe** | 4203 | 80 | `node:20-alpine` + `nginx:alpine` | `remoteEntry.js` served here |
| **auth-mfe** | 4204 | 80 | `node:20-alpine` + `nginx:alpine` | `remoteEntry.js` served here |
| **admin-mfe** | 4205 | 80 | `node:20-alpine` + `nginx:alpine` | `remoteEntry.js` served here |
| **payment-mfe** | 4206 | 80 | `node:20-alpine` + `nginx:alpine` | `remoteEntry.js` served here |
| **Ocelot Gateway** | 5000 | 80 | `dotnet/aspnet:8.0` | Single API entry — exposed to browser |
| **CatalogService** | 5001 | 80 | `dotnet/aspnet:8.0` | Internal only |
| **CartService** | 5002 | 80 | `dotnet/aspnet:8.0` | Internal only |
| **OrderService** | 5003 | 80 | `dotnet/aspnet:8.0` | Internal only |
| **IdentityService** | 5004 | 80 | `dotnet/aspnet:8.0` | Internal only; issues JWT tokens |
| **PaymentService** | 5005 | 80 | `dotnet/aspnet:8.0` | DotPay callback must be internet-accessible in prod |
| **SettingsService** | 5006 | 80 | `dotnet/aspnet:8.0` | Internal only |
| **SQL Server** | 1433 | 1433 | `mssql/server:2022-latest` | Dev: shared; Prod: separate Azure SQL per service |
| **RabbitMQ AMQP** | 5672 | 5672 | `rabbitmq:3.12-management-alpine` | Message broker |
| **RabbitMQ UI** | 15672 | 15672 | (same image) | Management console — dev only |
| **Seq (log viewer)** | 5341 | 80 | `datalust/seq:latest` | Structured log UI — dev only |
| **Azurite Blob** | 10000 | 10000 | `azure-storage/azurite` | Local blob storage emulator — dev only |

---

### 5.3 CI/CD Pipeline Per Service

Each service has an **independent pipeline** triggered only when files in its folder change.

```mermaid
graph LR
    subgraph Trigger["🔀 Trigger"]
        Push["git push to main"]
        PathFilter["paths:\n'backend/CatalogService/**'"]
    end

    subgraph Pipeline["⚙️ CatalogService Pipeline"]
        Checkout["actions/checkout@v4"]
        SetupDotnet["setup-dotnet@v4\ndotnet-version: 8.x"]
        Restore["dotnet restore"]
        Build["dotnet build --configuration Release"]
        UnitTests["dotnet test\nCatalogService.UnitTests"]
        IntegTests["dotnet test\nCatalogService.IntegrationTests\n(TestContainers SQL Server)"]
        DBMigrate["EF Core migration check\ndotnet ef migrations has-pending-model-changes"]
        DockerBuild["docker build\n-t catalog-service:SHA"]
        DockerPush["docker push\nghcr.io/org/catalog-service:SHA"]
        RunMigrations["dotnet ef database update\n(runs before container swap)"]
        Deploy["az containerapp update\n--image catalog-service:SHA\n(rolling — zero downtime)"]
        SmokeTest["curl /health/ready\nExpect 200 within 30s"]
        Notify["✅ Notify Slack\nCatalogService deployed"]
    end

    Push --> PathFilter --> Checkout --> SetupDotnet --> Restore --> Build
    Build --> UnitTests & IntegTests
    UnitTests & IntegTests --> DBMigrate --> DockerBuild --> DockerPush
    DockerPush --> RunMigrations --> Deploy --> SmokeTest --> Notify
```

**`catalog-service.yml` (GitHub Actions excerpt):**
```yaml
name: CatalogService CI/CD

on:
  push:
    branches: [main]
    paths:
      - 'backend/CatalogService/**'
      - '.github/workflows/catalog-service.yml'

jobs:
  build-and-test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.x'
      - run: dotnet restore backend/CatalogService/CatalogService.csproj
      - run: dotnet build backend/CatalogService --no-restore -c Release
      - run: dotnet test backend/CatalogService.UnitTests --no-build -c Release
      - run: dotnet test backend/CatalogService.IntegrationTests --no-build -c Release

  deploy:
    needs: build-and-test
    if: github.ref == 'refs/heads/main'
    runs-on: ubuntu-latest
    steps:
      - name: Build & push Docker image
        run: |
          docker build -t ghcr.io/${{ github.repository_owner }}/catalog-service:${{ github.sha }} backend/CatalogService/
          docker push ghcr.io/${{ github.repository_owner }}/catalog-service:${{ github.sha }}
      - name: Run EF Core Migrations
        run: |
          docker run --rm \
            -e ConnectionStrings__CatalogDb="${{ secrets.CATALOGDB_CONNECTION }}" \
            ghcr.io/${{ github.repository_owner }}/catalog-service:${{ github.sha }} \
            dotnet ef database update
      - name: Deploy to Azure Container Apps
        run: |
          az containerapp update \
            --name catalog-service \
            --resource-group eshop-prod \
            --image ghcr.io/${{ github.repository_owner }}/catalog-service:${{ github.sha }}
      - name: Smoke Test
        run: curl --fail https://catalog-service.internal.eshop.com/health/ready
```

---

## 6. Cross-Cutting Concerns

### 6.1 Logging Strategy

Every service uses an identical Serilog setup in `Program.cs`. Log events are structured JSON, not formatted strings.

```csharp
// Program.cs — identical across all services (ServiceName differs)
builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("ServiceName", "CatalogService")
        .Enrich.WithProperty("Environment", context.HostingEnvironment.EnvironmentName)
        .Enrich.WithCorrelationId()
        .Enrich.WithMachineName()
        .WriteTo.Console(new JsonFormatter())
        .WriteTo.Seq(context.Configuration["Serilog:SeqUrl"] ?? "http://seq:5341")
        .WriteTo.Conditional(
            _ => context.HostingEnvironment.IsProduction(),
            wt => wt.ApplicationInsights(
                context.Configuration["ApplicationInsights:ConnectionString"],
                TelemetryConverter.Traces));
});
```

**Standard enriched properties on every log event:**

| Property | Example | Source |
|----------|---------|--------|
| `ServiceName` | `CatalogService` | Static, set in `Program.cs` |
| `Environment` | `Production` | `IHostingEnvironment` |
| `TraceId` | `4bf92f3577b34da6a` | W3C Trace Context header |
| `UserId` | `a3b7-...` | Extracted from JWT claim by middleware |
| `RequestMethod` | `GET` | HTTP context enricher |
| `RequestPath` | `/api/catalog/products` | HTTP context enricher |
| `StatusCode` | `200` | Response enricher |
| `Elapsed` | `12.4` (ms) | Response timing enricher |

**Log levels by environment (`appsettings.json`):**
```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.EntityFrameworkCore.Database.Command": "Warning",
        "System": "Warning"
      }
    }
  }
}
```

**Replaces:** `NLogConfig.cs` flat file target (`App_Data/logs/app.log`), `BaseController.OnException` manual NLog call.

---

### 6.2 Error Handling Strategy

All services return **RFC 7807 Problem Details** format. FastEndpoints wires this automatically.

```csharp
// Program.cs — every service
app.UseFastEndpoints(c =>
{
    c.Errors.UseProblemDetails();
    c.Errors.ResponseBuilder = (failures, ctx, statusCode) =>
        new ProblemDetails
        {
            Title = statusCode == 400 ? "Validation Failed" : "An error occurred",
            Status = statusCode,
            Detail = ctx.Request.Path,
            Extensions =
            {
                ["traceId"] = Activity.Current?.Id ?? ctx.TraceIdentifier,
                ["errors"] = failures
                    .GroupBy(f => f.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(f => f.ErrorMessage).ToArray())
            }
        };
});
```

**Standard error response shape:**
```json
{
  "title": "Validation Failed",
  "status": 400,
  "detail": "/api/catalog/products",
  "traceId": "4bf92f3577b34da6a",
  "errors": {
    "Name": ["'Name' must not be empty."],
    "Price": ["'Price' must be greater than 0."]
  }
}
```

Angular MFEs use a single `ErrorHandlerService` — no per-service error parsing needed.

**Replaces:** `_Error.cshtml` partial, `BaseController.OnException`, `WebApiGlobalExceptionHandler` non-standard shape.

---

### 6.3 CORS Strategy

**CORS is handled exclusively at the Ocelot gateway.** Individual microservices have no CORS configuration — they only accept traffic from within the Docker network.

```csharp
// OcelotGateway/Program.cs — ONLY place CORS is configured
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularShellPolicy", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:4200", "http://localhost:4201", "http://localhost:4202",
                "http://localhost:4203", "http://localhost:4204", "http://localhost:4205",
                "http://localhost:4206", "https://app.eshop.com")
            .AllowAnyHeader()
            .WithMethods("GET", "POST", "PUT", "DELETE", "OPTIONS")
            .AllowCredentials(); // Required for HttpOnly refresh token cookie
    });
});

app.UseCors("AngularShellPolicy");
app.UseOcelot().Wait();
```

**Rules:**
- Microservices (`catalog-service:80` etc.) do **not** configure CORS — they are internal
- Ocelot is the only host that directly receives browser requests
- `AllowCredentials()` required because the HttpOnly refresh token is sent as a cookie
- Production `WithOrigins` lists only the production shell URL

---

### 6.4 Configuration Strategy

```
Level 1 (lowest):  appsettings.json              — base config, committed, no secrets
Level 2:           appsettings.{Environment}.json — env overrides, committed
Level 3:           Environment variables          — Docker/container runtime values
Level 4 (highest): Azure Key Vault references     — secrets only, production
```

**`appsettings.json` (safe to commit — no secrets):**
```json
{
  "Serilog": { "MinimumLevel": { "Default": "Information" } },
  "Jwt": {
    "Issuer": "eshop-identity",
    "Audience": "eshop-clients",
    "AccessTokenExpiryMinutes": 15,
    "RefreshTokenExpiryDays": 7
  }
}
```

**Secret management rules:**
- ❌ **NEVER** commit: connection strings with passwords, JWT secret key, SMTP passwords, DotPay PIN/ID
- ✅ **Local dev:** `dotnet user-secrets set "Jwt:SecretKey" "dev-secret-32-chars-minimum"`
- ✅ **Production:** Azure Key Vault referenced via Container Apps environment variables
- ✅ **Docker Swarm self-hosted:** Docker secrets

**Replaces:** `Web.config` `<appSettings>` with hardcoded DotPay credentials (`AppSettings.GetDotPayPIN()`), `connectionString.config`, `app.config` per-project files.

---

## 7. Migration Transition Architecture

### 7.1 Strangler Fig — Three Phase Diagram

```mermaid
graph TD
    subgraph Phase1["🐛 CRAWL PHASE  (Weeks 1–5)"]
        P1_User(["👤 User"])
        subgraph P1_IIS["IIS — handles ALL prod traffic"]
            LegacyMVC_P1["E_Shop_Engine.Website\nASP.NET MVC 5 — ALL routes\nRazor Views + jQuery"]
            LegacyDB_P1[("Single ShopEngineDb")]
            LegacyMVC_P1 --> LegacyDB_P1
        end
        subgraph P1_New["New Services (dev/staging only)"]
            SettingsSvc_P1["SettingsService ✅\n:5006 — dev only"]
            CatalogSvc_P1["CatalogService ✅\n:5001 — dev only"]
            CartSvc_P1["CartService ✅\n:5002 — dev only"]
            NewDB_P1[("CatalogDb · CartDb · SettingsDb\n(dev only)")]
            SettingsSvc_P1 & CatalogSvc_P1 & CartSvc_P1 --> NewDB_P1
        end
        P1_User -->|"HTTP all routes"| LegacyMVC_P1
        LegacyDB_P1 -.->|"dev data sync"| NewDB_P1
    end

    subgraph Phase2["🚶 WALK PHASE  (Weeks 6–9)"]
        P2_User(["👤 User"])
        subgraph P2_Gateway["Ocelot Gateway :5000  ✅ IN PROD PATH"]
            OcelotP2["/api/catalog/** → CatalogService\n/api/cart/** → CartService\n/api/orders/** → OrderService\n/api/payment/** → PaymentService\n/api/settings/** → SettingsService\nOTHER → Legacy MVC (proxy)"]
        end
        subgraph P2_New["✅ Migrated Services (prod)"]
            CatalogSvcP2["CatalogService :5001"]
            CartSvcP2["CartService :5002"]
            OrderSvcP2["OrderService :5003"]
            PaymentSvcP2["PaymentService :5005"]
            SettingsSvcP2["SettingsService :5006"]
        end
        subgraph P2_Legacy["🔴 Legacy — unmigrated routes only"]
            LegacyMVC_P2["E_Shop_Engine.Website\n/Account/** /Admin/Users /Admin/Roles"]
        end
        subgraph P2_DB["Shared SQL Server (transition)"]
            SharedDBP2[("CatalogDb ✅ · CartDb ✅\nOrderDb ✅ · SettingsDb ✅\nShopEngineDb (Identity still shared)")]
        end
        P2_User --> OcelotP2
        OcelotP2 --> CatalogSvcP2 & CartSvcP2 & OrderSvcP2 & PaymentSvcP2 & SettingsSvcP2
        OcelotP2 --> LegacyMVC_P2
        CatalogSvcP2 & CartSvcP2 & OrderSvcP2 & PaymentSvcP2 & SettingsSvcP2 --> SharedDBP2
        LegacyMVC_P2 --> SharedDBP2
    end

    subgraph Phase3["🏃 RUN PHASE  (Weeks 10–15)"]
        P3_User(["👤 User"])
        subgraph P3_Shell["✅ Angular Shell (100% users)"]
            ShellP3["Angular Shell :4200\nALL MFEs deployed"]
        end
        subgraph P3_Gateway["Ocelot Gateway :5000"]
            OcelotP3["ALL routes → microservices\nLegacy MVC: DECOMMISSIONED 🚫"]
        end
        subgraph P3_Services["✅ All Microservices"]
            AllServicesP3["CatalogService · CartService · OrderService\nIdentityService ✅ · PaymentService · SettingsService"]
        end
        subgraph P3_DB["✅ Fully Separate Databases"]
            AllDBsP3[("CatalogDb · CartDb · OrderDb\nIdentityDb · SettingsDb")]
        end
        P3_User --> ShellP3 --> OcelotP3 --> AllServicesP3 --> AllDBsP3
        LegacyDecom["❌ IIS Legacy App DECOMMISSIONED"]
    end

    Phase1 -->|"Patterns established\nDev confidence"| Phase2
    Phase2 -->|"Most traffic migrated\nIdentity last"| Phase3
```

---

### 7.2 Traffic Routing During Migration

| Route Pattern | Phase 1 (Crawl) | Phase 2 (Walk) | Phase 3 (Run) | Notes |
|--------------|-----------------|----------------|---------------|-------|
| `/products/**` | Legacy MVC | ✅ CatalogService | ✅ CatalogService | First to migrate |
| `/categories/**` | Legacy MVC | ✅ CatalogService | ✅ CatalogService | With products |
| `/Cart/**` | Legacy MVC | ✅ CartService | ✅ CartService | Crawl phase |
| `/Settings/**` | Legacy MVC | ✅ SettingsService | ✅ SettingsService | Crawl phase |
| `/Payment/**` | Legacy MVC | ✅ PaymentService | ✅ PaymentService | Walk phase |
| `/Order/**` | Legacy MVC | ✅ OrderService | ✅ OrderService | Walk phase |
| `/Account/**` | Legacy MVC | ⚠️ Legacy MVC | ✅ IdentityService | Run phase — highest risk |
| `/Admin/Users/**` | Legacy MVC | ⚠️ Legacy MVC | ✅ IdentityService | Run phase |
| `/Admin/Products/**` | Legacy MVC | ✅ CatalogService | ✅ CatalogService | Crawl phase |
| `/Admin/Orders/**` | Legacy MVC | ✅ OrderService | ✅ OrderService | Walk phase |
| Angular MFE routes | ❌ Not deployed | ⚠️ Beta users (feature flag) | ✅ 100% users | Frontend in parallel |

---

### 7.3 Database Strategy Per Phase

| Phase | DB Approach | Services Sharing DB | Risk | Notes |
|-------|-------------|---------------------|------|-------|
| **Crawl** | New services get own databases; legacy keeps `ShopEngineDb`; IdentityDb shared | IdentityService (shares ShopEngineDb) | 🟡 Low-Medium | One-time data migration scripts per service; dual-write during cutover (1 sprint) |
| **Walk** | All migrated services have own DBs; legacy only needs ShopEngineDb for Identity | IdentityService (still ShopEngineDb schema) | 🟡 Medium | OrderService stores `AppUser_Id` string but never queries IdentityDb directly |
| **Run** | Fully separate databases; no cross-DB connections | None | 🟢 Low | IdentityDb migrated from legacy schema; ASP.NET Core Identity schema applied; legacy ShopEngineDb kept as read-only backup for 30 days |

**Data migration script pattern (ShopEngineDb → CatalogDb):**
```sql
-- Step 1: Copy data
INSERT INTO CatalogDb.dbo.Categories (ID, Name, Description)
SELECT ID, Name, Description FROM ShopEngineDb.dbo.Categories;

INSERT INTO CatalogDb.dbo.Products
    (ID, Name, Description, Price, NumberInStock, ImageUrl, CategoryID, SubcategoryID)
SELECT
    ID, Name, Description, Price, NumberInStock,
    NULL, -- ImageUrl populated by BlobMigrationJob separately
    CategoryID, SubcategoryID
FROM ShopEngineDb.dbo.Products;

-- Step 2: Verify row counts match before switching connection string
SELECT 'Categories' AS TableName, COUNT(*) FROM ShopEngineDb.dbo.Categories
UNION ALL SELECT 'Categories (new)', COUNT(*) FROM CatalogDb.dbo.Categories;

-- Step 3: After 1 week stable, remove legacy app write access to Products/Categories tables
```

---

## 8. AS-IS vs TO-BE Comparison

| Concern | AS-IS | TO-BE | Migration Effort | Value Delivered |
|---------|-------|-------|-----------------|----------------|
| **Entry point** | IIS on Windows Server + `Global.asax.cs` `Application_Start()` | Docker container + `Program.cs` minimal hosting | 🟢 Low | Deploy to any cloud; no Windows dependency |
| **Routing** | `RouteConfig.cs` + `AdminAreaRegistration.cs` + `WebApiConfig.cs` | Ocelot `ocelot.json` + FastEndpoints `Configure()` per endpoint | 🟡 Medium | Single routing config with rate limiting and auth |
| **Controllers** | 5 public + 7 admin fat controllers (e.g., `ProductAdminController` with CRUD + image upload + AJAX endpoint) | 66 focused FastEndpoints classes (one per use case) + 66 validators | 🔴 High effort | Each endpoint independently testable; single responsibility enforced |
| **Frontend** | ~50 Razor views + jQuery 3.3.1 AJAX + `BundleConfig.cs` | Angular 17+ Shell + 6 independent MFEs + Bootstrap 5 (no jQuery) | 🔴 High effort | TypeScript type safety; independent MFE deployment; reactive data-binding |
| **Authentication** | ASP.NET Identity 2 + OWIN cookies + `[Authorize]` MVC filter | JWT Bearer (15min) in Angular memory + HttpOnly refresh cookie (7 days) | 🔴 High effort | Stateless; works across Docker containers without sticky sessions |
| **DI container** | AutoFac (`AutofacConfig.cs`, `AutofacDependencyResolver`, OWIN startup, ~80 registrations) | Built-in .NET Core DI (~20 lines in `Program.cs`) | 🟢 Low | Zero extra dependency; idiomatic .NET 8 |
| **Logging** | NLog → flat file `App_Data/logs/app.log` (text, per-server, not queryable) | Serilog → Seq (dev) / Application Insights (prod) — structured JSON + correlation IDs | 🟢 Low | Search by `ServiceName`, `TraceId`, `UserId` across all 6 services |
| **Validation** | DataAnnotations (`[Required]`, `[MaxLength]`) + `ModelState.IsValid` in controllers | FluentValidation classes per request DTO, auto-invoked by FastEndpoints | 🟡 Medium | Separately testable; complex cross-field rules without reflection |
| **Object mapping** | AutoMapper `AutoMapperConfig.cs` with 15+ `CreateMap` calls | Mapster per-service config | 🟡 Medium | 2–10× faster; compile-time mapping errors |
| **Config** | `Web.config` XML + `connectionString.config` + static `AppSettings.GetDotPayPIN()` | `appsettings.json` + environment variables + Azure Key Vault | 🟢 Low | 12-Factor App compliant; secrets never in source control |
| **Deployment** | `Web Deploy` / FTP to IIS on Windows only; whole app redeploys for any change | `docker build` + independent rolling deploy per service via CI/CD | 🟡 Medium | CatalogService hotfix deploys in 3 mins without touching OrderService |
| **Scalability** | Scale entire IIS app pool together | Scale individual containers independently | 🔴 High value | Scale CatalogService to 10 replicas during product launch; AuthService stays at 1 |
| **Testing** | Unit tests with Moq mocking repositories; no integration tests | xUnit (NSubstitute) unit tests + TestContainers integration tests + Playwright E2E | 🔴 High value | Tests prove real DB behaviour; fast CI feedback loop |
| **Database** | Single `ShopEngineDb` + monolithic `AppDbContext` with all 8+ DbSets | 5 separate databases + 5 separate `DbContext` classes | 🔴 High effort | Schema evolves independently; no cross-service EF Include chains |
| **Payment integration** | `DotPayController` tightly coupled to `IOrderRepository`, `ICartRepository`, `ISettingsRepository` | Stateless `PaymentService`; `PaymentCompletedEvent` via message broker | 🟡 Medium | Payment logic isolated; easy to add Stripe/PayPal without touching Order logic |
| **Admin area** | `Admin` MVC area + `AdminAreaRegistration.cs` + shared `_Layout.cshtml` | `admin-mfe` Angular module with lazy-loaded sub-routes | 🔴 High effort | SPA admin experience; consistent with public-facing shell |
| **Health monitoring** | None — failure discovered when user hits error page | `/health/live` + `/health/ready` per service + Ocelot circuit breaker + Seq alerts | 🟢 Low | Proactive failure detection; container orchestrator auto-restarts unhealthy containers |
| **API documentation** | None | FastEndpoints Swagger/OpenAPI 3.0 per service; auto-generated | 🟢 Low | Self-documented API; enables contract testing |

---

**Document Version:** 1.0  
**Date:** 2026-02-25  
**Status:** ✅ Approved  
**Previous:** [02-domain-decomposition.md](02-domain-decomposition.md)  
**Next:** [04-crawl-phase.md](04-crawl-phase.md) — Implementation guide for SettingsService, CatalogService, CartService
