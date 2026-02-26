# E-Shop Engine - Domain Decomposition

## 1. Decomposition Principles

The E-Shop Engine decomposition follows a **Domain-Driven Design** approach informed by the existing controller and entity boundaries already present in the legacy codebase. The decomposition strategy is guided by four core principles:

**Single Responsibility Principle** — Each microservice owns exactly one business domain with a clear purpose. For E-Shop Engine, we've identified natural boundaries around Product Catalog, Order Management, Shopping Cart, User Management, and Settings. These boundaries already exist in the legacy code through controller separation and entity relationships, making this a **brownfield-aware decomposition** rather than an artificial top-down split.

**Data Ownership & Autonomy** — Each service owns its database tables exclusively. No two services share write access to the same table. This addresses the critical pain point identified in the AS-IS architecture: the monolithic `AppDbContext` containing all 8+ DbSets. In the target architecture, `ProductDbContext` owns Products/Categories/Subcategories, `OrderDbContext` owns Orders, `CartDbContext` owns Carts/CartLines, and `IdentityDbContext` (ASP.NET Core Identity) owns Users/Roles. Cross-service data access happens **only via APIs or domain events**, never through direct database joins.

**Independent Deployability** — Services must deploy, scale, and fail independently. This means E-Shop Engine's current tight coupling (shared DbContext, synchronous calls, ViewBag context sharing) must be eliminated. Each service gets its own deployment pipeline, its own infrastructure (container, database, configuration), and its own release cadence. A bug in Order processing should not prevent Product catalog updates from deploying.

**Strangler Fig Migration Pattern** — The legacy ASP.NET MVC 5 monolith continues serving production traffic during migration. New FastEndpoints microservices are introduced **one domain at a time**, with routing gradually shifted from the monolith to new services. The Angular micro-frontends similarly replace Razor views incrementally. This minimizes risk, allows parallel development, and provides rollback options at every step. A reverse proxy (likely NGINX or Azure Application Gateway) will route requests to either legacy or new services based on URL patterns during the transition period.

**E-Shop-Engine Specific Considerations:**
- The existing Admin Area separation provides a natural split between public-facing APIs and admin management APIs
- ASP.NET Identity 2 tables (AspNetUsers, AspNetRoles, etc.) must migrate to ASP.NET Core Identity schema, requiring careful data migration
- DotPay payment integration is isolated in `DotPayController`, making it easy to extract into a dedicated Payment service
- The repository pattern, while adding abstraction overhead, actually helps decomposition by providing interface boundaries that can become service APIs

---

## 2. Domain Identification

### Domain: Product Catalog
**Business Capability:** Manages the product inventory, categorization hierarchy, and product information (descriptions, pricing, images, stock levels). Responsible for product browsing, search, filtering, and category navigation. This is a **pure read-heavy service** with high availability requirements.

**Legacy Controllers:**
- `HomeController` — Index (product browsing), NavList (category tree partial)
- `ProductController` — Details, image serving
- `CategoryController` — Details (category view with products)
- `SubcategoryController` — Details (subcategory view with products)
- `ProductAdminController` — Admin CRUD, image upload, GetSubcategories API
- `CategoryAdminController` — Admin CRUD
- `SubcategoryAdminController` — Admin CRUD

**Owns Entities:**
- `Product` — ID, Name, Description, Price, NumberInStock, ImageData, ImageMimeType, CategoryID, SubcategoryID
- `Category` — ID, Name, Description, Products (navigation), Subcategories (navigation)
- `Subcategory` — ID, Name, Description, CategoryID, Category (navigation), Products (navigation)

**Owns DB Tables:**
- `Products`
- `Categories`
- `Subcategories`

**Does NOT Own:**
- Orders (belongs to Order domain)
- Carts/CartLines (belongs to Cart domain)
- Users/Roles (belongs to Identity domain)
- **Critical boundary:** Product service provides product data via API, but does NOT process orders or manage cart inventory. When Order service creates an order, it calls Product service to validate stock levels and reserve inventory, but Product service does not know about Order entities.

**Microservice Name:** `CatalogService`

---

### Domain: Shopping Cart
**Business Capability:** Manages user shopping carts, cart line items (product + quantity), and cart operations (add item, remove item, update quantity, calculate totals). This is a **session-based stateful service** with user-specific data requiring authentication.

**Legacy Controllers:**
- `CartController` — CountItems (partial view), cart display, add/remove items

**Owns Entities:**
- `Cart` — ID, AppUser_Id (foreign key to Identity)
- `CartLine` — ID, Quantity, Cart_ID (foreign key), Product (navigation property)

**Owns DB Tables:**
- `Carts`
- `CartLines`

**Does NOT Own:**
- Products (belongs to Catalog domain — Cart references Product.ID but does not own Products table)
- Users (belongs to Identity domain — Cart has AppUser_Id foreign key but Identity service owns user data)
- Orders (belongs to Order domain — cart checkout creates an order, but Cart service does not own Orders)

**Critical Decomposition Decision:**
- `CartLine` has a navigation property to `Product`, creating a cross-domain relationship. In the microservices architecture, `CartLine` will store `ProductId` (int) only, and `CartService` will call `CatalogService` API to fetch product details (name, price, image URL) when rendering cart view.
- Cart total calculation requires current product prices — `CartService` calls `CatalogService.GetProductPrices(List<int> productIds)` API endpoint to get price dictionary.

**Microservice Name:** `CartService`

---

### Domain: Order Management
**Business Capability:** Processes customer orders from cart checkout through fulfillment. Manages order lifecycle (Created → Processing → Shipped → Delivered), payment status tracking, order history, and admin order management (status updates, email notifications).

**Legacy Controllers:**
- `OrderController` — Index (user order history with pagination)
- `OrderAdminController` — Index (admin order list), Details, Edit (status update + email notification)
- `PaymentController` — Payment initiation flow

**Owns Entities:**
- `Order` — ID, Created (DateTime), OrderNumber (string), TransactionNumber (string), Status (OrderStatus enum), AppUser_Id (foreign key to Identity)
- `Address` — ID, Country, City, Street, PostalCode, AppUser_Id (foreign key) — **Note:** Address is shared between Order and Identity domains, see section 4.

