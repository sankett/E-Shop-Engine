# CLAUDE.md — E-Shop-Engine Codebase Guide

This file provides AI assistants with the context needed to work effectively in this repository.

---

## Project Overview

E-Shop-Engine is an **ASP.NET MVC 5 e-commerce application** built for educational purposes. It demonstrates layered architecture, repository pattern, unit of work, dependency injection, and ASP.NET Identity using the .NET Framework 4.7 ecosystem.

> **Important**: This project should NOT be used for real financial transactions without a thorough security review.

---

## Technology Stack

| Layer | Technology |
|-------|-----------|
| Web framework | ASP.NET MVC 5.2.6, ASP.NET Web API 2.2.3 |
| Runtime | .NET Framework 4.7 |
| ORM | Entity Framework 6.2.0 (Code-First) |
| DI Container | Autofac 4.0.1 (OWIN integration) |
| Object mapping | AutoMapper 7.0.1 |
| Authentication | ASP.NET Identity 2.2.2 |
| Logging | NLog 4.5.10 |
| Frontend | Bootstrap 4.1.3, jQuery 3.3.1 |
| Pagination | X.PagedList 7.6.0 |
| Payment | DotPay gateway (reference implementation) |
| Testing | NUnit 3.11.0, Moq 4.10.1, MSTest 1.3.2 |
| Database | SQL Server Express |

---

## Repository Layout

```
E-Shop-Engine/
├── E-Shop-Engine.Domain/          # Interfaces, entity models, enums
│   ├── Abstract/                  # IRepository<T>, IMailingService, etc.
│   ├── DomainModel/               # EF entities (Product, Order, Cart, …)
│   │   └── IdentityModel/         # AppUser, AppRole
│   └── Enumerables/               # OrderStatus enum
│
├── E-Shop-Engine.Services/        # Business logic and data access
│   ├── Data/                      # AppDbContext, EF entity configurations
│   │   ├── EntitiesConfigurations/# Fluent API configs per entity
│   │   └── Identity/              # Identity service wiring
│   ├── Repositories/              # Generic Repository<T> + specialised repos
│   │   └── UnitOfWork.cs          # Unit-of-work pattern
│   ├── Services/                  # MailingService, payment services
│   │   └── Payment/DotPay/        # DotPay gateway implementation
│   └── Migrations/                # EF Code-First migration history
│
├── E-Shop-Engine.Website/         # ASP.NET MVC web application
│   ├── App_Start/                 # Startup configuration
│   │   ├── AutofacConfig.cs       # Dependency injection registrations
│   │   ├── AutoMapperConfig.cs    # 20+ AutoMapper profiles
│   │   ├── RouteConfig.cs         # SEO-friendly URL routes
│   │   ├── BundleConfig.cs        # CSS/JS bundling & minification
│   │   └── FilterConfig.cs        # Global action filters
│   ├── Controllers/               # Public MVC controllers (12 total)
│   ├── Areas/Admin/               # Admin panel (7 admin controllers)
│   │   ├── Controllers/
│   │   └── Models/                # Admin-specific ViewModels
│   ├── Models/                    # Public ViewModels, SortingManager, UrlManager
│   ├── Views/                     # Razor .cshtml views
│   ├── CustomFilters/             # WebApiExceptionFilter, ReturnUrl, etc.
│   ├── Scripts/                   # jQuery, Bootstrap, custom JS
│   ├── Content/                   # CSS, images
│   ├── App_Data/                  # app.config (SMTP/payment creds), connectionString.config
│   └── Global.asax               # OWIN/MVC application entry point
│
├── E-Shop-Engine.Utilities/       # SHA hashing, ConvertPostedFile, extension methods
│
├── E-Shop-Engine.UnitTests/       # Unit tests
│   └── E-Shop-Engine.Website.UnitTests/
│       └── Controllers/AccountController/  # Per-method test files
│
└── E-Shop-Engine.sln              # Visual Studio solution
```

---

## Building the Project

The project uses **MSBuild** via Visual Studio. There is no Makefile or CLI build script.

1. Open `E-Shop-Engine.sln` in Visual Studio 2017+.
2. Restore NuGet packages (automatic on build, or **Tools → NuGet → Restore**).
3. Build with **Ctrl+Shift+B** (Debug or Release configuration).

---

## Database Setup

The project uses **SQL Server Express** with **Entity Framework Code-First Migrations**.

### Configuration files (not committed — create locally)

| File | Purpose |
|------|---------|
| `E-Shop-Engine.Website/App_Data/connectionString.config` | SQL Server connection string |
| `E-Shop-Engine.Website/App_Data/app.config` | SMTP and payment gateway credentials |

**connectionString.config** template:
```xml
<connectionStrings>
  <add name="ShopEngineDb"
       providerName="System.Data.SqlClient"
       connectionString="Data Source=.\SQLEXPRESS;Integrated Security=True;MultipleActiveResultSets=True" />
</connectionStrings>
```

**app.config** template:
```xml
<appSettings>
  <add key="SmtpUsername" value="your@email.com" />
  <add key="SmtpPassword" value="yourpassword" />
  <add key="dotPayLogin"  value="" />
  <add key="dotPayPassword" value="" />
  <add key="dotPayPIN"   value="" />
</appSettings>
```

### Applying migrations

In Visual Studio's **Package Manager Console** (set default project to `E-Shop-Engine.Services`):

```powershell
Update-Database
```

