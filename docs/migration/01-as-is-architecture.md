# E-Shop-Engine — AS-IS Architecture Analysis

**Project:** E-Shop-Engine  
**Current Framework:** ASP.NET MVC 5 on .NET Framework 4.7  
**Documentation Date:** February 25, 2026  
**Purpose:** Comprehensive architecture analysis for migration planning

---

## Table of Contents

1. [System Overview](#1-system-overview)
2. [AS-IS Architecture Diagram](#2-as-is-architecture-diagram)
3. [Component Descriptions](#3-component-descriptions)
4. [Request Flow](#4-request-flow)
5. [Pain Points & Migration Rationale](#5-pain-points--migration-rationale)
6. [Component Inventory Summary](#6-component-inventory-summary)

---

## 1. System Overview

### 1.1 What is E-Shop Engine?

**E-Shop Engine** is a full-featured e-commerce web application built on the traditional ASP.NET MVC 5 framework targeting .NET Framework 4.7. It provides a complete online shopping platform with product catalog management, shopping cart functionality, order processing, payment integration, and an administrative backend for store management.

**Primary Business Capabilities:**

- **Product Catalog Management** — Organize products into categories and subcategories with detailed descriptions, images, pricing, and inventory tracking
- **User Account Management** — Customer registration, authentication, profile management, and address storage using ASP.NET Identity
- **Shopping Experience** — Browse products, search, filter by category, add items to cart, and place orders
- **Order Processing** — Complete checkout workflow with order tracking, payment processing, and order status management
- **Payment Integration** — Support for payment providers (DotPay implementation included)
- **Administrative Tools** — Backend interface for managing products, categories, users, orders, roles, and system settings
- **Role-Based Access Control** — Two-tier admin system (Administrators with full access, Staff with limited permissions)

### 1.2 Technology Stack Summary

| Layer | Technology | Version/Details |
|-------|-----------|-----------------|
| **Framework** | ASP.NET MVC 5 | .NET Framework 4.7 |
| **Web Server** | IIS (System.Web) | Traditional ASP.NET hosting |
| **ORM** | Entity Framework 6 | Code First with migrations |
| **Database** | SQL Server | Via System.Data.SqlClient |
| **Authentication** | ASP.NET Identity 2 | Cookie-based, OWIN middleware |
| **Dependency Injection** | Autofac 4.x | Container with OWIN integration |
| **Logging** | NLog 4.5 | File-based logging |
| **Object Mapping** | AutoMapper 7.0 | Domain ↔ ViewModel mapping |
| **Frontend** | jQuery 3.3.1 + Bootstrap 4.1.3 | Traditional server-rendered views |
| **Bundling** | ASP.NET Optimization | ScriptBundle/StyleBundle |
| **View Engine** | Razor | .cshtml files |

### 1.3 Application Boundaries

**Users/Actors:**
- **Anonymous Visitors** — Browse products, view categories, search (no auth required)
- **Registered Customers** — Place orders, manage cart, view order history, update profile (requires authentication)
- **Staff Members** — Manage products, categories, view orders (role: "Staff")
- **Administrators** — Full system access including user management, role management, settings (role: "Administrators")

**External Systems:**
- **SMTP Server** — For sending transactional emails (order confirmations, password resets)
- **Payment Gateway** — DotPay payment provider integration (replaceable via `IPaymentService`)
- **SQL Server Database** — Persistent data storage

**Deployment Model:**
- Monolithic web application deployed to IIS
- Single database instance
- Session state stored in-process (default ASP.NET session)
- No distributed caching layer
- No microservices or external APIs

---

## 2. AS-IS Architecture Diagram

### 2.1 High-Level System Architecture

```mermaid
graph TB
    subgraph "Client Layer"
        Browser[Web Browser]
    end

    subgraph "IIS / System.Web"
        IIS[IIS Web Server]
        GlobalAsax[Global.asax.cs<br/>Application Lifecycle]
        OWIN[OWIN Middleware Pipeline]
    end

    subgraph "ASP.NET MVC 5 Application"
        AppStart[App_Start Configuration]
        
        subgraph "Startup Components"
            AutofacConfig[AutofacConfig.cs<br/>DI Container + Auth]
            RouteConfig[RouteConfig.cs<br/>URL Routing]
            BundleConfig[BundleConfig.cs<br/>Asset Bundling]
            FilterConfig[FilterConfig.cs<br/>Global Filters]
            AutoMapperConfig[AutoMapperConfig.cs<br/>Object Mapping]
        end
        
        subgraph "Controllers Layer"
            PublicControllers[Public Controllers<br/>8 Controllers, 40 Actions]
            AdminControllers[Admin Area Controllers<br/>7 Controllers, 39 Actions]
        end
        
        subgraph "Custom Infrastructure"
            Filters[Custom Filters<br/>ReturnUrl, ResetDataDictionaries]
            ModelBinders[Custom Model Binders<br/>DecimalModelBinder]
            HtmlHelpers[HTML Helpers<br/>SortableColumn, BackButton]
        end
        
        subgraph "View Layer"
            RazorViews[Razor Views<br/>56 total views/partials]
            Bundles[Script/CSS Bundles<br/>jQuery, Bootstrap, Validation]
        end
    end

    subgraph "Business/Data Layer (E-Shop-Engine.Services)"
        Repositories[Repository Pattern<br/>Generic + Specific Repos]
        UnitOfWork[Unit of Work Pattern]
        AppDbContext[AppDbContext.cs<br/>EF6 DbContext]
        Services[Business Services<br/>MailingService, PaymentService]
        
        subgraph "ASP.NET Identity"
            UserManager[AppUserManager<br/>User operations]
            RoleManager[AppRoleManager<br/>Role operations]
            UserStore[AppUserStore<br/>Data access]
        end
        
        subgraph "EF6 Infrastructure"
            Migrations[Code First Migrations]
            EntityConfigs[Fluent API Configurations]
        end
    end

    subgraph "Domain Layer (E-Shop-Engine.Domain)"
        Entities[Domain Entities<br/>Product, Order, Cart, etc.]
        Interfaces[Repository Interfaces<br/>IRepository&lt;T&gt;, IUnitOfWork]
        Enums[Enumerations<br/>OrderStatus]
    end

    subgraph "External Dependencies"
        Database[(SQL Server Database<br/>ShopEngineDb)]
        SMTP[SMTP Server<br/>Email Delivery]
        PaymentGateway[Payment Gateway<br/>DotPay API]
        FileSystem[File System<br/>NLog Logs]
    end

    Browser -->|HTTP/HTTPS| IIS
    IIS --> GlobalAsax
    GlobalAsax --> AppStart
    AppStart --> AutofacConfig
    AppStart --> RouteConfig
    AppStart --> BundleConfig
    AppStart --> FilterConfig
    AppStart --> AutoMapperConfig
    
    IIS --> OWIN
    OWIN --> PublicControllers
    OWIN --> AdminControllers
    
    PublicControllers --> Filters
    PublicControllers --> ModelBinders
    AdminControllers --> Filters
    
    PublicControllers --> RazorViews
    AdminControllers --> RazorViews
    
    RazorViews --> Bundles
    RazorViews --> HtmlHelpers
    
    PublicControllers --> Repositories
    PublicControllers --> Services
    AdminControllers --> Repositories
    AdminControllers --> Services
    
    Repositories --> UnitOfWork
    UnitOfWork --> AppDbContext
    Services --> AppDbContext
    
    AppDbContext --> EntityConfigs
    AppDbContext --> Migrations
    AppDbContext --> Database
    
    Repositories --> Interfaces
    Services --> Interfaces
    
    AppDbContext --> Entities
    Interfaces --> Entities
    
    UserManager --> UserStore
    UserStore --> AppDbContext
    RoleManager --> AppDbContext
    
    Services --> SMTP
    Services --> PaymentGateway
    Services --> FileSystem
    
    AutofacConfig -.->|Registers| Repositories
    AutofacConfig -.->|Registers| Services
    AutofacConfig -.->|Registers| AppDbContext
    AutofacConfig -.->|Registers| UserManager
    AutofacConfig -.->|Registers| RoleManager

    classDef clientStyle fill:#e1f5ff,stroke:#01579b,stroke-width:2px
    classDef webServerStyle fill:#fff3e0,stroke:#e65100,stroke-width:2px
    classDef mvcStyle fill:#f3e5f5,stroke:#4a148c,stroke-width:2px
    classDef serviceStyle fill:#e8f5e9,stroke:#1b5e20,stroke-width:2px
    classDef domainStyle fill:#fce4ec,stroke:#880e4f,stroke-width:2px
    classDef externalStyle fill:#eeeeee,stroke:#424242,stroke-width:2px
    
    class Browser clientStyle
    class IIS,GlobalAsax,OWIN webServerStyle
    class AppStart,PublicControllers,AdminControllers,RazorViews,Filters,ModelBinders,Bundles mvcStyle
    class Repositories,Services,AppDbContext,UserManager,RoleManager serviceStyle
    class Entities,Interfaces,Enums domainStyle
    class Database,SMTP,PaymentGateway,FileSystem externalStyle
```

### 2.2 Layered Architecture View

```mermaid
graph LR
    subgraph "Presentation Layer"
        A1[Controllers]
        A2[Views/Razor]
        A3[ViewModels]
        A4[Filters & Binders]
    end
    
    subgraph "Business Logic Layer"
        B1[Services<br/>MailingService<br/>PaymentService]
        B2[Repositories<br/>ProductRepository<br/>CartRepository<br/>OrderRepository]
        B3[Unit of Work]
    end
    
    subgraph "Data Access Layer"
        C1[AppDbContext<br/>EF6]
        C2[Entity Configurations]
        C3[Migrations]
    end
    
    subgraph "Domain Layer"
        D1[Entities<br/>Product, Order<br/>Cart, User]
        D2[Interfaces<br/>IRepository&lt;T&gt;<br/>IPaymentService]
        D3[Enums & DTOs]
    end
    
    subgraph "Infrastructure"
        E1[ASP.NET Identity]
        E2[Autofac DI]
        E3[AutoMapper]
        E4[NLog]
    end
    
    A1 --> B1
    A1 --> B2
    A2 --> A3
    B1 --> B3
    B2 --> B3
    B3 --> C1
    C1 --> C2
    C1 --> D1
    B1 --> D2
    B2 --> D2
    D2 --> D1
    
    E1 -.-> A1
    E2 -.-> A1
    E2 -.-> B1
    E2 -.-> B2
    E3 -.-> A1
    E4 -.-> A1
    E4 -.-> B1
```

---

## 3. Component Descriptions

### 3.1 Presentation Layer Components

#### 3.1.1 Global.asax.cs — Application Entry Point

**Purpose:** Application lifecycle management and global configuration initialization  
**File:** `E-Shop-Engine.Website/Global.asax.cs`

**Key Responsibilities:**
- Executes `Application_Start()` to bootstrap the application
- Registers all MVC areas (including Admin area)
- Configures Web API routes
- Registers global MVC filters
- Initializes route table
- Configures bundling and minification
- Registers custom model binders (e.g., `DecimalModelBinder`)
- Initializes NLog configuration

**Code Example:**
```csharp
protected void Application_Start()
{
    AreaRegistration.RegisterAllAreas();
    GlobalConfiguration.Configure(WebApiConfig.Register);
    FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
    RouteConfig.RegisterRoutes(RouteTable.Routes);
    BundleConfig.RegisterBundles(BundleTable.Bundles);
    ModelBinders.Binders.Add(typeof(decimal), new DecimalModelBinder());
    NLogConfig.RegisterConfig();
}
```

**Pain Point:** Startup configuration is scattered across multiple App_Start classes rather than centralized in a single startup pipeline like ASP.NET Core's `Startup.cs`.

---

#### 3.1.2 App_Start Configuration Classes

**Location:** `E-Shop-Engine.Website/App_Start/`

##### AutofacConfig.cs
**Purpose:** Dependency injection container setup and OWIN authentication configuration

**Key Registrations:**
- `IMapper` (AutoMapper)
- `IUnitOfWork`, `IAppDbContext` (data access)
- `AppUserManager`, `AppRoleManager` (ASP.NET Identity)
- `IAuthenticationManager` (OWIN context)
- All repository interfaces (`IProductRepository`, `ICartRepository`, etc.)
- All service interfaces (`IMailingService`, `IPaymentService`)
- MVC controllers and Web API controllers

**Lifecycle Scopes:**
- `InstancePerRequest` — Most dependencies (DbContext, repositories, services)
- `InstancePerLifetimeScope` — AutoMapper
- Container is set as `DependencyResolver` for MVC
- OWIN middleware integration via `UseAutofacMiddleware()`

**Code Example:**
```csharp
builder.RegisterType<AppDbContext>().As<IAppDbContext>().InstancePerRequest();
builder.RegisterType<ProductRepository>().As<IProductRepository>().InstancePerRequest();
builder.RegisterControllers(typeof(MvcApplication).Assembly);
```

**Pain Point:** Autofac registration is verbose and manual. ASP.NET Core's built-in DI with automatic registration patterns would reduce boilerplate.

##### RouteConfig.cs
**Purpose:** URL routing configuration for MVC

**Default Route:**
```csharp
routes.MapRoute(
    name: "Default",
    url: "{controller}/{action}/{id}",
    defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional }
);
```

**Pain Point:** Convention-based routing mixed with attribute routing. ASP.NET Core attribute routing or FastEndpoints would provide clearer endpoint definitions.

##### BundleConfig.cs
**Purpose:** JavaScript and CSS bundling/minification

**Bundles Defined:**
- `~/Bundles/universal` — jQuery, Modernizr, Bootstrap JS
- `~/Bundles/validate` — jQuery Validation
- `~/Bundles/ajax` — jQuery Unobtrusive Ajax
- `~/Content/css` — All CSS files

**Pain Point:** ASP.NET Optimization framework is legacy. Modern alternatives: npm/webpack, LibMan, or Vite for better build performance and module support.

##### FilterConfig.cs
**Purpose:** Global MVC filter registration

**Common Filters:**
- `HandleErrorAttribute` (global exception handling)
- Custom filters (e.g., logging, security headers)

**Pain Point:** Limited filter pipeline customization compared to ASP.NET Core middleware.

##### AutoMapperConfig.cs
**Purpose:** Configure AutoMapper profiles for domain-to-ViewModel mappings

**Example Mappings:**
- `Product` → `ProductViewModel`
- `Category` → `CategoryViewModel`
- `Order` → `OrderViewModel`
- `AppUser` → `UserEditViewModel`

**Pain Point:** AutoMapper 7.0 uses older configuration patterns. Modern AutoMapper versions have improved profile discovery and dependency injection integration.

##### IdentityAuthConfig.cs
**Purpose:** OWIN-based cookie authentication configuration

**Key Settings:**
```csharp
app.UseCookieAuthentication(new CookieAuthenticationOptions
{
    AuthenticationType = DefaultAuthenticationTypes.ApplicationCookie,
    LoginPath = new PathString("/Account/Login"),
    LogoutPath = new PathString("/Account/Logout"),
    Provider = new CookieAuthenticationProvider
    {
        OnValidateIdentity = SecurityStampValidator.OnValidateIdentity<AppUserManager, AppUser>(
            validateInterval: TimeSpan.FromMinutes(30),
            regenerateIdentity: (manager, user) => user.GenerateUserIdentityAsync(manager))
    }
});
```

**Security Stamp Validation:** Every 30 minutes to detect password changes/role updates

**Pain Point:** OWIN middleware is being phased out. ASP.NET Core has built-in authentication middleware with better performance.

---

#### 3.1.3 Controllers

**Total Controllers:** 15 (8 public + 7 admin area)  
**Total Actions:** 79 (40 public + 39 admin)

##### Public Controllers

| Controller | Purpose | Key Actions |
|-----------|---------|-------------|
| **AccountController** | User authentication & profile | Login, Logout, Create (register), ChangePassword, Edit profile, Address management, Password reset |
| **ProductController** | Product browsing | Details, Search, GetImage, ProductsToPagedList (AJAX pagination) |
| **CategoryController** | Category browsing | Details (list products in category) |
| **SubcategoryController** | Subcategory browsing | Details |
| **CartController** | Shopping cart operations | Details, AddItem, RemoveItem, RemoveLine, CountItems |
| **OrderController** | Order management | Index (order history), Create (checkout), Details, Checkout (POST) |
| **PaymentController** | Payment processing | Select (choose payment method), Process (execute payment) |
| **HomeController** | Homepage & navigation | Index, Contact (GET/POST), NavList (partial), GetSpecialOffers, GoBack |

##### Admin Area Controllers

| Controller | Route Prefix | Purpose |
|-----------|--------------|---------|
| **AccountAdminController** | Admin/AccountAdmin | User management (Index, Details, Edit, Delete) |
| **ProductAdminController** | Admin/Product | Product CRUD, GetSubcategories (AJAX), GetImage |
| **CategoryAdminController** | Admin/Category | Category CRUD |
| **SubcategoryAdminController** | Admin/Subcategory | Subcategory CRUD |
| **OrderAdminController** | Admin/Order | Order management (Index, Details, Edit status) |
| **RoleAdminController** | Admin/Role | Role management (requires "Administrators") |
| **SettingsAdminController** | Admin/Settings | App settings (requires "Administrators") |

**Authorization Patterns:**
- Public controllers: Mix of `[Authorize]` and `[AllowAnonymous]`
- Admin controllers: All require `[Authorize(Roles = "Administrators, Staff")]`
- Sensitive actions: `[Authorize(Roles = "Administrators")]` only

**Pain Point:** Controllers inherit from `Controller` base class with limited shared functionality. No consistent error handling or response patterns. FastEndpoints would enforce consistent request/response DTOs and validation.

---

#### 3.1.4 Custom Filters

**Location:** `E-Shop-Engine.Website/CustomFilters/`

##### ReturnUrlAttribute
**Purpose:** Save and restore return URLs for post-login redirects

**Usage:** Applied to actions that might redirect to login (e.g., `/Cart/Details`)

**Pain Point:** Custom attribute for simple redirect logic. ASP.NET Core's `ReturnUrl` handling is built-in.

##### ResetDataDictionariesAttribute
**Purpose:** Clear sorting/filtering state stored in TempData

**Pain Point:** Workaround for stateful UI concerns. Modern SPAs or stateless APIs avoid this complexity.

##### WebApiExceptionFilterAttribute
**Purpose:** Global error handling for Web API endpoints

**Pain Point:** Separate filter for Web API vs. MVC. ASP.NET Core unifies exception handling across all endpoints.

---

#### 3.1.5 Custom Model Binders

**Location:** `E-Shop-Engine.Website/CustomModelBinders/`

##### DecimalModelBinder
**Purpose:** Handle decimal input across different cultures (comma vs. period decimal separator)

**Registration:**
```csharp
ModelBinders.Binders.Add(typeof(decimal), new DecimalModelBinder());
```

**Pain Point:** Manual culture handling for decimals. ASP.NET Core has better globalization support and model binding customization.

---

#### 3.1.6 Views & Razor

**Total Views:** 43 full views + 13 partials = 56 total  
**View Engine:** Razor (.cshtml)  
**Layout:** Shared `_Layout.cshtml` with Bootstrap 4 styling

**View Breakdown:**
- **Account:** 13 views (Login, Register, Profile, ChangePassword, ForgotPassword, etc.)
- **Product/Category/Subcategory:** 4 views (product details, category listings)
- **Cart/Order/Payment:** 6 views (cart details, order history, checkout)
- **Home:** 3 views (index, contact, navigation partials)
- **Admin Area:** 21 views (CRUD forms for all admin entities)
- **Shared Partials:** `_Layout.cshtml`, `_LoginPartial.cshtml`, `_ValidationScripts.cshtml`

**Common Patterns:**
- `@Html.BeginForm()` for form generation
- `@Html.ValidationSummary()` for validation messages
- `@Html.DisplayFor()` / `@Html.EditorFor()` for data binding
- AJAX forms with `data-ajax-*` attributes (jQuery Unobtrusive Ajax)
- `@Html.Partial()` for reusable components (e.g., product cards, navigation)
- Custom helpers: `@Html.SortableColumn()`, `@Html.BackButton()`

**Pain Point:** Server-rendered views with jQuery-based interactivity. Modern SPAs (React, Vue, Blazor) or HTMX would improve user experience and performance.

---

#### 3.1.7 Frontend Assets

**JavaScript Libraries:**
- jQuery 3.3.1 (core library)
- jQuery Validate 1.17.0 (client-side validation)
- jQuery Unobtrusive Validation (data-val-* attributes)
- jQuery Unobtrusive Ajax (data-ajax-* attributes)
- Bootstrap 4.1.3 JS (modals, dropdowns, tooltips)
- Modernizr 2.8.3 (feature detection)
- X.PagedList 7.6.0 (pagination controls)

**CSS Frameworks:**
- Bootstrap 4.1.3 (responsive grid, components)
- Custom CSS (site-specific styles)

**Bundling:**
- `~/Bundles/universal` — Core scripts (jQuery, Bootstrap, Modernizr)
- `~/Bundles/validate` — Validation scripts
- `~/Content/css` — All CSS files

**Pain Point:** Legacy bundling framework, no modern JavaScript build tools (webpack, Vite). No TypeScript. No tree-shaking or code splitting.

---

### 3.2 Business Logic Layer Components

#### 3.2.1 Repository Pattern

**Location:** `E-Shop-Engine.Services/Repositories/`

**Interface Hierarchy:**
```csharp
IRepository<T> where T : DbEntity
    |- IProductRepository : IRepository<Product>
    |- ICategoryRepository : IRepository<Category>
    |- ISubcategoryRepository : IRepository<Subcategory>
    |- IOrderRepository : IRepository<Order>
    |- ICartRepository : IRepository<Cart>
    |- ISettingsRepository : IRepository<Settings>
```

**Generic Repository Methods:**
- `GetById(int id)` — Find entity by primary key
- `GetAll()` — Retrieve all entities
- `Add(T entity)` — Insert new entity
- `Update(T entity)` — Update existing entity
- `Delete(T entity)` — Remove entity
- `Find(Expression<Func<T, bool>> predicate)` — Query with predicate

**Specific Repository Extensions:**
- **IProductRepository:** `GetByCategory()`, `GetByCatalogNumber()`, `GetSpecialOffers()`, `Search(searchTerm)`
- **ICartRepository:** `GetByUserId()`, `GetTotalPrice()`
- **IOrderRepository:** `GetByUserId()`, `GetByOrderNumber()`, `UpdateOrderStatus()`

**Pain Point:** Generic repository pattern adds abstraction without clear benefits. Modern EF Core practices recommend using `DbContext` directly or thin query/command layers. FastEndpoints encourages endpoint-specific data access.

---

#### 3.2.2 Unit of Work Pattern

**Interface:** `IUnitOfWork`  
**Implementation:** `UnitOfWork` class wraps `AppDbContext`

**Purpose:** Coordinate multiple repository operations in a single transaction

**Key Methods:**
```csharp
void SaveChanges();
Task SaveChangesAsync();
void Dispose();
```

**Usage Pattern:**
```csharp
using (var uow = new UnitOfWork(dbContext))
{
    productRepo.Add(newProduct);
    categoryRepo.Update(category);
    await uow.SaveChangesAsync();
}
```

**Pain Point:** Unit of Work is redundant when using EF's `DbContext` (which already implements this pattern). Adds unnecessary abstraction and boilerplate.

---

#### 3.2.3 Business Services

**Location:** `E-Shop-Engine.Services/Services/`

##### IMailingService / MailingService
**Purpose:** Send transactional emails (order confirmations, password resets)

**Methods:**
- `SendEmailAsync(to, subject, body)`
- `SendOrderConfirmationAsync(order)`
- `SendPasswordResetEmailAsync(user, resetToken)`

**Implementation:** Uses SMTP client configured in `Web.config`

**Pain Point:** Direct SMTP dependency. Modern approach: queue-based email sending (Azure Service Bus, RabbitMQ) for resilience and scalability.

##### IPaymentService / PaymentService Implementations
**Purpose:** Process payments via external gateways

**Implementations:**
- `DotPayPaymentService` — DotPay payment gateway integration

**Methods:**
- `InitiatePayment(order)` — Start payment flow
- `VerifyPayment(transactionId)` — Confirm payment completion
- `HandleCallback(paymentResponse)` — Process gateway callback

**Pain Point:** Tightly coupled to specific payment provider. Modern pattern: adapter pattern or strategy pattern for swappable payment providers.

---

### 3.3 Data Access Layer Components

#### 3.3.1 AppDbContext

**File:** `E-Shop-Engine.Services/Data/AppDbContext.cs`  
**Inherits:** `IdentityDbContext<AppUser>` (ASP.NET Identity integration)

**DbSets:**
```csharp
DbSet<Product> Products
DbSet<Category> Categories
DbSet<Subcategory> Subcategories
DbSet<Order> Orders
DbSet<Cart> Carts
DbSet<CartLine> CartLines
DbSet<Address> Addresses
DbSet<Settings> Settings

// Inherited from IdentityDbContext:
DbSet<AppUser> Users
DbSet<AppRole> Roles
DbSet<IdentityUserRole> UserRoles
DbSet<IdentityUserLogin> UserLogins
DbSet<IdentityUserClaim> UserClaims
```

**Connection String:** Named connection `"ShopEngineDb"` from `Web.config`

**Constructor:**
```csharp
public AppDbContext() : base("ShopEngineDb") { }
```

**Pain Point:** Implicit connection string resolution. ASP.NET Core uses dependency-injected options pattern for explicit configuration.

---

#### 3.3.2 Entity Configurations (Fluent API)

**Location:** `E-Shop-Engine.Services/Data/EntitiesConfigurations/`

**Configuration Classes:**
- `ProductEntityConfig` — Product table configuration
- `CategoryEntityConfig` — Category relationships
- `SubcategoryEntityConfig` — Subcategory foreign keys
- `OrderEntityConfig` — Order relationships
- `CartEntityConfig` — Cart-User relationship
- `CartLineEntityConfig` — Cart-Product many-to-many via CartLine
- `AddressEntityConfig` — Address-User one-to-one
- `UserEntityConfig` — AppUser custom properties

**OnModelCreating Example:**
```csharp
protected override void OnModelCreating(DbModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    // Remove cascade delete conventions
    modelBuilder.Conventions.Remove<ManyToManyCascadeDeleteConvention>();
    modelBuilder.Conventions.Remove<OneToManyCascadeDeleteConvention>();

    // Identity configuration
    modelBuilder.Entity<IdentityUserLogin>().HasKey<string>(l => l.UserId);
    modelBuilder.Entity<IdentityRole>().HasKey<string>(r => r.Id);
    modelBuilder.Entity<IdentityUserRole>().HasKey(r => new { r.RoleId, r.UserId });
    modelBuilder.Entity<AppRole>().ToTable("AppRoles");

    // Apply custom configurations
    modelBuilder.Configurations.Add(new ProductEntityConfig());
    modelBuilder.Configurations.Add(new CategoryEntityConfig());
    // ... etc
}
```

**Pain Point:** EF6 Fluent API is verbose. EF Core has improved configuration discovery (IEntityTypeConfiguration<T> auto-discovery via reflection).

---

#### 3.3.3 EF6 Migrations

**Location:** `E-Shop-Engine.Services/Migrations/`  
**Migration Tool:** EF6 Code First Migrations (Package Manager Console commands)

**Sample Migrations:**
- `201808072054560_Init.cs` — Initial schema creation
- `201808191919027_Add SpecialOffer prop to Product.cs` — Feature additions

**Commands:**
- `Add-Migration MigrationName` — Create new migration
- `Update-Database` — Apply migrations to database
- `Update-Database -TargetMigration MigrationName` — Rollback

**Pain Point:** EF6 migrations stored in Services project (not at data layer boundary). EF Core migrations are more modular and support multiple DbContext instances cleanly.

---

### 3.4 Domain Layer Components

#### 3.4.1 Domain Entities

**Location:** `E-Shop-Engine.Domain/DomainModel/`  
**Base Class:** `DbEntity` (contains `Id` property)

**Core Entities:**

##### Product
```csharp
public class Product : DbEntity
{
    public string CatalogNumber { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public decimal Price { get; set; }
    public int NumberInStock { get; set; }
    public byte[] ImageData { get; set; }
    public string ImageMimeType { get; set; }
    public bool ShowAsSpecialOffer { get; set; }
    public bool ShowAtMainPage { get; set; }
    public DateTime Created { get; set; }
    public DateTime? Edited { get; set; }
    
    // Foreign keys & navigation properties
    public int CategoryID { get; set; }
    public Category Category { get; set; }
    public int? SubcategoryID { get; set; }
    public Subcategory Subcategory { get; set; }
    public ICollection<CartLine> CartLines { get; set; }
}
```

##### Order
```csharp
public class Order : DbEntity
{
    public string OrderNumber { get; set; }
    public DateTime Created { get; set; }
    public DateTime? Finished { get; set; }
    public AppUser AppUser { get; set; }
    public Cart Cart { get; set; }
    public decimal Payment { get; set; }
    public bool IsPaid { get; set; }
    public string PaymentMethod { get; set; }
    public string TransactionNumber { get; set; }
    public OrderStatus OrderStatus { get; set; }
}
```

**OrderStatus Enum:**
```csharp
public enum OrderStatus
{
    WaitingForPayment,
    Processing,
    Shipped,
    Delivered,
    Cancelled
}
```

##### Cart & CartLine
```csharp
public class Cart : DbEntity
{
    public AppUser AppUser { get; set; }
    public ICollection<CartLine> CartLines { get; set; }
}

public class CartLine : DbEntity
{
    public int Quantity { get; set; }
    public Cart Cart { get; set; }
    public Product Product { get; set; }
}
```

**Pain Point:** Anemic domain model (data structures without behavior). Domain-Driven Design would encapsulate business logic within entities (e.g., `Cart.AddItem()`, `Order.MarkAsPaid()`).

---

#### 3.4.2 Identity Model

**Location:** `E-Shop-Engine.Domain/DomainModel/IdentityModel/`

##### AppUser
```csharp
public class AppUser : IdentityUser
{
    public string Name { get; set; }
    public string Surname { get; set; }
    public DateTime Created { get; set; }
    public Address Address { get; set; }
    public ICollection<Order> Orders { get; set; }
    public ICollection<Cart> Carts { get; set; }
}
```

##### AppRole
```csharp
public class AppRole : IdentityRole
{
    // Inherits: Id, Name
}
```

**Pain Point:** ASP.NET Identity 2 has older schema and limited extensibility. ASP.NET Core Identity is more flexible and supports custom claim-based policies.

---

#### 3.4.3 Domain Interfaces

**Location:** `E-Shop-Engine.Domain/Abstract/`

**Key Interfaces:**
- `IRepository<T>` — Generic repository contract
- `IProductRepository`, `ICartRepository`, etc. — Specific repository contracts
- `IUnitOfWork` — Transaction coordination
- `IAppDbContext` — DbContext abstraction
- `IMailingService` — Email service contract
- `IPaymentService` — Payment gateway abstraction

**Pain Point:** Over-abstraction with interfaces for every dependency. Modern approach: depend on concrete implementations where appropriate, use interfaces only for genuine polymorphism or testing boundaries.

---

### 3.5 Infrastructure Components

#### 3.5.1 ASP.NET Identity

**Version:** ASP.NET Identity 2.2.2  
**Storage:** Entity Framework 6 with SQL Server

**Key Components:**
- `AppUserManager : UserManager<AppUser>` — User CRUD operations, password management
- `AppRoleManager : RoleManager<AppRole>` — Role CRUD operations
- `AppUserStore : UserStore<AppUser>` — Data access for users
- `AppSignInManager : SignInManager<AppUser, string>` — Sign-in/sign-out operations

**Password Configuration:**
```csharp
PasswordValidator = new PasswordValidator
{
    RequiredLength = 8,
    RequireNonLetterOrDigit = true,
    RequireDigit = true,
    RequireLowercase = true,
    RequireUppercase = true
}
```

**Security Features:**
- Security stamp validation (30-minute interval)
- Password hashing (PBKDF2)
- Account lockout support
- Email confirmation tokens
- Password reset tokens

**Pain Point:** ASP.NET Identity 2 lacks modern features like Two-Factor Authentication (2FA) breadth, external login providers flexibility, and claims-based policies found in ASP.NET Core Identity.

---

#### 3.5.2 Autofac Dependency Injection

**Version:** Autofac 4.0.1 with MVC/OWIN integration

**Registration Patterns:**
```csharp
// InstancePerRequest — Scoped to HTTP request
builder.RegisterType<AppDbContext>().As<IAppDbContext>().InstancePerRequest();

// InstancePerLifetimeScope — Scoped to container lifetime
builder.Register(c => AutoMapperConfig.Register()).As<IMapper>().InstancePerLifetimeScope();

// Singleton — Registered once
builder.RegisterType<SettingsRepository>().As<ISettingsRepository>();
```

**Pain Point:** Autofac is powerful but overkill for many scenarios. ASP.NET Core's built-in DI is simpler, faster, and integrates seamlessly with framework features.

---

#### 3.5.3 AutoMapper

**Version:** AutoMapper 7.0.1

**Purpose:** Map domain entities to ViewModels and vice versa

**Example Mappings:**
```csharp
CreateMap<Product, ProductViewModel>();
CreateMap<ProductViewModel, Product>();
CreateMap<Category, CategoryViewModel>()
    .ForMember(dest => dest.ProductCount, opt => opt.MapFrom(src => src.Products.Count));
```

**Usage in Controllers:**
```csharp
var viewModel = _mapper.Map<ProductViewModel>(product);
```

**Pain Point:** AutoMapper 7.0 uses older configuration API. Modern versions have better performance and compile-time checking. Alternatively, manual mapping or source generators (like Mapperly) avoid reflection overhead.

---

#### 3.5.4 NLog Logging

**Version:** NLog 4.5.10  
**Configuration:** `NLog.config` in E-Shop-Engine.Services

**Log Targets:**
- File logging (likely to `App_Data/logs/`)
- Console logging (development)

**Log Levels:** Trace, Debug, Info, Warn, Error, Fatal

**Usage Pattern:**
```csharp
private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

Logger.Info("User {UserId} logged in", userId);
Logger.Error(ex, "Failed to process order {OrderId}", orderId);
```

**Pain Point:** NLog is configured separately from application settings. ASP.NET Core's `ILogger<T>` with structured logging (Serilog, Seq) provides better integration and query capabilities.

---

#### 3.5.5 Asset Bundling & Minification

**Framework:** ASP.NET Web Optimization (BundleConfig.cs)

**Bundles:**
```csharp
bundles.Add(new ScriptBundle("~/Bundles/universal").Include(
    "~/Scripts/jquery-{version}.js",
    "~/Scripts/modernizr-{version}.js",
    "~/Scripts/bootstrap.bundle.min.js"));

bundles.Add(new StyleBundle("~/Content/css").Include(
    "~/Content/*.css"));
```

**Rendering in Views:**
```cshtml
@Scripts.Render("~/Bundles/universal")
@Styles.Render("~/Content/css")
```

**Pain Point:** Limited optimization features. No tree-shaking, code splitting, or modern module formats (ESM). Build tools like Vite or webpack offer superior performance.

---

## 4. Request Flow

### 4.1 Typical HTTP Request Lifecycle

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant Browser
    participant IIS
    participant OWIN
    participant AuthMiddleware as OWIN Auth Middleware
    participant Routing as MVC Routing
    participant Controller
    participant Service as Business Service
    participant Repository
    participant DbContext as AppDbContext
    participant Database as SQL Server
    participant View as Razor View
    
    User->>Browser: Click "View Product Details"
    Browser->>IIS: GET /Product/Details/123
    
    IIS->>OWIN: HTTP Request
    Note over OWIN: OWIN Pipeline Start
    
    OWIN->>AuthMiddleware: Authenticate Request
    AuthMiddleware->>AuthMiddleware: Validate Cookie
    AuthMiddleware->>AuthMiddleware: Load User Claims
    
    AuthMiddleware->>Routing: Authenticated Context
    Routing->>Routing: Match Route: Product/Details/{id}
    Routing->>Controller: Invoke ProductController.Details(123)
    
    Note over Controller: Autofac resolves dependencies:<br/>IProductRepository, IMapper
    
    Controller->>Repository: GetById(123)
    Repository->>DbContext: Products.Find(123)
    DbContext->>Database: SELECT * FROM Products WHERE Id = 123
    Database-->>DbContext: Product data
    DbContext-->>Repository: Product entity
    Repository-->>Controller: Product entity
    
    Controller->>Controller: AutoMapper: Product → ProductViewModel
    Controller->>View: Return View(productViewModel)
    
    View->>View: Render Razor template
    View->>View: Execute @Html helpers
    View->>View: Render Scripts.Render("~/Bundles/...")
    
    View-->>Controller: HTML response
    Controller-->>Routing: ActionResult
    Routing-->>OWIN: HTTP Response
    OWIN-->>IIS: Complete Pipeline
    IIS-->>Browser: HTTP 200 + HTML
    Browser-->>User: Display Product Page
```

### 4.2 Authentication Flow (Login)

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant Browser
    participant Controller as AccountController
    participant UserManager as AppUserManager
    participant SignInManager as AppSignInManager
    participant DbContext as AppDbContext
    participant Database as SQL Server
    participant OWIN as OWIN Auth
    
    User->>Browser: Enter email/password, click Login
    Browser->>Controller: POST /Account/Login
    
    Controller->>Controller: ValidateModel(loginViewModel)
    alt Model validation fails
        Controller-->>Browser: Return View with errors
    end
    
    Controller->>UserManager: FindByEmailAsync(email)
    UserManager->>DbContext: Users.FirstOrDefault(u => u.Email == email)
    DbContext->>Database: SELECT * FROM AspNetUsers WHERE Email = @email
    Database-->>DbContext: User data
    DbContext-->>UserManager: AppUser entity
    UserManager-->>Controller: AppUser
    
    alt User not found
        Controller-->>Browser: Invalid login attempt
    end
    
    Controller->>SignInManager: PasswordSignInAsync(email, password, ...)
    SignInManager->>UserManager: CheckPasswordAsync(user, password)
    UserManager->>UserManager: Hash password, compare with stored hash
    UserManager-->>SignInManager: Password valid
    
    SignInManager->>UserManager: GetRolesAsync(user)
    UserManager->>DbContext: JOIN UserRoles, Roles WHERE UserId = @userId
    DbContext->>Database: SELECT Role.Name FROM UserRoles JOIN Roles...
    Database-->>DbContext: Role list
    DbContext-->>UserManager: ["Customer"] or ["Administrators"]
    UserManager-->>SignInManager: User roles
    
    SignInManager->>OWIN: CreateUserIdentity(user, roles)
    OWIN->>OWIN: Generate authentication cookie
    OWIN-->>SignInManager: ClaimsIdentity
    
    SignInManager->>OWIN: SignIn(identity, isPersistent)
    OWIN->>OWIN: Set authentication cookie in response
    OWIN-->>Controller: SignInResult.Success
    
    Controller-->>Browser: RedirectToAction("Index", "Home")
    Browser->>Browser: Store authentication cookie
    Browser-->>User: Redirect to homepage (logged in)
```

### 4.3 AJAX Request Flow (Add to Cart)

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant Browser
    participant jQuery
    participant Controller as CartController
    participant CartRepo as CartRepository
    participant ProductRepo as ProductRepository
    participant DbContext as AppDbContext
    participant Database
    
    User->>Browser: Click "Add to Cart" button
    Browser->>jQuery: data-ajax-url="/Cart/AddItem"
    
    jQuery->>Controller: POST /Cart/AddItem {productId: 123, quantity: 2}
    
    Controller->>Controller: Get current user ID from HttpContext.User
    Controller->>CartRepo: GetByUserId(userId)
    CartRepo->>DbContext: Carts.Include(c => c.CartLines).FirstOrDefault(...)
    DbContext->>Database: SELECT * FROM Carts WHERE UserId = @userId
    Database-->>DbContext: Cart + CartLines
    DbContext-->>CartRepo: Cart entity
    CartRepo-->>Controller: Cart
    
    alt Cart doesn't exist
        Controller->>CartRepo: Add(new Cart { AppUser = user })
        CartRepo->>DbContext: Carts.Add(cart)
    end
    
    Controller->>ProductRepo: GetById(123)
    ProductRepo->>DbContext: Products.Find(123)
    DbContext->>Database: SELECT * FROM Products WHERE Id = 123
    Database-->>DbContext: Product
    DbContext-->>ProductRepo: Product entity
    ProductRepo-->>Controller: Product
    
    Controller->>Controller: Check if product already in cart
    alt Product in cart
        Controller->>Controller: cartLine.Quantity += 2
    else New product
        Controller->>Controller: cart.CartLines.Add(new CartLine {...})
    end
    
    Controller->>DbContext: SaveChangesAsync()
    DbContext->>Database: UPDATE CartLines SET Quantity = ... / INSERT INTO CartLines
    Database-->>DbContext: Success
    DbContext-->>Controller: Saved
    
    Controller->>Controller: Calculate new cart total
    Controller-->>jQuery: JSON { success: true, itemCount: 5, total: 124.99 }
    
    jQuery->>jQuery: Update cart icon badge (5 items)
    jQuery->>Browser: Trigger success callback
    Browser-->>User: Show "Added to cart" notification
```

---

## 5. Pain Points & Migration Rationale

This section details the key architectural pain points in the AS-IS system that justify a migration to modern .NET 8 with FastEndpoints.

---

### Pain Point #1: Legacy .NET Framework Dependencies

**Issue:** The application targets .NET Framework 4.7, which is in maintenance mode and lacks modern C# language features, performance improvements, and cross-platform support.

**Impact:**
- Cannot deploy to Linux containers (IIS/Windows hosting required)
- Missing C# 10+ features (records, global usings, file-scoped namespaces, pattern matching enhancements)
- No Span<T>, ValueTask, or other performance primitives
- Slower startup and request processing vs. .NET 8
- Security updates limited; .NET Framework 4.8.1 is final version

**Code Example:**
```csharp
// Current: .NET Framework 4.7 limitations
public class ProductViewModel
{
    public int Id { get; set; }
    public string Name { get; set; }
    public decimal Price { get; set; }
    // Cannot use record types, init-only properties, etc.
}

// Modern .NET 8 with records
public record ProductViewModel(int Id, string Name, decimal Price);
```

**Migration Benefit:**
- ✅ Cross-platform deployment (Linux, Docker, Kubernetes)
- ✅ 3-5x performance improvement (benchmarks show .NET 8 is significantly faster)
- ✅ Modern C# language features (records, pattern matching, nullable reference types)
- ✅ Minimal APIs or FastEndpoints for simplified endpoint definition
- ✅ Long-term support (LTS releases every 2 years)

---

### Pain Point #2: Monolithic MVC Architecture

**Issue:** The application uses traditional MVC controllers with fat controllers containing business logic, leading to tight coupling and difficult testing.

**Impact:**
- Controllers have multiple responsibilities (validation, business logic, data access)
- Difficult to test in isolation (requires mocking multiple dependencies)
- No clear separation between request/response contracts and domain logic
- Code duplication across similar endpoints (e.g., admin vs. public product listings)
- No enforced request/response validation

**Code Example (Anti-pattern):**
```csharp
// Current: Fat controller with mixed responsibilities
public class ProductController : Controller
{
    private readonly IProductRepository _productRepo;
    private readonly IMapper _mapper;
    private readonly ILogger _logger;
    
    public async Task<ActionResult> Details(int id)
    {
        // Business logic in controller
        var product = await _productRepo.GetById(id);
        if (product == null)
            return HttpNotFound();
        
        if (product.NumberInStock == 0)
            ViewBag.OutOfStock = true;
        
        // Manual mapping
        var viewModel = _mapper.Map<ProductViewModel>(product);
        
        // Logging in controller
        _logger.Info($"Product {id} viewed");
        
        return View(viewModel);
    }
}
```

**Migration with FastEndpoints:**
```csharp
// Modern: Thin endpoint with explicit request/response
public class GetProductEndpoint : Endpoint<GetProductRequest, ProductResponse>
{
    public IProductRepository ProductRepo { get; set; } = null!;
    
    public override void Configure()
    {
        Get("/api/products/{id}");
        AllowAnonymous();
    }
    
    public override async Task HandleAsync(GetProductRequest req, CancellationToken ct)
    {
        var product = await ProductRepo.GetByIdAsync(req.Id, ct);
        
        if (product is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }
        
        await SendAsync(new ProductResponse
        {
            Id = product.Id,
            Name = product.Name,
            Price = product.Price,
            InStock = product.NumberInStock > 0
        }, cancellation: ct);
    }
}

// Clear request/response contracts
public record GetProductRequest { public int Id { get; set; } }
public record ProductResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public bool InStock { get; set; }
}
```

**Migration Benefit:**
- ✅ Single Responsibility Principle (one endpoint = one operation)
- ✅ Explicit request/response DTOs (no implicit model binding surprises)
- ✅ Built-in validation with FluentValidation
- ✅ Easy unit testing (no controller base class dependencies)
- ✅ No ViewBag/ViewData/TempData magic strings

---

### Pain Point #3: OWIN Middleware Complexity

**Issue:** Authentication uses OWIN middleware with complex configuration spread across multiple files (`AutofacConfig.cs`, `IdentityAuthConfig.cs`).

**Impact:**
- Startup configuration scattered across multiple App_Start classes
- OWIN is legacy technology (superseded by ASP.NET Core middleware)
- Difficult to understand authentication flow
- Limited extensibility for custom middleware

**Code Example:**
```csharp
// Current: OWIN authentication setup (AutofacConfig.cs + IdentityAuthConfig.cs)
[assembly: OwinStartup(typeof(AutofacConfig))]
public partial class AutofacConfig
{
    public void Configuration(IAppBuilder app)
    {
        // DI setup (80+ lines in AutofacConfig.cs)
        ContainerBuilder builder = new ContainerBuilder();
        builder.RegisterType<AppDbContext>().As<IAppDbContext>().InstancePerRequest();
        // ... 50 more registrations ...
        
        IContainer container = builder.Build();
        DependencyResolver.SetResolver(new AutofacDependencyResolver(container));
        app.UseAutofacMiddleware(container);
        
        // Auth setup (in separate partial method ConfigureAuth)
        ConfigureAuth(app);
    }
}

// IdentityAuthConfig.cs (partial class)
public partial class AutofacConfig
{
    public void ConfigureAuth(IAppBuilder app)
    {
        app.UseCookieAuthentication(new CookieAuthenticationOptions
        {
            AuthenticationType = DefaultAuthenticationTypes.ApplicationCookie,
            LoginPath = new PathString("/Account/Login"),
            Provider = new CookieAuthenticationProvider
            {
                OnValidateIdentity = SecurityStampValidator.OnValidateIdentity<AppUserManager, AppUser>(
                    validateInterval: TimeSpan.FromMinutes(30),
                    regenerateIdentity: (manager, user) => user.GenerateUserIdentityAsync(manager))
            }
        });
    }
}
```

**Migration to ASP.NET Core:**
```csharp
// Modern: Single Program.cs with builder pattern
var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ShopEngineDb")));

builder.Services.AddIdentity<AppUser, AppRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
    });

builder.Services.AddFastEndpoints();

var app = builder.Build();

// Configure middleware pipeline
app.UseAuthentication();
app.UseAuthorization();
app.UseFastEndpoints();

app.Run();
```

**Migration Benefit:**
- ✅ Single, linear startup configuration in `Program.cs`
- ✅ Modern middleware pipeline (clearer order of execution)
- ✅ Better performance (ASP.NET Core middleware is faster than OWIN)
- ✅ Built-in DI container (no Autofac required for simple scenarios)
- ✅ Easier to add custom middleware (rate limiting, compression, etc.)

---

### Pain Point #4: Entity Framework 6 Limitations

**Issue:** EF6 is slower, less feature-rich, and has worse async performance than EF Core.

**Impact:**
- Slower query execution and change tracking
- No global query filters (e.g., soft delete, multi-tenancy)
- No compiled queries or split queries for large result sets
- Migrations stored in Services project (architectural boundary violation)
- No native support for JSON columns (SQL Server 2016+)
- Limited support for advanced SQL features (window functions, CTEs)

**Code Example:**
```csharp
// Current: EF6 DbContext with verbose configuration
public class AppDbContext : IdentityDbContext<AppUser>
{
    public DbSet<Product> Products { get; set; }
    
    public AppDbContext() : base("ShopEngineDb") { }
    
    protected override void OnModelCreating(DbModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Remove cascade delete globally
        modelBuilder.Conventions.Remove<ManyToManyCascadeDeleteConvention>();
        modelBuilder.Conventions.Remove<OneToManyCascadeDeleteConvention>();
        
        // Manual entity configurations
        modelBuilder.Configurations.Add(new ProductEntityConfig());
        modelBuilder.Configurations.Add(new CategoryEntityConfig());
        // ... etc
    }
}

// Separate configuration class
public class ProductEntityConfig : EntityTypeConfiguration<Product>
{
    public ProductEntityConfig()
    {
        HasKey(p => p.Id);
        Property(p => p.Name).IsRequired().HasMaxLength(200);
        Property(p => p.Price).HasPrecision(18, 2);
        // ... 20 more lines ...
    }
}
```

**Migration to EF Core:**
```csharp
// Modern: EF Core DbContext with auto-discovery
public class AppDbContext : IdentityDbContext<AppUser>
{
    public DbSet<Product> Products => Set<Product>();
    
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Auto-discover IEntityTypeConfiguration<T> implementations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        
        // Global query filter (e.g., soft delete)
        modelBuilder.Entity<Product>().HasQueryFilter(p => !p.IsDeleted);
    }
}

// Inline configuration (or separate IEntityTypeConfiguration<T>)
public class ProductEntityConfig : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).IsRequired().HasMaxLength(200);
        builder.Property(p => p.Price).HasPrecision(18, 2);
    }
}
```

**Migration Benefit:**
- ✅ 2-3x faster query performance (EF Core benchmarks)
- ✅ Better async/await support (no sync-over-async issues)
- ✅ Global query filters (soft delete, multi-tenancy, security)
- ✅ Split queries for cartesian explosion prevention
- ✅ JSON column support (store settings, metadata as JSON)
- ✅ Improved LINQ translation (more queries run server-side)

---

### Pain Point #5: Repository Pattern Over-Abstraction

**Issue:** Generic repository pattern (`IRepository<T>`) adds unnecessary abstraction without clear benefits, making it harder to write optimized queries.

**Impact:**
- Cannot write efficient queries (e.g., projections, joins, CTEs)
- Forces loading full entities even when only a few properties needed
- Extra layer of indirection (controller → repository → DbContext)
- Difficult to use EF Core advanced features (compiled queries, split queries)
- Mock-heavy unit tests instead of integration tests with in-memory DB

**Code Example:**
```csharp
// Current: Generic repository forces inefficient queries
public interface IRepository<T> where T : DbEntity
{
    T GetById(int id);  // Returns full entity
    IEnumerable<T> GetAll();  // No pagination
    void Add(T entity);
    void Update(T entity);
    void Delete(T entity);
}