**Owns DB Tables:**
- `Orders`
- `Addresses` — **Shared table ownership decision**: `Addresses` is currently referenced by both `AppUser` (user's default address) and `Order` (shipping address for specific order). Migration strategy: duplicate into `OrderAddresses` table owned by Order service, and `UserAddresses` table owned by Identity service. Sync via domain events during transition.

**Does NOT Own:**
- Carts (belongs to Cart domain — order creation consumes cart data but doesn't own Cart tables)
- Products (belongs to Catalog domain — order references products but doesn't own product data)
- Users (belongs to Identity domain — order has user reference but doesn't own user accounts)
- Payment provider integration (isolated in Payment domain — Order service receives payment confirmation events)

**Microservice Name:** `OrderService`

---

### Domain: Payment Processing
**Business Capability:** Integrates with external payment gateways (currently DotPay), processes payment initiation, handles payment callbacks/confirmations, and updates payment status. This is a **stateless adapter service** wrapping third-party payment APIs.

**Legacy Controllers:**
- `BasePaymentController` — Abstract base with common payment logic
- `DotPayController` — ProcessPayment (GET), ConfirmPayment (POST callback from DotPay)

**Owns Entities:**
- No domain entities owned — Payment service is a **stateless facade**
- Works with DTOs: `PaymentDetails` (outbound to payment gateway), `PaymentResponse` (inbound from payment gateway)

**Owns DB Tables:**
- None — payment status is stored in `Orders.TransactionNumber` (owned by Order service)
- `Settings` table contains DotPay configuration (DotPayPIN, DotPayId) — see Settings domain

**Does NOT Own:**
- Orders (Order service owns order data, Payment service only updates payment status via API call)
- Settings (Settings service owns configuration, Payment service reads via API)

**Critical Integration Pattern:**
- Legacy code: `DotPayController` directly accesses `IOrderRepository`, `ICartRepository`, `ISettingsRepository` — **tight coupling**
- Target architecture: `PaymentService` is a pure API adapter. When payment confirmed, it publishes `PaymentCompletedEvent` to message broker (e.g., RabbitMQ, Azure Service Bus). `OrderService` subscribes to this event and updates order status. Payment service **never calls Order service directly** to avoid circular dependencies.

**Microservice Name:** `PaymentService`

---

### Domain: Identity & Access Management
**Business Capability:** Manages user accounts (registration, login, password management, profile updates), roles (Administrators, Staff), authentication (JWT token issuance), and authorization enforcement. This is the **foundational security service** that all other services depend on for authentication.

**Legacy Controllers:**
- `AccountController` — Login, Logout, Create (register), Edit (profile), ChangePassword, Details, AddressDetails
- `AccountAdminController` — User management CRUD, role assignment (Administrators only)
- `RoleAdminController` — Role CRUD, user-role assignments

**Owns Entities:**
- `AppUser` (extends ASP.NET Identity `IdentityUser`) — Id (string), Created (DateTime), Name, Surname, Email, PasswordHash, etc.
- `AppRole` (extends ASP.NET Identity `IdentityRole`) — Id, Name
- `Address` — User's default address (see shared concern in section 4)

**Owns DB Tables:**
- `AppUsers` (extends `AspNetUsers` schema)
- `AppRoles` (extends `AspNetRoles` schema)
- `AspNetUserRoles` (junction table)
- `AspNetUserClaims`
- `AspNetUserLogins` (external logins)
- `Addresses` — Initially shared, will duplicate into `UserAddresses` (see section 4)

**Does NOT Own:**
- Orders, Carts, Products — Identity service provides user authentication/authorization but does not own business domain data
- Other services call Identity service to validate JWT tokens and get user claims, but Identity service does not call other services (to prevent circular dependencies)

**Migration Strategy:**
- **Migrate LAST** — all other services depend on Identity for authentication
- ASP.NET Identity 2 → ASP.NET Core Identity migration requires schema changes:
  - `AppUser.Id` type change from `int` to `string(128)` — already done in legacy schema
  - Add ASP.NET Core Identity required columns if missing (NormalizedEmail, NormalizedUserName, ConcurrencyStamp)
  - Migrate password hashes (ASP.NET Identity 2 uses different hashing than Core by default, but compatible if configured)
- During migration, run **dual authentication**:
  - Legacy app uses ASP.NET Identity 2 with cookie authentication
  - New services use ASP.NET Core Identity with JWT bearer tokens
  - Shared database initially, then split once all services migrated

**Microservice Name:** `IdentityService`

---

### Domain: System Settings & Configuration
**Business Capability:** Manages system-wide configuration settings (shop name, currency, SMTP credentials, payment gateway credentials, admin email). Provides read-only configuration API to other services. This is a **simple CRUD service** with minimal logic.

**Legacy Controllers:**
- `SettingsAdminController` — Edit settings (key-value pairs)

**Owns Entities:**
- `Settings` — ID, Name, Value (generic key-value store), ShopName, Currency, AdminEmailAddress, NotificationReplyEmail, SMTP (host, username, password, port, SSL), DotPayPIN, DotPayId

**Owns DB Tables:**
- `Settings`

**Does NOT Own:**
- Nothing — Settings is a self-contained domain with no dependencies on other domains

**Migration Notes:**
- Legacy: Settings stored in single database table with multiple columns (ShopName, Currency, etc.)
- Target: Settings service uses key-value store or configuration management (Azure App Configuration, AWS Systems Manager Parameter Store, or simple database table)
- Most settings should migrate to environment-based configuration (appsettings.json per environment) rather than database storage
- Sensitive settings (SMTP passwords, payment gateway secrets) should migrate to Azure Key Vault or equivalent secret management

**Microservice Name:** `SettingsService` (or absorb into configuration infrastructure)

---

## 3. Domain Boundary Diagram

```mermaid
graph TD
    %% External Actors
    Browser[Web Browser<br/>Angular MFEs]
    Admin[Admin Users<br/>Angular Admin MFE]
    DotPayGateway[DotPay Payment Gateway<br/>External API]
    
    %% API Gateway / Reverse Proxy
    Gateway[NGINX / Azure App Gateway<br/>Routing & Load Balancing]
    
    Browser --> Gateway
    Admin --> Gateway
    
    %% Catalog Domain
    subgraph CatalogDomain["Catalog Domain (CatalogService)"]
        direction TB
        CatalogAPI[FastEndpoints API<br/>Port 5001]
        
        subgraph CatalogControllers["Legacy Controllers (Strangler Pattern)"]
            HomeCtrl[HomeController]
            ProductCtrl[ProductController]
            CategoryCtrl[CategoryController]
            SubcategoryCtrl[SubcategoryController]
            ProductAdminCtrl[ProductAdminController]
            CategoryAdminCtrl[CategoryAdminController]
            SubcategoryAdminCtrl[SubcategoryAdminController]
        end
        
        CatalogDbContext[CatalogDbContext<br/>EF Core]
        
        subgraph CatalogDB["CatalogDb (SQL Server)"]
            ProductsTable[(Products Table)]
            CategoriesTable[(Categories Table)]
            SubcategoriesTable[(Subcategories Table)]
        end
        
        CatalogAPI --> CatalogDbContext
        CatalogDbContext --> ProductsTable
        CatalogDbContext --> CategoriesTable
        CatalogDbContext --> SubcategoriesTable
    end
    
    Gateway -->|/api/products<br/>/api/categories| CatalogAPI
    
    %% Cart Domain
    subgraph CartDomain["Cart Domain (CartService)"]
        direction TB
        CartAPI[FastEndpoints API<br/>Port 5002]
        
        subgraph CartControllers["Legacy Controllers"]
            CartCtrl[CartController]
        end
        
        CartDbContext[CartDbContext<br/>EF Core]
        
        subgraph CartDB["CartDb (SQL Server)"]
            CartsTable[(Carts Table)]
            CartLinesTable[(CartLines Table)]
        end
        
        CartAPI --> CartDbContext
        CartDbContext --> CartsTable
        CartDbContext --> CartLinesTable
    end
    
    Gateway -->|/api/cart| CartAPI
    
    %% Order Domain
    subgraph OrderDomain["Order Domain (OrderService)"]
        direction TB
        OrderAPI[FastEndpoints API<br/>Port 5003]
        
        subgraph OrderControllers["Legacy Controllers"]
            OrderCtrl[OrderController]
            OrderAdminCtrl[OrderAdminController]
            PaymentCtrl[PaymentController]
        end
        
        OrderDbContext[OrderDbContext<br/>EF Core]
        
        subgraph OrderDB["OrderDb (SQL Server)"]
            OrdersTable[(Orders Table)]
            OrderAddressesTable[(OrderAddresses Table<br/>Duplicated from Addresses)]
        end
        
        OrderAPI --> OrderDbContext
        OrderDbContext --> OrdersTable
        OrderDbContext --> OrderAddressesTable
    end
    
    Gateway -->|/api/orders<br/>/api/admin/orders| OrderAPI
    
    %% Payment Domain
    subgraph PaymentDomain["Payment Domain (PaymentService)"]
        direction TB
        PaymentAPI[FastEndpoints API<br/>Port 5004]
        
        subgraph PaymentControllers["Legacy Controllers"]
            BasePaymentCtrl[BasePaymentController]
            DotPayCtrl[DotPayController]
        end
        
        PaymentService[DotPayPaymentService<br/>Stateless Adapter]
        
        PaymentAPI --> PaymentService
    end
    
    Gateway -->|/api/payment| PaymentAPI
    DotPayGateway -->|Payment Callback<br/>POST /api/payment/confirm| PaymentAPI
    
    %% Identity Domain
    subgraph IdentityDomain["Identity Domain (IdentityService)"]
        direction TB
        IdentityAPI[FastEndpoints API<br/>Port 5005]
        
        subgraph IdentityControllers["Legacy Controllers"]
            AccountCtrl[AccountController]
            AccountAdminCtrl[AccountAdminController]
            RoleAdminCtrl[RoleAdminController]
        end
        
        IdentityDbContext[AppIdentityDbContext<br/>ASP.NET Core Identity]
        
        subgraph IdentityDB["IdentityDb (SQL Server)"]
            AppUsersTable[(AppUsers Table)]
            AppRolesTable[(AppRoles Table)]
            AspNetUserRolesTable[(AspNetUserRoles Table)]
            AspNetUserClaimsTable[(AspNetUserClaims Table)]
            UserAddressesTable[(UserAddresses Table<br/>Duplicated from Addresses)]
        end
        
        IdentityAPI --> IdentityDbContext
        IdentityDbContext --> AppUsersTable
        IdentityDbContext --> AppRolesTable
        IdentityDbContext --> AspNetUserRolesTable
        IdentityDbContext --> AspNetUserClaimsTable
        IdentityDbContext --> UserAddressesTable
    end
    
    Gateway -->|/api/account<br/>/api/auth<br/>/api/admin/users| IdentityAPI
    
    %% Settings Domain
    subgraph SettingsDomain["Settings Domain (SettingsService)"]
        direction TB
        SettingsAPI[FastEndpoints API<br/>Port 5006]
        
        subgraph SettingsControllers["Legacy Controllers"]
            SettingsAdminCtrl[SettingsAdminController]
        end
        
        SettingsDbContext[SettingsDbContext<br/>EF Core]
        
        subgraph SettingsDB["SettingsDb (SQL Server)"]
            SettingsTable[(Settings Table)]
        end
        
        SettingsAPI --> SettingsDbContext
        SettingsDbContext --> SettingsTable
    end
    
    Gateway -->|/api/admin/settings| SettingsAPI
    
    %% Shared Infrastructure
    subgraph SharedInfra["Shared Infrastructure"]
        MessageBroker[Message Broker<br/>RabbitMQ / Azure Service Bus]
        BlobStorage[Blob Storage<br/>Azure Blob / S3<br/>Product Images]
        SecretVault[Secret Vault<br/>Azure Key Vault]
    end
    
    %% Service Dependencies (API Calls)
    CartAPI -->|GET /api/products<br/>Fetch product details| CatalogAPI
    OrderAPI -->|GET /api/products<br/>Validate stock| CatalogAPI
    OrderAPI -->|GET /api/cart<br/>Checkout cart data| CartAPI
    PaymentAPI -->|GET /api/settings<br/>DotPay credentials| SettingsAPI
    
    %% Authentication Dependencies
    CatalogAPI -.->|Validate JWT Token| IdentityAPI
    CartAPI -.->|Validate JWT Token| IdentityAPI
    OrderAPI -.->|Validate JWT Token| IdentityAPI
    PaymentAPI -.->|Validate JWT Token| IdentityAPI
    SettingsAPI -.->|Validate JWT Token| IdentityAPI
    
    %% Event-Driven Communication
    PaymentAPI -->|PaymentCompletedEvent| MessageBroker
    MessageBroker -->|Subscribe: PaymentCompleted| OrderAPI
    OrderAPI -->|OrderCreatedEvent| MessageBroker
    MessageBroker -->|Subscribe: OrderCreated| CatalogAPI
    CatalogAPI -->|ProductStockChangedEvent| MessageBroker
    MessageBroker -->|Subscribe: StockChanged| CartAPI
    
    %% Blob Storage
    CatalogAPI -->|Upload/Download<br/>Product Images| BlobStorage
    
    %% Secret Management
    PaymentAPI -.->|Fetch Secrets| SecretVault
    SettingsAPI -.->|Fetch Secrets| SecretVault
    
    %% Styling
    classDef domain fill:#e1f5ff,stroke:#01579b,stroke-width:2px
    classDef legacy fill:#fff3e0,stroke:#e65100,stroke-width:2px
    classDef db fill:#e8f5e9,stroke:#1b5e20,stroke-width:2px
    classDef infra fill:#fce4ec,stroke:#880e4f,stroke-width:2px
    classDef external fill:#efebe9,stroke:#3e2723,stroke-width:2px
    
    class CatalogAPI,CartAPI,OrderAPI,PaymentAPI,IdentityAPI,SettingsAPI domain
    class HomeCtrl,ProductCtrl,CategoryCtrl,SubcategoryCtrl,ProductAdminCtrl,CategoryAdminCtrl,SubcategoryAdminCtrl,CartCtrl,OrderCtrl,OrderAdminCtrl,PaymentCtrl,BasePaymentCtrl,DotPayCtrl,AccountCtrl,AccountAdminCtrl,RoleAdminCtrl,SettingsAdminCtrl legacy
    class ProductsTable,CategoriesTable,SubcategoriesTable,CartsTable,CartLinesTable,OrdersTable,OrderAddressesTable,AppUsersTable,AppRolesTable,AspNetUserRolesTable,AspNetUserClaimsTable,UserAddressesTable,SettingsTable db
    class MessageBroker,BlobStorage,SecretVault infra
    class Browser,Admin,DotPayGateway,Gateway external
```

**Diagram Key:**
- **Blue boxes (domain)**: Microservice APIs (FastEndpoints)
- **Orange boxes (legacy)**: Legacy MVC controllers being strangled
- **Green boxes (db)**: Database tables owned by each service
- **Pink boxes (infra)**: Shared infrastructure components
- **Gray boxes (external)**: External clients and gateways
- **Solid arrows**: Synchronous API calls (REST over HTTP)
- **Dotted arrows**: Authentication validation (JWT token verification)
- **Event flow**: Message broker pub/sub for asynchronous communication

---

## 4. Shared & Cross-Cutting Concerns

| Concern | Used By | Current State | Decomposition Strategy | Phase | Rationale |
|---------|---------|---------------|------------------------|-------|-----------|
| **Address entity** | Identity (user default address), Order (shipping address) | Single `Addresses` table with `AppUser_Id` foreign key | **Duplicate with sync** | Walk/Run | Duplicate into `UserAddresses` (owned by Identity) and `OrderAddresses` (owned by Order). During Walk phase, use database replication or sync via `AddressChangedEvent`. In Run phase, fully separate tables with no sync (addresses are immutable snapshots per order). |
| **Product reference in CartLine** | Cart (cart line items), Catalog (product data) | `CartLines` table has `Product_Id` foreign key + EF navigation property | **Reference by ID, API call for details** | Crawl | `CartService` stores only `ProductId` (int) in `CartLines` table. When cart view renders, `CartService` calls `CatalogService` API `GET /api/products/batch?ids=1,2,3` to fetch product details (name, price, image URL). **No navigation property** in EF Core model. |
| **ASP.NET Identity tables** | Identity (authentication), All services (user ID references) | Monolithic Identity 2 schema in same database | **Ownership transfer to Identity service** | Run | `IdentityService` owns all ASP.NET Identity tables. Other services store only `UserId` (string) and call `IdentityService` API `GET /api/users/{id}` to fetch user details (name, email) when needed. During migration, **shared database acceptable in Crawl/Walk phases** with all services connecting to same IdentityDb. In Run phase, other services cache user data or use JWT claims to avoid repeated API calls. |
| **Product images (binary data)** | Catalog (image upload/storage), Cart/Order (image display) | `Products.ImageData` (byte[]) in database | **Migrate to blob storage** | Walk | Move product images from `Products.ImageData` column to **Azure Blob Storage** or AWS S3. `CatalogService` generates blob URLs (e.g., `https://estorage.blob.core.windows.net/products/12345.jpg`). Other services receive image URL in API responses and render `<img src="url">`. This reduces database size, improves performance, and allows CDN caching. |
| **Settings (SMTP, payment credentials)** | Payment (DotPay config), Order (email notifications), Settings Admin (CRUD) | Single `Settings` table with columns for each setting | **Reference data service** | Crawl | `SettingsService` owns `Settings` table and provides read-only API `GET /api/settings/{key}`. Other services call this API or **cache settings locally** (with cache invalidation on update). In Walk phase, migrate sensitive settings (SMTP password, DotPayPIN) to **Azure Key Vault**, accessed directly by services needing them. |
| **NLog file logging** | All controllers (via BaseController.OnException) | Synchronous file writes to `App_Data/logs/app.log` | **Structured logging to centralized sink** | Crawl | Replace NLog file target with **Serilog** writing to **Application Insights** (Azure) or **CloudWatch** (AWS). Each service logs independently with correlation IDs. Legacy monolith continues file logging during migration. No shared concern in target architecture — each service has its own logger. |
| **AutoMapper profiles** | All controllers (DTO mapping) | Single `AutoMapperConfig` class with all mappings | **Service-specific profiles** | Crawl | Each microservice defines its own AutoMapper profile (e.g., `CatalogMappingProfile`, `OrderMappingProfile`). No shared mapping configuration. Eliminates tight coupling and allows services to evolve independently. |
| **X.PagedList pagination** | Multiple controllers (Index actions) | Shared pagination logic via `IPagedList<T>` | **Custom pagination DTO per service** | Crawl | Each service defines its own `PagedResponse<T>` DTO with `Items`, `TotalCount`, `PageNumber`, `PageSize`. No dependency on X.PagedList library in microservices. Pagination parameters (`page`, `pageSize`) become query string parameters in FastEndpoints. |
| **Email notifications (MailingService)** | Order (status updates), Account (registration, password reset) | Shared `IMailingService` with SMTP config from Settings | **Notification service or library** | Walk | Two options: (1) Extract into dedicated `NotificationService` microservice that sends emails/SMS via queue, or (2) Shared library (NuGet package) used by services needing email. **Recommendation:** Shared library initially (simpler), migrate to dedicated service if notification complexity grows (e.g., adding SMS, push notifications). |
| **appsettings.json configuration** | All services | N/A (legacy uses Web.config) | **Per-service configuration** | Crawl | Each microservice has its own `appsettings.json` with environment-specific overrides (`appsettings.Development.json`, `appsettings.Production.json`). No shared configuration file. Use **Azure App Configuration** or AWS Systems Manager Parameter Store for centralized config management in Walk/Run phases. |

**Migration-Phase Sharing Rationale:**
During the **Crawl phase**, some shared database access is acceptable to reduce migration complexity:
- All services connect to same SQL Server instance (different databases or shared database with service-specific schemas)
- ASP.NET Identity tables shared across legacy monolith and new services
- Settings table shared (read-only access from microservices)

By **Run phase**, all sharing must be eliminated:
- Each service has its own database instance (physical separation)
- Cross-service data access only via APIs or events
- No direct database queries across service boundaries

---

## 5. Microservice Definitions

### CatalogService

| Field | Value |
|-------|-------|
| **Service Name** | CatalogService |
| **Port (local dev)** | 5001 |
| **Legacy Controllers** | HomeController, ProductController, CategoryController, SubcategoryController, ProductAdminController, CategoryAdminController, SubcategoryAdminController |
| **FastEndpoints Count** | 23 endpoints |
| **EF Core DbContext** | CatalogDbContext |
| **Database** | CatalogDb |
| **Owned Tables** | Products, Categories, Subcategories |
| **Angular MFE** | catalog-mfe (public browsing), catalog-admin-mfe (admin management) |
| **Auth Required** | Public APIs: No, Admin APIs: Yes (Administrators, Staff roles) |
| **Dependencies** | None (self-contained) |
| **Migration Phase** | Crawl (migrate first — low risk, no dependencies) |

#### FastEndpoints Mapping

| Legacy Action | HTTP Method | Route | FastEndpoints Class | Request DTO | Response DTO | Validator |
|---------------|-------------|-------|---------------------|-------------|--------------|-----------|
| **Public APIs** | | | | | | |
| HomeController.Index | GET | /api/products | GetAllProductsEndpoint | GetAllProductsRequest | PagedResponse\<ProductDto\> | GetAllProductsValidator |
| ProductController.Details | GET | /api/products/{id:int} | GetProductByIdEndpoint | GetProductByIdRequest | ProductDetailsDto | GetProductByIdValidator |
| ProductController.GetImage | GET | /api/products/{id:int}/image | GetProductImageEndpoint | GetProductImageRequest | FileStreamResult | GetProductImageValidator |
| CategoryController.Details | GET | /api/categories/{id:int} | GetCategoryByIdEndpoint | GetCategoryByIdRequest | CategoryDetailsDto | GetCategoryByIdValidator |
| SubcategoryController.Details | GET | /api/subcategories/{id:int} | GetSubcategoryByIdEndpoint | GetSubcategoryByIdRequest | SubcategoryDetailsDto | GetSubcategoryByIdValidator |
| HomeController.NavList | GET | /api/categories/tree | GetCategoryTreeEndpoint | EmptyRequest | List\<CategoryTreeNodeDto\> | None |
| ProductController.Search | GET | /api/products/search | SearchProductsEndpoint | SearchProductsRequest | PagedResponse\<ProductDto\> | SearchProductsValidator |
| **Admin APIs** | | | | | | |
| ProductAdminController.Index | GET | /api/admin/products | GetAllProductsAdminEndpoint | GetAllProductsAdminRequest | PagedResponse\<ProductAdminDto\> | GetAllProductsAdminValidator |
| ProductAdminController.Details | GET | /api/admin/products/{id:int} | GetProductDetailsAdminEndpoint | GetProductDetailsAdminRequest | ProductAdminDetailsDto | GetProductDetailsAdminValidator |
| ProductAdminController.Create | POST | /api/admin/products | CreateProductEndpoint | CreateProductRequest | ProductCreatedResponse | CreateProductValidator |
| ProductAdminController.Edit (GET) | GET | /api/admin/products/{id:int}/edit | GetProductForEditEndpoint | GetProductForEditRequest | ProductEditDto | GetProductForEditValidator |
| ProductAdminController.Edit (POST) | PUT | /api/admin/products/{id:int} | UpdateProductEndpoint | UpdateProductRequest | ProductUpdatedResponse | UpdateProductValidator |
| ProductAdminController.Delete | DELETE | /api/admin/products/{id:int} | DeleteProductEndpoint | DeleteProductRequest | DeletedResponse | DeleteProductValidator |
| ProductAdminController.GetSubcategories | GET | /api/admin/categories/{categoryId:int}/subcategories | GetSubcategoriesByCategoryEndpoint | GetSubcategoriesByCategoryRequest | List\<SubcategoryDto\> | GetSubcategoriesByCategoryValidator |
| CategoryAdminController.Index | GET | /api/admin/categories | GetAllCategoriesAdminEndpoint | GetAllCategoriesAdminRequest | PagedResponse\<CategoryAdminDto\> | GetAllCategoriesAdminValidator |
| CategoryAdminController.Details | GET | /api/admin/categories/{id:int} | GetCategoryDetailsAdminEndpoint | GetCategoryDetailsAdminRequest | CategoryAdminDetailsDto | GetCategoryDetailsAdminValidator |
| CategoryAdminController.Create | POST | /api/admin/categories | CreateCategoryEndpoint | CreateCategoryRequest | CategoryCreatedResponse | CreateCategoryValidator |
| CategoryAdminController.Edit (GET) | GET | /api/admin/categories/{id:int}/edit | GetCategoryForEditEndpoint | GetCategoryForEditRequest | CategoryEditDto | GetCategoryForEditValidator |
| CategoryAdminController.Edit (POST) | PUT | /api/admin/categories/{id:int} | UpdateCategoryEndpoint | UpdateCategoryRequest | CategoryUpdatedResponse | UpdateCategoryValidator |
| CategoryAdminController.Delete | DELETE | /api/admin/categories/{id:int} | DeleteCategoryEndpoint | DeleteCategoryRequest | DeletedResponse | DeleteCategoryValidator |
| SubcategoryAdminController.Index | GET | /api/admin/subcategories | GetAllSubcategoriesAdminEndpoint | GetAllSubcategoriesAdminRequest | PagedResponse\<SubcategoryAdminDto\> | GetAllSubcategoriesAdminValidator |
| SubcategoryAdminController.Create | POST | /api/admin/subcategories | CreateSubcategoryEndpoint | CreateSubcategoryRequest | SubcategoryCreatedResponse | CreateSubcategoryValidator |
| SubcategoryAdminController.Edit | PUT | /api/admin/subcategories/{id:int} | UpdateSubcategoryEndpoint | UpdateSubcategoryRequest | SubcategoryUpdatedResponse | UpdateSubcategoryValidator |

**Total:** 23 endpoints (7 public, 16 admin)

---

### CartService

| Field | Value |
|-------|-------|
| **Service Name** | CartService |
| **Port (local dev)** | 5002 |
| **Legacy Controllers** | CartController |
| **FastEndpoints Count** | 6 endpoints |
| **EF Core DbContext** | CartDbContext |
| **Database** | CartDb |
| **Owned Tables** | Carts, CartLines |
| **Angular MFE** | cart-mfe (cart display, add/remove items) |
| **Auth Required** | Yes (all endpoints require authenticated user) |
| **Dependencies** | CatalogService (fetch product details for cart display) |
| **Migration Phase** | Crawl |

#### FastEndpoints Mapping

| Legacy Action | HTTP Method | Route | FastEndpoints Class | Request DTO | Response DTO | Validator |
|---------------|-------------|-------|---------------------|-------------|--------------|-----------|
| CartController.Index | GET | /api/cart | GetCartEndpoint | EmptyRequest | CartDto | None |
| CartController.AddItem | POST | /api/cart/items | AddItemToCartEndpoint | AddItemToCartRequest | CartDto | AddItemToCartValidator |
| CartController.UpdateItem | PUT | /api/cart/items/{cartLineId:int} | UpdateCartItemEndpoint | UpdateCartItemRequest | CartDto | UpdateCartItemValidator |
| CartController.RemoveItem | DELETE | /api/cart/items/{cartLineId:int} | RemoveItemFromCartEndpoint | RemoveItemFromCartRequest | CartDto | RemoveItemFromCartValidator |
| CartController.CountItems | GET | /api/cart/count | GetCartItemCountEndpoint | EmptyRequest | CartItemCountDto | None |
| CartController.Clear | DELETE | /api/cart | ClearCartEndpoint | EmptyRequest | EmptyResponse | None |

**Total:** 6 endpoints

---

### OrderService

| Field | Value |
|-------|-------|
| **Service Name** | OrderService |
| **Port (local dev)** | 5003 |
| **Legacy Controllers** | OrderController, OrderAdminController, PaymentController |
| **FastEndpoints Count** | 11 endpoints |
| **EF Core DbContext** | OrderDbContext |
| **Database** | OrderDb |
| **Owned Tables** | Orders, OrderAddresses |
| **Angular MFE** | order-mfe (user order history), order-admin-mfe (admin order management) |
| **Auth Required** | Yes (all endpoints) |
| **Dependencies** | CatalogService (validate stock), CartService (checkout cart data), PaymentService (initiate payment), IdentityService (user details) |
| **Migration Phase** | Walk (depends on Cart and Payment services) |

#### FastEndpoints Mapping

| Legacy Action | HTTP Method | Route | FastEndpoints Class | Request DTO | Response DTO | Validator |
|---------------|-------------|-------|---------------------|-------------|--------------|-----------|
| **User APIs** | | | | | | |
| OrderController.Index | GET | /api/orders | GetUserOrdersEndpoint | GetUserOrdersRequest | PagedResponse\<OrderDto\> | GetUserOrdersValidator |
| OrderController.Details | GET | /api/orders/{id:int} | GetOrderByIdEndpoint | GetOrderByIdRequest | OrderDetailsDto | GetOrderByIdValidator |
| PaymentController.InitiateCheckout | POST | /api/orders/checkout | CreateOrderFromCartEndpoint | CreateOrderRequest | OrderCreatedResponse | CreateOrderValidator |
| **Admin APIs** | | | | | | |
| OrderAdminController.Index | GET | /api/admin/orders | GetAllOrdersAdminEndpoint | GetAllOrdersAdminRequest | PagedResponse\<OrderAdminDto\> | GetAllOrdersAdminValidator |
| OrderAdminController.Details | GET | /api/admin/orders/{id:int} | GetOrderDetailsAdminEndpoint | GetOrderDetailsAdminRequest | OrderAdminDetailsDto | GetOrderDetailsAdminValidator |
| OrderAdminController.Edit (GET) | GET | /api/admin/orders/{id:int}/edit | GetOrderForEditEndpoint | GetOrderForEditRequest | OrderEditDto | GetOrderForEditValidator |
| OrderAdminController.Edit (POST) | PUT | /api/admin/orders/{id:int} | UpdateOrderStatusEndpoint | UpdateOrderStatusRequest | OrderUpdatedResponse | UpdateOrderStatusValidator |
| OrderAdminController.SendNotification | POST | /api/admin/orders/{id:int}/notify | SendOrderNotificationEndpoint | SendOrderNotificationRequest | EmptyResponse | SendOrderNotificationValidator |
| **Internal APIs** | | | | | | |
| PaymentController.ConfirmPayment | PUT | /api/orders/{id:int}/payment | ConfirmOrderPaymentEndpoint | ConfirmOrderPaymentRequest | EmptyResponse | ConfirmOrderPaymentValidator |
| OrderService.ReserveStock | POST | /api/orders/reserve-stock | ReserveStockForOrderEndpoint | ReserveStockRequest | ReserveStockResponse | ReserveStockValidator |
| OrderService.ReleaseStock | POST | /api/orders/release-stock | ReleaseStockForOrderEndpoint | ReleaseStockRequest | EmptyResponse | ReleaseStockValidator |

**Total:** 11 endpoints

---

### PaymentService

| Field | Value |
|-------|-------|
| **Service Name** | PaymentService |
| **Port (local dev)** | 5004 |
| **Legacy Controllers** | BasePaymentController, DotPayController |
| **FastEndpoints Count** | 3 endpoints |
| **EF Core DbContext** | None (stateless service) |
| **Database** | None |
| **Owned Tables** | None |
| **Angular MFE** | None (payment gateway redirects, no UI in our app) |
| **Auth Required** | InitiatePayment: Yes, ConfirmPayment: No (called by payment gateway) |
| **Dependencies** | SettingsService (DotPay credentials), OrderService (update order on payment confirmation) |
| **Migration Phase** | Walk |

#### FastEndpoints Mapping

| Legacy Action | HTTP Method | Route | FastEndpoints Class | Request DTO | Response DTO | Validator |
|---------------|-------------|-------|---------------------|-------------|--------------|-----------|
| DotPayController.ProcessPayment | POST | /api/payment/initiate | InitiateDotPayPaymentEndpoint | InitiatePaymentRequest | InitiatePaymentResponse | InitiatePaymentValidator |
| DotPayController.ConfirmPayment | POST | /api/payment/dotpay/callback | DotPayCallbackEndpoint | DotPayCallbackRequest | EmptyResponse | DotPayCallbackValidator |
| PaymentService.GetPaymentStatus | GET | /api/payment/{transactionId} | GetPaymentStatusEndpoint | GetPaymentStatusRequest | PaymentStatusDto | GetPaymentStatusValidator |

**Total:** 3 endpoints

---

### IdentityService

| Field | Value |
|-------|-------|
| **Service Name** | IdentityService |
| **Port (local dev)** | 5005 |
| **Legacy Controllers** | AccountController, AccountAdminController, RoleAdminController |
| **FastEndpoints Count** | 18 endpoints |
| **EF Core DbContext** | AppIdentityDbContext (ASP.NET Core Identity) |
| **Database** | IdentityDb |
| **Owned Tables** | AppUsers, AppRoles, AspNetUserRoles, AspNetUserClaims, AspNetUserLogins, UserAddresses |
| **Angular MFE** | auth-mfe (login, register, profile), admin-users-mfe (user management) |
| **Auth Required** | Login/Register: No, Profile/Admin: Yes |
| **Dependencies** | None (foundational service) |
| **Migration Phase** | Run (migrate LAST — all services depend on identity) |

#### FastEndpoints Mapping

| Legacy Action | HTTP Method | Route | FastEndpoints Class | Request DTO | Response DTO | Validator |
|---------------|-------------|-------|---------------------|-------------|--------------|-----------|
| **Authentication** | | | | | | |
| AccountController.Login | POST | /api/auth/login | LoginEndpoint | LoginRequest | LoginResponse | LoginValidator |
| AccountController.Logout | POST | /api/auth/logout | LogoutEndpoint | EmptyRequest | EmptyResponse | None |
| AccountController.Create (Register) | POST | /api/auth/register | RegisterEndpoint | RegisterRequest | RegisterResponse | RegisterValidator |
| AccountController.ChangePassword | PUT | /api/auth/change-password | ChangePasswordEndpoint | ChangePasswordRequest | EmptyResponse | ChangePasswordValidator |
| AccountController.RefreshToken | POST | /api/auth/refresh | RefreshTokenEndpoint | RefreshTokenRequest | LoginResponse | RefreshTokenValidator |
| **User Profile** | | | | | | |
| AccountController.Index | GET | /api/account/profile | GetProfileEndpoint | EmptyRequest | UserProfileDto | None |
| AccountController.Edit (GET) | GET | /api/account/profile/edit | GetProfileForEditEndpoint | EmptyRequest | UserProfileEditDto | None |
| AccountController.Edit (POST) | PUT | /api/account/profile | UpdateProfileEndpoint | UpdateProfileRequest | EmptyResponse | UpdateProfileValidator |
| AccountController.AddressDetails | GET | /api/account/address | GetUserAddressEndpoint | EmptyRequest | AddressDto | None |
| AccountController.AddressDetails (POST) | PUT | /api/account/address | UpdateUserAddressEndpoint | UpdateAddressRequest | EmptyResponse | UpdateAddressValidator |
| **Admin - User Management** | | | | | | |
| AccountAdminController.Index | GET | /api/admin/users | GetAllUsersAdminEndpoint | GetAllUsersAdminRequest | PagedResponse\<UserAdminDto\> | GetAllUsersAdminValidator |
| AccountAdminController.Details | GET | /api/admin/users/{id} | GetUserDetailsAdminEndpoint | GetUserDetailsAdminRequest | UserAdminDetailsDto | GetUserDetailsAdminValidator |
| AccountAdminController.Edit (GET) | GET | /api/admin/users/{id}/edit | GetUserForEditAdminEndpoint | GetUserForEditAdminRequest | UserAdminEditDto | GetUserForEditAdminValidator |
| AccountAdminController.Edit (POST) | PUT | /api/admin/users/{id} | UpdateUserAdminEndpoint | UpdateUserAdminRequest | EmptyResponse | UpdateUserAdminValidator |
| AccountAdminController.Delete | DELETE | /api/admin/users/{id} | DeleteUserEndpoint | DeleteUserRequest | EmptyResponse | DeleteUserValidator |
| **Admin - Role Management** | | | | | | |
| RoleAdminController.Index | GET | /api/admin/roles | GetAllRolesEndpoint | EmptyRequest | List\<RoleDto\> | None |
| RoleAdminController.Create | POST | /api/admin/roles | CreateRoleEndpoint | CreateRoleRequest | RoleCreatedResponse | CreateRoleValidator |
| RoleAdminController.Edit | PUT | /api/admin/roles/{id} | UpdateRoleEndpoint | UpdateRoleRequest | EmptyResponse | UpdateRoleValidator |

**Total:** 18 endpoints

---

### SettingsService

| Field | Value |
|-------|-------|
| **Service Name** | SettingsService |
| **Port (local dev)** | 5006 |
| **Legacy Controllers** | SettingsAdminController |
| **FastEndpoints Count** | 5 endpoints |
| **EF Core DbContext** | SettingsDbContext |
| **Database** | SettingsDb |
| **Owned Tables** | Settings |
| **Angular MFE** | settings-admin-mfe (admin-only UI) |
| **Auth Required** | Yes (Administrators role only) |
| **Dependencies** | None |
| **Migration Phase** | Crawl (low risk, self-contained) |

#### FastEndpoints Mapping

| Legacy Action | HTTP Method | Route | FastEndpoints Class | Request DTO | Response DTO | Validator |
|---------------|-------------|-------|---------------------|-------------|--------------|-----------|
| SettingsAdminController.Edit (GET) | GET | /api/admin/settings | GetAllSettingsEndpoint | EmptyRequest | List\<SettingDto\> | None |
| SettingsAdminController.Edit (POST) | PUT | /api/admin/settings | UpdateSettingsEndpoint | UpdateSettingsRequest | EmptyResponse | UpdateSettingsValidator |
| SettingsService.GetSetting | GET | /api/settings/{key} | GetSettingByKeyEndpoint | GetSettingByKeyRequest | SettingDto | GetSettingByKeyValidator |
| SettingsService.GetDotPayConfig | GET | /api/settings/dotpay | GetDotPayConfigEndpoint | EmptyRequest | DotPayConfigDto | None |
| SettingsService.GetSMTPConfig | GET | /api/settings/smtp | GetSMTPConfigEndpoint | EmptyRequest | SMTPConfigDto | None |

**Total:** 5 endpoints

---

## 6. Migration Order & Rationale

### Migration Sequence

| Order | Service | Phase | Effort (Days) | Rationale | Depends On | Risk Level |
|-------|---------|-------|---------------|-----------|------------|------------|
| 1 | **SettingsService** | Crawl | 3 | Simplest service, no dependencies, low risk. Good first migration to establish patterns. | None | Low |
| 2 | **CatalogService** | Crawl | 15 | Core business value, self-contained, no auth required for public APIs. | None | Low-Medium |
| 3 | **CartService** | Crawl | 5 | Small focused service, introduces service-to-service API calls. | CatalogService | Medium |
| 4 | **PaymentService** | Walk | 4 | Isolated external integration, stateless design. | SettingsService | Medium |
| 5 | **OrderService** | Walk | 12 | Complex orchestration service, high business value. | CatalogService, CartService, PaymentService | High |
| 6 | **IdentityService** | Run | 20 | Highest risk — all services depend on authentication. | All services | Very High |

**Total Estimated Effort:** 59 net development days

**With 30% buffer:** 77 days  
**With additional 50% buffer on Identity:** 90 days (~18 calendar weeks)

---

### Detailed Migration Rationale

**1. SettingsService First (Crawl Phase - Week 1)**

**Why first:**
- Minimal complexity (only 5 endpoints, simple CRUD)
- No dependencies (does not call other services)
- Learning opportunity (team learns FastEndpoints, EF Core, Docker, CI/CD on low-risk service)
- Foundation for others (PaymentService and OrderService need SettingsService)

**Migration approach:**
- Extract `Settings` table to separate `SettingsDb`
- Create `SettingsService` project with FastEndpoints
- Deploy to Docker container locally, then Azure Container Apps
- Run in parallel with legacy monolith

---

**2. CatalogService Second (Crawl Phase - Weeks 2-4)**

**Why second:**
- High business value (product browsing is core customer-facing feature)
- Self-contained (no dependencies on other services)
- No authentication needed for public APIs
- Establishes blob storage pattern for product images

**Migration approach:**
- Extract `Products`, `Categories`, `Subcategories` tables to `CatalogDb`
- Migrate product images to Azure Blob Storage
- Create `CatalogService` with 23 FastEndpoints
- Build `catalog-mfe` Angular micro-frontend
- Update legacy monolith to proxy product requests via reverse proxy

---

**3. CartService Third (Crawl Phase - Week 5)**

**Why third:**
- Focused scope (only cart operations)
- Tests service-to-service calls (CartService calls CatalogService)
- Requires authentication (good test of JWT token validation)

**Migration approach:**
- Extract `Carts`, `CartLines` tables to `CartDb`
- Remove EF navigation properties from `CartLine` to `Product`
- Create `CartService` with 6 FastEndpoints
- Build `cart-mfe` Angular component

---

**4. PaymentService Fourth (Walk Phase - Week 6)**

**Why fourth:**
- Isolated external integration (DotPay gateway)
- Stateless design (no database)
- Introduces message broker pattern (`PaymentCompletedEvent`)

**Migration approach:**
- Create `PaymentService` with 3 FastEndpoints
- Setup RabbitMQ or Azure Service Bus message broker
- Implement event publishing for payment confirmation

---

**5. OrderService Fifth (Walk Phase - Weeks 7-9)**

**Why fifth:**
- Complex orchestration (checkout flow involves Cart, Catalog, Payment)
- High business value (revenue generation)
- Cannot migrate earlier (requires Cart, Catalog, Payment already migrated)

**Migration approach:**
- Extract `Orders` table to `OrderDb`
- Duplicate `Addresses` table to `OrderAddresses`
- Create `OrderService` with 11 FastEndpoints
- Implement checkout orchestration with Saga pattern

---

**6. IdentityService Last (Run Phase - Weeks 10-12)**

**Why last:**
- Highest risk (all services depend on authentication)
- Schema migration complexity (ASP.NET Identity 2 → Core)
- Dual authentication required during migration
- Cannot fully migrate until all other services migrated

**Migration approach:**
- Create `IdentityDb` database
- Run ASP.NET Core Identity migrations
- Migrate data from legacy `AppUsers`, `AppRoles`
- Configure dual authentication (cookies + JWT)
- Gradual rollout with canary deployment

---

## 7. Effort Estimation

| Service | Legacy Actions | FastEndpoints | Razor Views | Angular Components | Backend Days | Frontend Days | Total Days |
|---------|---------------|---------------|-------------|---------------------|--------------|---------------|------------|
| **SettingsService** | 2 | 5 | 1 | 1 | 2.5 | 0.5 | **3** |
| **CatalogService** | 23 | 23 | 7 | 7 | 11.5 | 3.5 | **15** |
| **CartService** | 6 | 6 | 2 | 2 | 3 | 1 | **4** |
| **PaymentService** | 3 | 3 | 0 | 0 | 1.5 | 0 | **2** |
| **OrderService** | 11 | 11 | 4 | 4 | 5.5 | 2 | **8** |
| **IdentityService** | 18 | 18 | 10 | 10 | 9 | 5 | **14** |
| **Shared Infrastructure** | N/A | 0 | 0 | 0 | 5 | 2 | **7** |
| **Testing & QA** | N/A | 0 | 0 | 0 | 8 | 3 | **11** |
| **Migration Tooling** | N/A | 0 | 0 | 0 | 3 | 0 | **3** |
| **Documentation** | N/A | 0 | 0 | 0 | 2 | 1 | **3** |
| **Contingency Buffer** | N/A | 0 | 0 | 0 | 5 | 2 | **7** |
| **TOTAL** | **63** | **66** | **24** | **24** | **56** | **20** | **76** |

**Adjusted Totals with Buffers:**
- **Base Effort:** 76 days (56 backend + 20 frontend)
- **30% Complexity Buffer:** +23 days
- **IdentityService 50% Additional Buffer:** +7 days
- **Final Estimate:** **106 calendar days** (~21 weeks / 5 months)

**Assumptions:**
- Senior developers (5+ years experience)
- 0.5 days per endpoint (includes DTO, validator, unit tests, integration test)
- 0.5 days per Angular component (includes template, styling, service calls, basic tests)
- Does NOT include meetings, code reviews, deployment overhead

---

## 8. Risk Register

| Risk | Likelihood | Impact | Severity | Mitigation | Owner | Status |
|------|------------|--------|----------|------------|-------|--------|
| **Shared DbContext Tight Coupling** | High | High | 🔴 Critical | Crawl phase shared DB acceptable. Walk phase split databases. Run phase physical separation. | Backend Lead | Open |
| **ASP.NET Identity 2 → Core Migration** | High | High | 🔴 Critical | Dual authentication during migration. Validate password hash compatibility. Add 50% buffer. | Backend Lead | Open |
| **Data Consistency Across Services** | Medium | High | 🟠 High | Implement Saga pattern for distributed transactions. Use idempotent API design. Add correlation IDs. | Backend Lead | Open |
| **Payment Gateway Integration Failure** | Medium | High | 🟠 High | Isolate in PaymentService early. Implement circuit breaker pattern. Add retry logic with exponential backoff. | Backend Lead | Open |
| **EF6 → EF Core Breaking Changes** | High | Medium | 🟠 High | Inventory breaking changes. Create compatibility layer. Run EF Core migration analyzer. | Backend Lead | Open |
| **Synchronous Code → Async Refactoring** | High | Medium | 🟠 High | All repository methods become async. Budget 20% additional time. Use Roslyn analyzers. | Backend Lead | Open |
| **Angular Learning Curve** | Medium | Medium | 🟡 Medium | Add 4-week learning phase if team unfamiliar. Provide training. Use Angular Material. | Frontend Lead | Open |
| **Razor Views → Angular Mismatch** | Low | Medium | 🟡 Medium | Create BFF endpoints that aggregate data. Avoid server-side rendering complexity in client. | Frontend Lead | Open |
| **CORS Issues** | Medium | Low | 🟡 Medium | Configure CORS in FastEndpoints. Use API Gateway in production to avoid CORS. | DevOps | Open |
| **Docker/Kubernetes Learning Curve** | Medium | Medium | 🟡 Medium | Start with Docker Desktop locally. Use Azure Container Apps instead of raw AKS. | DevOps | Open |
| **Message Broker Reliability** | Low | High | 🟠 High | Use managed service (Azure Service Bus Premium). Implement message persistence. Add dead-letter queue. | DevOps | Open |
| **API Gateway Routing Complexity** | Low | Medium | 🟡 Medium | Use path-based routing in NGINX. Test routing rules thoroughly. Create documentation. | DevOps | Open |
| **Performance Degradation (N+1 Queries)** | Medium | Medium | 🟡 Medium | Use batch endpoints. Implement response caching (Redis). Monitor API call counts. | Backend Lead | Open |
| **Database Migration Downtime** | Low | High | 🟠 High | Use blue-green deployment. Sync data via replication. Test migration scripts in staging. | DBA | Open |
| **Testing Gaps** | Medium | High | 🟠 High | Need integration tests (TestContainers), contract tests (Pact), E2E tests (Playwright). Budget 20% time. | QA Lead | Open |
| **Legacy Monolith Instability** | Low | High | 🟠 High | Use database migrations carefully. Run legacy integration tests after schema changes. | Backend Lead | Open |
| **Team Availability** | Medium | Medium | 🟡 Medium | Build 20% slack time. Cross-train team members. | Project Manager | Open |

---

## 9. Decision Log

### ADR-001: Service Boundary Based on Existing Controller Separation

**Date:** 2026-02-25  
**Status:** ✅ Decided

**Context:**  
The E-Shop Engine legacy codebase has clear controller separation. We must decide whether to respect existing boundaries or redesign from scratch using pure DDD.

**Decision:**  
We will **respect existing controller boundaries** and create microservices that map 1:1 with legacy controller groups.

**Rationale:**
- Brownfield reality (existing production data, running code)
- Faster migration (no analysis paralysis)
- Lower risk (existing boundaries validated by real-world usage)
- Strangler Fig alignment (each controller strangled incrementally)

**Consequences:**
- **Positive:** Faster timeline, lower cognitive load, existing tests remain relevant
- **Negative:** May inherit sub-optimal domain boundaries (accepted technical debt)
- **Follow-up:** Conduct domain review workshop after migration completes

**Alternatives Considered:**
1. Event Storming redesign — Rejected (too time-consuming, high risk)
2. Hybrid approach — Rejected (adds complexity mid-migration)

---

### ADR-002: Shared Address Entity — Duplicate with Sync

**Date:** 2026-02-25  
**Status:** ✅ Decided

**Context:**  
The `Address` entity is referenced by both `AppUser` and `Order`, creating a cross-domain shared entity problem.

**Decision:**  
We will **duplicate the Address entity** into `UserAddresses` (IdentityService) and `OrderAddresses` (OrderService).

**Rationale:**
- Data ownership (each service owns its domain data)
- Independent deployability (no shared tables)
- Performance (no cross-service API calls during order creation)
- Immutable orders (address snapshots preserve order accuracy)

**Consequences:**
- **Positive:** Clean service boundaries, no runtime coupling
- **Negative:** Data duplication, temporary sync complexity
- **Migration effort:** +1 day for event-driven sync

**Implementation Plan:**
- Walk Phase: Sync via `UserAddressUpdatedEvent`
- Run Phase: Remove sync (addresses become immutable snapshots)

**Alternatives Considered:**
1. Shared table — Rejected (violates data ownership)
2. Ownership transfer — Rejected (runtime coupling)
3. Denormalize — Rejected (schema bloat)

---

### ADR-003: Product Images Migration to Blob Storage

**Date:** 2026-02-25  
**Status:** ✅ Decided

**Context:**  
Legacy stores product images in `Products.ImageData` column (byte[] in SQL Server), causing database bloat and performance issues.

**Decision:**  
We will **migrate product images to Azure Blob Storage**.

**Rationale:**
- Separation of concerns (database for structured data, blob for binary)
- Performance (blob storage optimized for large files)
- CDN support (images served from edge locations)
- Cost (blob storage ~10x cheaper than SQL for binary data)

**Consequences:**
- **Positive:** Faster page loads, reduced database size, CDN-enabled delivery
- **Negative:** Additional infrastructure dependency
- **Migration effort:** +2 days

**Alternatives Considered:**
1. Keep in database — Rejected (performance/cost issues)
2. File system — Rejected (not cloud-native)
3. Third-party CDN — Rejected (vendor lock-in)

---

### ADR-004: Repository Pattern Removal in Favor of Direct DbContext Usage

**Date:** 2026-02-25  
**Status:** ✅ Decided

**Context:**  
Legacy uses Repository pattern with `IRepository<T>`. Modern EF Core best practices recommend against this pattern.

**Decision:**  
We will **remove the Repository pattern** and use `DbContext` directly in FastEndpoints.

**Rationale:**
- Simplicity (fewer classes to maintain)
- EF Core alignment (DbSets are already repositories)
- Testability (use in-memory DB or TestContainers instead of mocks)

**Consequences:**
- **Positive:** Less code, easier onboarding, faster development
- **Negative:** Direct EF Core dependency (acceptable)
- **Migration effort:** -5 days (removal saves time)

**Alternatives Considered:**
1. Keep repository pattern — Rejected (unnecessary complexity)
2. Introduce CQRS immediately — Rejected (premature optimization)
3. Hybrid approach — Rejected (inconsistent pattern)

---

### ADR-005: Strangler Fig Migration Strategy for Frontend (Razor → Angular)

**Date:** 2026-02-25  
**Status:** ✅ Decided

**Context:**  
Legacy has ~50 Razor views. We need a strategy to migrate to Angular incrementally.

**Decision:**  
We will use the **Strangler Fig pattern** with reverse proxy routing.

**Rationale:**
- Incremental delivery (ship value continuously)
- Risk mitigation (can rollback problematic MFE)
- Parallel development (backend and frontend work independently)
- User feedback (beta users test new UI)

**Consequences:**
- **Positive:** Low risk, continuous delivery, gradual migration, easy rollback
- **Negative:** Temporary dual maintenance, routing complexity
- **Infrastructure:** Need reverse proxy (NGINX or Azure App Gateway)

**Alternatives Considered:**
1. Big-bang replacement — Rejected (too risky)
2. Iframe embedding — Rejected (poor UX)

---

### ADR-006: Message Broker Choice - Azure Service Bus vs RabbitMQ

**Date:** 2026-02-25  
**Status:** ✅ Decided

**Context:**  
Services need asynchronous communication via events (PaymentCompleted, OrderCreated, etc.).

**Decision:**  
We will use **Azure Service Bus** (if Azure) or **AWS SQS + SNS** (if AWS).

**Rationale:**
- Managed service (no server management)
- Reliability (99.9% SLA, automatic failover)
- Integration (native .NET support)
- Cost-effective (pay-per-message cheaper than running VMs)

**Consequences:**
- **Positive:** No infrastructure management, high reliability, low cost
- **Negative:** Vendor lock-in (acceptable for infrastructure)
- **Migration effort:** +1 day

**Alternatives Considered:**
1. RabbitMQ — Rejected (requires VM management)
2. Kafka — Rejected (overkill for message volume)

---

### ADR-007: Migration Phase Naming - Crawl, Walk, Run

**Date:** 2026-02-25  
**Status:** ✅ Decided

**Context:**  
We need a clear naming convention for migration phases.

**Decision:**  
We will use **Crawl → Walk → Run** naming convention.

**Rationale:**
- Clear progression (natural metaphor)
- Risk-based (crawl = lowest risk, run = highest risk)
- Stakeholder-friendly (non-technical stakeholders understand)

**Alternatives Considered:**
1. Phase 1, 2, 3 — Rejected (generic, no meaning)
2. Alpha, Beta, GA — Rejected (implies release stages, not migration)

---

## Summary

This domain decomposition provides a **clear roadmap** for migrating E-Shop Engine from a monolithic ASP.NET MVC 5 application to a modern microservices architecture.

**Key Takeaways:**
1. **6 microservices** identified: CatalogService, CartService, OrderService, PaymentService, IdentityService, SettingsService
2. **Strangler Fig pattern** enables incremental migration
3. **106 calendar days** estimated effort (with buffers)
4. **Crawl → Walk → Run** phased approach mitigates risk
5. **Critical decisions documented** in 7 ADRs

**Next Steps:**
1. Review and approve this decomposition
2. Proceed to **03-to-be-architecture.md**
3. Create detailed implementation plan

---

**Document Version:** 1.0  
**Date:** 2026-02-25  
**Status:** ✅ Ready for Review  
**Next Document:** `03-to-be-architecture.md` - Define detailed target microservices architecture