Default admin credentials (seeded): `my@email.com` / `Qwerty1!`

---

## Running Tests

Tests live in `E-Shop-Engine.UnitTests`. Run them through:

- **Visual Studio Test Explorer** (Ctrl+E, T)
- **dotnet test** / **nunit3-console** from CLI if NUnit runner is available

Test coverage is currently focused on `AccountController` methods.

---

## Architecture & Conventions

### Layered architecture

```
Controller → Service / Repository → AppDbContext → SQL Server
```

Controllers are thin. Business logic belongs in services or repositories.

### Naming conventions

| Artifact | Pattern | Example |
|---------|---------|---------|
| Controller (public) | `{Entity}Controller` | `ProductController` |
| Controller (admin) | `{Entity}AdminController` | `ProductAdminController` |
| Repository interface | `IRepository<T>` | generic |
| Repository class | `{Entity}Repository` | `ProductRepository` |
| Service interface | `I{Name}Service` | `IMailingService` |
| Service class | `{Name}Service` | `MailingService` |
| ViewModel (public) | `{Entity}ViewModel` | `ProductViewModel` |
| ViewModel (admin) | `{Entity}AdminViewModel` | `ProductAdminViewModel` |
| Test file | `{Method}MethodTests.cs` | `LoginMethodTests.cs` |

### Entity base class

All EF entities extend `DbEntity`, which provides an `ID` property. Navigation properties are `virtual` to support EF lazy loading. Collections are initialized in constructors.

### Repository & Unit of Work

- Generic `Repository<T>` handles common CRUD via `IRepository<T>`.
- Specialised repositories (e.g., `CartRepository`) extend the generic base.
- `UnitOfWork` coordinates multiple repositories in a single transaction.

### Dependency injection (Autofac)

Registration is in `AutofacConfig.cs` using `InstancePerRequest` scope for all web-layer dependencies. When adding a new service or repository:

1. Define an interface in `E-Shop-Engine.Domain/Abstract/`.
2. Implement it in `E-Shop-Engine.Services/`.
3. Register in `AutofacConfig.cs`.

### Object mapping (AutoMapper)

All entity ↔ ViewModel mappings are configured in `AutoMapperConfig.cs`. Add new profiles there — never call `Mapper.Map` without a corresponding registered mapping.

### URL routing

Custom SEO-friendly routes (defined in `RouteConfig.cs`):

| Route | URL pattern |
|-------|------------|
| Product details | `{id}/{name}` |
| Category | `Category/{name}/{id}` |
| Subcategory | `Category/{mainName}/{subName}/{id}` |
| Default MVC | `{controller}/{action}/{id}` |

### Error handling

`BaseController.OnException()` catches all unhandled exceptions, logs them via NLog, and returns a user-friendly error view. Do not swallow exceptions silently — let the base handler do its job.

### Logging

Use NLog. Inject `ILogger` (or `Logger`) rather than calling `LogManager.GetCurrentClassLogger()` in every class. Configuration lives in `E-Shop-Engine.Services/NLog.config`.

---

## Admin Area

The admin panel lives in `E-Shop-Engine.Website/Areas/Admin/`. It is protected by role-based authorization (`[Authorize(Roles = "Admin")]`). Routing is handled by `AdminAreaRegistration.cs`.

Admin controllers follow the same naming and structural conventions as public controllers but live in the `Admin` area.

---

## Payment Integrations

Payment services extend base classes `PaymentDetails` and `PaymentResponse` located in `E-Shop-Engine.Services/Services/Payment/`. The DotPay implementation is the reference example. To add a new payment provider:

1. Create a subfolder in `Services/Payment/`.
2. Implement the provider-specific request/response classes.
3. Register the service in `AutofacConfig.cs`.
4. Add a corresponding controller under `E-Shop-Engine.Website/Controllers/`.

---

## Key Files for Common Tasks

| Task | File(s) |
|------|--------|
| Add a new entity | `Domain/DomainModel/`, `Services/Data/EntitiesConfigurations/`, new migration |
| Add a new route | `Website/App_Start/RouteConfig.cs` |
| Add a new DI registration | `Website/App_Start/AutofacConfig.cs` |
| Add a new AutoMapper mapping | `Website/App_Start/AutoMapperConfig.cs` |
| Change email templates | `Services/Services/MailingService.cs` |
| Change shop settings | `Domain/DomainModel/Settings.cs`, `Areas/Admin/Controllers/SettingsAdminController.cs` |
| Modify bundling | `Website/App_Start/BundleConfig.cs` |

---

## Security Notes

- Credentials (SMTP, payment) must be kept in `App_Data/` config files, which are excluded from the web by IIS by default. Never commit real credentials.
- This project uses ASP.NET Identity with password hashing — do not roll custom auth.
- Input validation uses Data Annotations + jQuery Validation on the client side. Server-side validation must always be the source of truth.
- The project has not been audited for production use. Missing hardened security headers, rate limiting, and payment PCI compliance.

---

## Development Workflow

1. Work on a feature branch off `master`.
2. Ensure the solution builds cleanly before committing.
3. Run existing unit tests; add tests for new controller methods following the per-method file convention in `E-Shop-Engine.UnitTests`.
4. When adding new EF entities or modifying existing ones, generate a migration:
   ```powershell
   Add-Migration <DescriptiveName>
   Update-Database
   ```
5. Keep ViewModels and entities separate — use AutoMapper to translate between them.