// Controller forced to load full entity when only need name/price
public class ProductController : Controller
{
    private readonly IProductRepository _productRepo;
    
    public ActionResult List()
    {
        // Loads ALL products with ALL properties (inefficient)
        var products = _productRepo.GetAll();
        
        // Only use Name and Price, but loaded Images, Descriptions, etc.
        var viewModels = products.Select(p => new ProductListItemViewModel
        {
            Name = p.Name,
            Price = p.Price
        });
        
        return View(viewModels);
    }
}
```

**Migration: Direct DbContext Usage or Thin Query Handlers:**
```csharp
// Modern: Direct query with projection (FastEndpoints)
public class ListProductsEndpoint : EndpointWithoutRequest<List<ProductListItem>>
{
    public AppDbContext Db { get; set; } = null!;
    
    public override void Configure()
    {
        Get("/api/products");
        AllowAnonymous();
    }
    
    public override async Task HandleAsync(CancellationToken ct)
    {
        // Efficient query: only select needed columns
        var products = await Db.Products
            .Where(p => p.NumberInStock > 0)
            .OrderBy(p => p.Name)
            .Select(p => new ProductListItem
            {
                Id = p.Id,
                Name = p.Name,
                Price = p.Price
            })
            .ToListAsync(ct);
        
        await SendAsync(products, cancellation: ct);
    }
}

// Or use MediatR/CQRS with query handlers
public record GetProductListQuery : IRequest<List<ProductListItem>>;

public class GetProductListHandler : IRequestHandler<GetProductListQuery, List<ProductListItem>>
{
    private readonly AppDbContext _db;
    
    public GetProductListHandler(AppDbContext db) => _db = db;
    
    public async Task<List<ProductListItem>> Handle(GetProductListQuery request, CancellationToken ct)
    {
        return await _db.Products
            .Select(p => new ProductListItem { Id = p.Id, Name = p.Name, Price = p.Price })
            .ToListAsync(ct);
    }
}
```

**Migration Benefit:**
- ✅ Write efficient, optimized queries (projections, joins, grouping)
- ✅ Use EF Core advanced features (compiled queries, split queries, lazy loading)
- ✅ Integration tests with in-memory DB (no mocking)
- ✅ Clearer code (no abstraction hiding actual query logic)
- ✅ Better performance (load only needed data)

---

### Pain Point #6: ASP.NET Identity 2 Legacy Schema

**Issue:** ASP.NET Identity 2 has older table schema, limited extensibility, and lacks modern auth features.

**Impact:**
- No built-in Two-Factor Authentication (2FA) support
- Limited external login provider integration (Google, Microsoft, etc.)
- Claims-based authorization is cumbersome
- Password reset tokens stored in database (security concern)
- No built-in account lockout policies (can be added but not default)

**Code Example:**
```csharp
// Current: Manual password reset flow
public async Task<ActionResult> ForgotPassword(UserResetPasswordViewModel model)
{
    var user = await _userManager.FindByEmailAsync(model.Email);
    if (user == null) return View("ForgotPasswordConfirmation");
    
    // Generate token (stored in DB)
    var code = await _userManager.GeneratePasswordResetTokenAsync(user.Id);
    
    // Manually construct callback URL
    var callbackUrl = Url.Action("ResetPassword", "Account", 
        new { userId = user.Id, code = code }, protocol: Request.Url.Scheme);
    
    // Send email
    await _mailingService.SendEmailAsync(user.Email, "Reset Password",
        $"Please reset your password by clicking here: <a href='{callbackUrl}'>link</a>");
    
    return View("ForgotPasswordConfirmation");
}
```

**Migration to ASP.NET Core Identity:**
```csharp
// Modern: Built-in 2FA, external logins, claims-based auth
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddIdentity<AppUser, AppRole>(options =>
{
    // Password settings
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireUppercase = true;
    
    // Lockout settings
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
    
    // User settings
    options.User.RequireUniqueEmail = true;
    
    // Sign-in settings
    options.SignIn.RequireConfirmedEmail = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// External authentication
builder.Services.AddAuthentication()
    .AddGoogle(options =>
    {
        options.ClientId = builder.Configuration["Google:ClientId"];
        options.ClientSecret = builder.Configuration["Google:ClientSecret"];
    })
    .AddMicrosoftAccount(options =>
    {
        options.ClientId = builder.Configuration["Microsoft:ClientId"];
        options.ClientSecret = builder.Configuration["Microsoft:ClientSecret"];
    });
```

**Migration Benefit:**
- ✅ Built-in 2FA support (TOTP, SMS, authenticator apps)
- ✅ Easy external login integration (Google, Microsoft, Facebook)
- ✅ Claims-based authorization (more flexible than role-based)
- ✅ Built-in account lockout, email confirmation
- ✅ Modern security practices (e.g., data protection API for tokens)

---

### Pain Point #7: jQuery-Heavy Frontend with Server-Rendered Views

**Issue:** Frontend uses jQuery for interactivity with server-rendered Razor views, leading to full page reloads, poor user experience, and maintenance challenges.

**Impact:**
- Full page reloads for simple updates (e.g., add to cart)
- Mixing server-side and client-side rendering (hard to maintain)
- No state management (ViewBag, TempData, Session used for state)
- Client-side validation duplicates server-side logic
- Difficult to build rich, interactive UIs (modals, real-time updates)

**Code Example:**
```html
<!-- Current: jQuery AJAX with data-ajax-* attributes -->
<form data-ajax="true" 
      data-ajax-method="POST" 
      data-ajax-url="@Url.Action("AddItem", "Cart")"
      data-ajax-success="onCartUpdated">
    <input type="hidden" name="productId" value="@Model.Id" />
    <input type="number" name="quantity" value="1" />
    <button type="submit" class="btn btn-primary">Add to Cart</button>
</form>

<script>
function onCartUpdated(response) {
    // Update cart badge with jQuery
    $('#cart-count').text(response.itemCount);
    
    // Show notification
    alert('Added to cart!');
}
</script>
```

**Migration Options:**

**Option A: Keep Server-Rendered with HTMX (Lightweight):**
```html
<!-- Modern: HTMX for partial updates (no jQuery) -->
<form hx-post="/api/cart/add" 
      hx-target="#cart-count" 
      hx-swap="innerHTML">
    <input type="hidden" name="productId" value="123" />
    <input type="number" name="quantity" value="1" />
    <button type="submit" class="btn btn-primary">Add to Cart</button>
</form>

<!-- Cart count updated automatically -->
<span id="cart-count">0</span>
```

**Option B: Modern SPA with React/Vue:**
```tsx
// React component for Add to Cart
function AddToCartButton({ productId }: { productId: number }) {
    const [cartCount, setCartCount] = useState(0);
    
    const handleAddToCart = async () => {
        const response = await fetch('/api/cart/add', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ productId, quantity: 1 })
        });
        
        const data = await response.json();
        setCartCount(data.itemCount);
        
        toast.success('Added to cart!');
    };
    
    return (
        <>
            <button onClick={handleAddToCart} className="btn btn-primary">
                Add to Cart
            </button>
            <span>Cart: {cartCount}</span>
        </>
    );
}
```

**Migration Benefit:**
- ✅ No full page reloads (SPA or HTMX partial updates)
- ✅ Better user experience (instant feedback, loading states)
- ✅ State management (React Context, Redux, Zustand)
- ✅ Component reusability (shared UI components)
- ✅ TypeScript support (type-safe frontend)

---

### Pain Point #8: Bundling & Minification (ASP.NET Optimization)

**Issue:** Legacy bundling framework lacks modern features like tree-shaking, code splitting, and ES modules support.

**Impact:**
- Large bundle sizes (download entire jQuery even if only using 10% of features)
- No tree-shaking (dead code included in bundles)
- No code splitting (can't lazy-load routes)
- No support for modern JavaScript (ES6 modules, import/export)
- Slow build times (BundleConfig runs on every build)

**Code Example:**
```csharp
// Current: BundleConfig.cs
public class BundleConfig
{
    public static void RegisterBundles(BundleCollection bundles)
    {
        bundles.Add(new ScriptBundle("~/Bundles/universal").Include(
            "~/Scripts/jquery-{version}.js",        // ~90KB minified
            "~/Scripts/modernizr-{version}.js",     // ~15KB
            "~/Scripts/bootstrap.bundle.min.js"));  // ~80KB
        
        // Total: ~185KB for every page (no code splitting)
        
        BundleTable.EnableOptimizations = true;  // Only in Release mode
    }
}
```

**Migration to Modern Build Tools:**

**Option A: Vite (Recommended for SPAs):**
```javascript
// vite.config.js
export default {
    build: {
        rollupOptions: {
            output: {
                manualChunks: {
                    'vendor': ['react', 'react-dom'],  // Separate vendor chunk
                    'ui': ['@mui/material']
                }
            }
        }
    }
}
```

**Option B: LibMan (Simple for Server-Rendered):**
```json
// libman.json (for CDN-based dependencies)
{
    "version": "1.0",
    "libraries": [
        {
            "library": "bootstrap@5.3.0",
            "destination": "wwwroot/lib/bootstrap/",
            "files": ["dist/css/bootstrap.min.css", "dist/js/bootstrap.bundle.min.js"]
        }
    ]
}
```

**Migration Benefit:**
- ✅ Tree-shaking (remove unused code, reduce bundle size by 50%+)
- ✅ Code splitting (lazy-load routes, components)
- ✅ Modern JavaScript (ES6 modules, async/await)
- ✅ Faster builds (Vite uses esbuild, 10-100x faster than webpack)
- ✅ Hot Module Replacement (HMR) for development

---

### Pain Point #9: Logging with NLog (File-Based)

**Issue:** NLog configured for file-based logging with limited query capabilities and no centralized log aggregation.

**Impact:**
- Log files on each web server (hard to search across instances)
- No structured logging (searching requires regex/grep)
- No alerting or monitoring (manually check log files)
- Log rotation requires manual configuration
- No correlation IDs for request tracing

**Code Example:**
```csharp
// Current: NLog file-based logging
private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

public async Task<ActionResult> CreateOrder(OrderViewModel model)
{
    Logger.Info($"User {User.Identity.Name} creating order");  // String interpolation (unstructured)
    
    try
    {
        var order = await _orderService.CreateOrderAsync(model);
        Logger.Info($"Order {order.OrderNumber} created successfully");
        return RedirectToAction("Details", new { id = order.Id });
    }
    catch (Exception ex)
    {
        Logger.Error(ex, $"Failed to create order for user {User.Identity.Name}");  // No correlation ID
        return View("Error");
    }
}
```

**Migration to Structured Logging (Serilog + Seq/Application Insights):**
```csharp
// Modern: Serilog with structured logging
public class CreateOrderEndpoint : Endpoint<CreateOrderRequest, OrderResponse>
{
    public ILogger<CreateOrderEndpoint> Logger { get; set; } = null!;
    public IOrderService OrderService { get; set; } = null!;
    
    public override async Task HandleAsync(CreateOrderRequest req, CancellationToken ct)
    {
        using (Logger.BeginScope(new { UserId = User.GetUserId(), CorrelationId = Guid.NewGuid() }))
        {
            Logger.LogInformation("Creating order for user {UserId} with {ItemCount} items", 
                User.GetUserId(), req.Items.Count);
            
            try
            {
                var order = await OrderService.CreateOrderAsync(req, ct);
                
                Logger.LogInformation("Order {OrderNumber} created successfully with total {Total:C}", 
                    order.OrderNumber, order.Total);
                
                await SendOkAsync(new OrderResponse { OrderId = order.Id }, cancellation: ct);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to create order for user {UserId}", User.GetUserId());
                await SendErrorsAsync(cancellation: ct);
            }
        }
    }
}

// Program.cs: Configure Serilog
builder.Host.UseSerilog((context, config) =>
{
    config
        .ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "EShopEngine")
        .WriteTo.Console()
        .WriteTo.Seq("http://localhost:5341")  // Centralized log aggregation
        .WriteTo.ApplicationInsights(config.GetConnectionString("AppInsights"), 
            TelemetryConverter.Traces);
});
```

**Migration Benefit:**
- ✅ Structured logging (query by UserId, OrderNumber, etc.)
- ✅ Centralized log aggregation (Seq, Application Insights, ELK)
- ✅ Correlation IDs (trace requests across services)
- ✅ Alerting & monitoring (e.g., alert on >10 errors/minute)
- ✅ Better performance (async logging, batching)

---

## 6. Component Inventory Summary

### 6.1 Controllers & Actions

| Area | Controllers | Actions | Notes |
|------|-------------|---------|-------|
| **Public** | 8 | 40 | Account, Product, Category, Subcategory, Cart, Order, Payment, Home |
| **Admin** | 7 | 39 | AccountAdmin, ProductAdmin, CategoryAdmin, SubcategoryAdmin, OrderAdmin, RoleAdmin, SettingsAdmin |
| **Total** | **15** | **79** | Mix of sync/async actions, attribute routing |

**Key Patterns:**
- `[Authorize]` for authenticated actions
- `[Authorize(Roles = "Administrators, Staff")]` for admin actions
- `[AllowAnonymous]` for public actions (login, register, browse products)
- Async actions for database operations (`Task<ActionResult>`)
- AJAX actions returning `JsonResult` or `PartialViewResult`

---

### 6.2 Domain Entities & Database Schema

| Entity | Properties | Relationships | Notes |
|--------|-----------|---------------|-------|
| **Product** | 14 (including FKs) | Category (M:1), Subcategory (M:1), CartLines (1:M) | Stores images as byte[] (ImageData) |
| **Category** | 3 | Subcategories (1:M), Products (1:M) | Hierarchical catalog structure |
| **Subcategory** | 4 | Category (M:1), Products (1:M) | Optional grouping within categories |
| **Order** | 10 | AppUser (M:1), Cart (1:1) | OrderStatus enum (5 states) |
| **Cart** | 2 | AppUser (M:1), CartLines (1:M) | Persistent shopping cart |
| **CartLine** | 2 | Cart (M:1), Product (M:1) | Cart-Product join table with quantity |
| **Address** | 6 | AppUser (1:1) | Separate table for user addresses |
| **Settings** | 3 | None | Key-value configuration store |
| **AppUser** | 8+ | Address (1:1), Orders (1:M), Carts (1:M) | Extends IdentityUser |
| **AppRole** | Inherited | None | Extends IdentityRole |

**Total Tables:** 8 custom + 5 Identity = **13 tables**

---

### 6.3 Views & Frontend Components

| Category | Count | Examples |
|----------|-------|----------|
| **Full Views** | 43 | Login, ProductDetails, CategoryList, OrderHistory |
| **Partial Views** | 13 | _LoginPartial, _ProductCard, _NavMenu, _ValidationScripts |
| **Total** | **56** | Razor (.cshtml) views |

**JavaScript Libraries:**
- jQuery 3.3.1
- Bootstrap 4.1.3
- jQuery Validate 1.17.0
- X.PagedList 7.6.0
- Modernizr 2.8.3

**Bundling:**
- 3 script bundles (universal, validate, ajax)
- 1 style bundle (all CSS)

---

### 6.4 Services & Business Logic

| Service | Purpose | Dependencies |
|---------|---------|--------------|
| **MailingService** | Send transactional emails | SMTP configuration (Web.config) |
| **DotPayPaymentService** | Payment processing via DotPay | External API, IPaymentService |
| **ProductRepository** | Product CRUD & search | AppDbContext, IRepository<Product> |
| **CartRepository** | Cart management | AppDbContext, IRepository<Cart> |
| **OrderRepository** | Order processing | AppDbContext, IRepository<Order> |
| **CategoryRepository** | Category CRUD | AppDbContext, IRepository<Category> |
| **SubcategoryRepository** | Subcategory CRUD | AppDbContext, IRepository<Subcategory> |
| **SettingsRepository** | App settings | AppDbContext, IRepository<Settings> |

---

### 6.5 Infrastructure Dependencies

| Component | Version | Purpose | Migration Path |
|-----------|---------|---------|----------------|
| **ASP.NET MVC** | 5.2.6 | Web framework | → ASP.NET Core MVC or FastEndpoints |
| **Entity Framework** | 6.2.0 | ORM | → EF Core 8 |
| **ASP.NET Identity** | 2.2.2 | Authentication | → ASP.NET Core Identity |
| **Autofac** | 4.0.1 | DI container | → Built-in DI or Autofac.Extensions.DependencyInjection |
| **AutoMapper** | 7.0.1 | Object mapping | → AutoMapper 12+ or Mapperly |
| **NLog** | 4.5.10 | Logging | → Serilog or NLog.Web.AspNetCore |
| **jQuery** | 3.3.1 | Frontend library | → Modern framework (React, Vue, HTMX) or keep |
| **Bootstrap** | 4.1.3 | CSS framework | → Bootstrap 5 or Tailwind CSS |
| **X.PagedList** | 7.6.0 | Pagination | → Custom pagination or PagedList.Core |

---

### 6.6 Configuration Files

| File | Purpose | Migration |
|------|---------|-----------|
| **Web.config** | App settings, connection strings, compilation | → appsettings.json, environment variables |
| **packages.config** | NuGet packages | → Modern SDK-style .csproj (PackageReference) |
| **NLog.config** | Logging configuration | → appsettings.json with Serilog or NLog |
| **App_Start/*.cs** | Startup configuration | → Program.cs (minimal hosting model) |
| **Global.asax.cs** | Application lifecycle | → Program.cs with middleware pipeline |

---

### 6.7 Testing Infrastructure

| Component | Purpose | Notes |
|-----------|---------|-------|
| **E-Shop-Engine.UnitTests** | NUnit test project | Controller unit tests with mocking |
| **Moq** (assumed) | Mocking framework | Mock repositories, services, managers |

**Migration:**
- → xUnit or NUnit on .NET 8
- → Integration tests with WebApplicationFactory (ASP.NET Core)
- → In-memory database for data layer tests (EF Core InMemory provider)

---

## Summary

The **E-Shop-Engine** is a well-structured ASP.NET MVC 5 application with clear separation of concerns (Domain, Services, Website layers), but suffers from legacy technology choices that limit performance, scalability, and developer productivity.

**Key Strengths:**
- ✅ Clean domain model with clear entity relationships
- ✅ Repository pattern (though over-abstracted)
- ✅ ASP.NET Identity for authentication
- ✅ Comprehensive admin interface
- ✅ Test coverage (NUnit tests for controllers)

**Critical Weaknesses (Detailed in Pain Points):**
- ❌ .NET Framework 4.7 (legacy, Windows-only)
- ❌ OWIN middleware (replaced by ASP.NET Core middleware)
- ❌ EF6 (slower, fewer features than EF Core)
- ❌ Generic repository over-abstraction
- ❌ Fat MVC controllers with mixed responsibilities
- ❌ jQuery-based frontend (poor UX for modern SPAs)
- ❌ Legacy bundling (no tree-shaking, code splitting)
- ❌ File-based logging (no structured logging or centralized aggregation)
- ❌ ASP.NET Identity 2 (lacks modern auth features)

**Migration Targets:**
1. **.NET 8** — Modern runtime with 3-5x performance improvement
2. **FastEndpoints** — Thin endpoints with explicit request/response contracts
3. **EF Core 8** — Faster ORM with advanced query features
4. **ASP.NET Core Identity** — Modern authentication with 2FA, external logins
5. **Serilog** — Structured logging with centralized aggregation
6. **React/Vue or HTMX** — Modern frontend (SPA or enhanced server-rendered)
7. **Vite or LibMan** — Modern build tools with tree-shaking

**Estimated Migration Effort:**
- **Domain Layer:** Low (POCO classes, minimal changes)
- **Data Layer:** Medium (EF6 → EF Core, regenerate migrations)
- **Services Layer:** Medium (remove repository abstraction, update async patterns)
- **API Layer:** High (MVC controllers → FastEndpoints, rewrite endpoints)
- **Frontend:** High (jQuery → React/HTMX, rewrite views)
- **Auth:** Medium (ASP.NET Identity 2 → Core Identity, update cookie config)

**Next Steps:** See [02-domain-decomposition.md](02-domain-decomposition.md) for bounded context analysis and [03-to-be-architecture.md](03-to-be-architecture.md) for target architecture design.

---

**Document Version:** 1.0  
**Last Updated:** February 25, 2026  
**Total Lines:** 1041
