# E-Shop-Engine — Legacy Codebase Inventory

**Project:** E-Shop-Engine  
**Framework:** ASP.NET MVC 5 / .NET Framework 4.7  
**ORM:** Entity Framework 6.2.0  
**Generated:** February 25, 2026

---

## 1. Controllers & Actions

### Public Controllers

#### AccountController
| Action Method | HTTP | Returns | Auth | Roles |
|--------------|------|---------|------|-------|
| Index | GET | View | [Authorize] | None |
| Details | GET | ActionResult | [Authorize] | None |
| ChangePassword (GET) | GET | ActionResult | [Authorize] | None |
| ChangePassword (POST) | POST | Task\<ActionResult\> | [Authorize] | None |
| Edit (GET) | GET | ActionResult | [Authorize] | None |
| Edit (POST) | POST | Task\<ActionResult\> | [Authorize] | None |
| Login (GET) | GET | ActionResult | [AllowAnonymous] | None |
| Login (POST) | POST | Task\<ActionResult\> | [AllowAnonymous] | None |
| Logout | GET | ActionResult | None | None |
| Create (GET) | GET | ActionResult | [AllowAnonymous] | None |
| Create (POST) | POST | Task\<ActionResult\> | [AllowAnonymous] | None |
| ForgotPassword (GET) | GET | ActionResult | [AllowAnonymous] | None |
| ForgotPassword (POST) | POST | Task\<ActionResult\> | [AllowAnonymous] | None |
| ResetPassword (GET) | GET | ActionResult | [AllowAnonymous] | None |
| ResetPassword (POST) | POST | Task\<ActionResult\> | [AllowAnonymous] | None |
| AddressEdit (GET) | GET | ActionResult | [Authorize] | None |
| AddressEdit (POST) | POST | ActionResult | [Authorize] | None |
| AddressDetails | GET | ActionResult | [Authorize] | None |

**Total Actions:** 16

#### ProductController
| Action Method | HTTP | Returns | Auth | Roles |
|--------------|------|---------|------|-------|
| ProductsToPagedList | GET | PartialViewResult | None | None |
| Details | GET | ViewResult | None | None |
| Search | GET | ActionResult | None | None |
| GetImage | GET | FileContentResult | None | None |

**Total Actions:** 4

#### CategoryController
| Action Method | HTTP | Returns | Auth | Roles |
|--------------|------|---------|------|-------|
| Details | GET | ViewResult | None | None |

**Total Actions:** 1

#### SubcategoryController
| Action Method | HTTP | Returns | Auth | Roles |
|--------------|------|---------|------|-------|
| Details | GET | ViewResult | None | None |

**Total Actions:** 1

#### CartController
| Action Method | HTTP | Returns | Auth | Roles |
|--------------|------|---------|------|-------|
| CountItems | GET | ActionResult | [Authorize] | None |
| Details | GET | ActionResult | [Authorize] | None |
| AddItem | POST | ActionResult | [Authorize] | None |
| RemoveItem | POST | ActionResult | [Authorize] | None |
| RemoveLine | POST | ActionResult | [Authorize] | None |

**Total Actions:** 5

#### OrderController
| Action Method | HTTP | Returns | Auth | Roles |
|--------------|------|---------|------|-------|
| Index | GET | ActionResult | [Authorize] | None |
| Create | GET | ActionResult | [Authorize] | None |
| Checkout | POST | ActionResult | [Authorize] | None |
| Details | GET | ActionResult | [Authorize] | None |

**Total Actions:** 4

#### PaymentController
| Action Method | HTTP | Returns | Auth | Roles |
|--------------|------|---------|------|-------|
| Select | GET | ActionResult | [Authorize] | None |
| Process | POST | ActionResult | [Authorize] | None |

**Total Actions:** 2

#### HomeController
| Action Method | HTTP | Returns | Auth | Roles |
|--------------|------|---------|------|-------|
| Index | GET | ActionResult | None | None |
| Contact (GET) | GET | ActionResult | None | None |
| Contact (POST) | POST | ActionResult | None | None |
| NavList | GET | PartialViewResult | None | None |
| GetSpecialOffers | GET | PartialViewResult | None | None |
| GetSpecialOffersInDeck | GET | PartialViewResult | None | None |
| GoBack | GET | ActionResult | None | None |

**Total Actions:** 7

---

### Admin Area Controllers

#### AccountAdminController
| Action Method | HTTP | Returns | Auth | Roles |
|--------------|------|---------|------|-------|
| Index | GET | ActionResult | [Authorize] | Administrators, Staff |
| Details | GET | ActionResult | [Authorize] | Administrators, Staff |
| Delete | POST | ActionResult | [Authorize] | Administrators |
| Edit (GET) | GET | ActionResult | [Authorize] | Administrators |
| Edit (POST) | POST | ActionResult | [Authorize] | Administrators |

**Total Actions:** 5  
**Route Prefix:** Admin/AccountAdmin

#### ProductAdminController
| Action Method | HTTP | Returns | Auth | Roles |
|--------------|------|---------|------|-------|
| Index | GET | ActionResult | [Authorize] | Administrators, Staff |
| Edit (GET) | GET | ViewResult | [Authorize] | Administrators, Staff |
| Edit (POST) | POST | ActionResult | [Authorize] | Administrators, Staff |
| Create (GET) | GET | ViewResult | [Authorize] | Administrators, Staff |
| Create (POST) | POST | ActionResult | [Authorize] | Administrators, Staff |
| GetSubcategories | GET | JsonResult | [Authorize] | Administrators, Staff |
| Details | GET | ActionResult | [Authorize] | Administrators, Staff |
| Delete | POST | ActionResult | [Authorize] | Administrators, Staff |
| GetImage | GET | FileContentResult | [Authorize] | Administrators, Staff |

**Total Actions:** 9  
**Route Prefix:** Admin/Product

#### CategoryAdminController
| Action Method | HTTP | Returns | Auth | Roles |
|--------------|------|---------|------|-------|
| Index | GET | ActionResult | [Authorize] | Administrators, Staff |
| Edit (GET) | GET | ViewResult | [Authorize] | Administrators, Staff |
| Edit (POST) | POST | ActionResult | [Authorize] | Administrators, Staff |
| Create (GET) | GET | ViewResult | [Authorize] | Administrators, Staff |
| Create (POST) | POST | ActionResult | [Authorize] | Administrators, Staff |
| Details | GET | ActionResult | [Authorize] | Administrators, Staff |
| Delete | POST | ActionResult | [Authorize] | Administrators, Staff |

**Total Actions:** 7  
**Route Prefix:** Admin/Category

#### SubcategoryAdminController
| Action Method | HTTP | Returns | Auth | Roles |
|--------------|------|---------|------|-------|
| Index | GET | ActionResult | [Authorize] | Administrators, Staff |
| Edit (GET) | GET | ViewResult | [Authorize] | Administrators, Staff |
| Edit (POST) | POST | ActionResult | [Authorize] | Administrators, Staff |
| Create (GET) | GET | ViewResult | [Authorize] | Administrators, Staff |
| Create (POST) | POST | ActionResult | [Authorize] | Administrators, Staff |
| Details | GET | ActionResult | [Authorize] | Administrators, Staff |
| Delete | POST | ActionResult | [Authorize] | Administrators, Staff |

**Total Actions:** 7  
**Route Prefix:** Admin/Subcategory

#### OrderAdminController
| Action Method | HTTP | Returns | Auth | Roles |
|--------------|------|---------|------|-------|
| Index | GET | ActionResult | [Authorize] | Administrators, Staff |
| Details | GET | ActionResult | [Authorize] | Administrators, Staff |
| Edit (GET) | GET | ViewResult | [Authorize] | Administrators, Staff |
| Edit (POST) | POST | ActionResult | [Authorize] | Administrators, Staff |

**Total Actions:** 4  
**Route Prefix:** Admin/Order

#### RoleAdminController
| Action Method | HTTP | Returns | Auth | Roles |
|--------------|------|---------|------|-------|
| Index | GET | ActionResult | [Authorize] | Administrators |
| Create (GET) | GET | ActionResult | [Authorize] | Administrators |
| Create (POST) | POST | ActionResult | [Authorize] | Administrators |
| Edit (GET) | GET | ActionResult | [Authorize] | Administrators |
| Edit (POST) | POST | ActionResult | [Authorize] | Administrators |

**Total Actions:** 5  
**Route Prefix:** Admin/Role

#### SettingsAdminController
| Action Method | HTTP | Returns | Auth | Roles |
|--------------|------|---------|------|-------|
| Edit (GET) | GET | ActionResult | [Authorize] | Administrators |
| Edit (POST) | POST | ActionResult | [Authorize] | Administrators |

**Total Actions:** 2  
**Route Prefix:** Admin/Settings

---

### Controller Summary

| Area | Controllers | Total Actions |
|------|-------------|---------------|
| Public | 8 | 40 |
| Admin | 7 | 39 |
| **Total** | **15** | **79** |

---

## 2. Models & Relationships

### Domain Entities (E-Shop-Engine.Domain/DomainModel/)

#### Product
**File:** `E-Shop-Engine.Domain/DomainModel/Product.cs`

| Property | Type | Notes |
|----------|------|-------|
| Id | int | Inherited from DbEntity |
| CatalogNumber | string | Unique product identifier |
| Name | string | Product name |
| Description | string | Product description |
| Price | decimal | Product price |
| NumberInStock | int | Available inventory |
| ImageData | byte[] | Product image binary |
| ImageMimeType | string | Image content type |
| ShowAsSpecialOffer | bool | Flag for special offers (default: false) |
| ShowAtMainPage | bool | Flag for homepage display (default: false) |
| Created | DateTime | Creation timestamp |
| Edited | DateTime? | Last edit timestamp (nullable) |
| CategoryID | int | Foreign key |
| Category | Category | Navigation property |
| SubcategoryID | int? | Foreign key (nullable) |
| Subcategory | Subcategory | Navigation property |
| CartLines | ICollection\<CartLine\> | Navigation property |

#### Category
**File:** `E-Shop-Engine.Domain/DomainModel/Category.cs`

| Property | Type | Notes |
|----------|------|-------|
| Id | int | Inherited from DbEntity |
| Name | string | Category name |
| Description | string | Category description |
| Subcategories | ICollection\<Subcategory\> | Navigation property |
| Products | ICollection\<Product\> | Navigation property |

#### Subcategory
**File:** `E-Shop-Engine.Domain/DomainModel/Subcategory.cs`

| Property | Type | Notes |
|----------|------|-------|
| Id | int | Inherited from DbEntity |
| Name | string | Subcategory name |
| Description | string | Subcategory description |
| CategoryID | int | Foreign key |
| Category | Category | Navigation property |
| Products | ICollection\<Product\> | Navigation property |

#### Order
**File:** `E-Shop-Engine.Domain/DomainModel/Order.cs`

| Property | Type | Notes |
|----------|------|-------|
| Id | int | Inherited from DbEntity |
| OrderNumber | string | Unique order identifier |
| Created | DateTime | Order creation time (UTC) |
| Finished | DateTime? | Order completion time (nullable) |
| AppUser | AppUser | Navigation property |
| Cart | Cart | Navigation property |
| Payment | decimal | Payment amount |
| IsPaid | bool | Payment status (default: false) |
| PaymentMethod | string | Payment provider name |
| TransactionNumber | string | External transaction ID |
| OrderStatus | OrderStatus | Enum: WaitingForPayment, Processing, Shipped, Delivered, Cancelled |

#### Cart
**File:** `E-Shop-Engine.Domain/DomainModel/Cart.cs`

| Property | Type | Notes |
|----------|------|-------|
| Id | int | Inherited from DbEntity |
| AppUser | AppUser | Navigation property |
| CartLines | ICollection\<CartLine\> | Navigation property |

#### CartLine
**File:** `E-Shop-Engine.Domain/DomainModel/CartLine.cs`

| Property | Type | Notes |
|----------|------|-------|
| Id | int | Inherited from DbEntity |
| Quantity | int | Item quantity in cart |
| Cart | Cart | Navigation property |
| Product | Product | Navigation property |

#### Address
**File:** `E-Shop-Engine.Domain/DomainModel/Address.cs`

| Property | Type | Notes |
|----------|------|-------|
| Id | int | Inherited from DbEntity |
| Country | string | Country name |
| City | string | City name |
| Street | string | Street address |
| PostalCode | string | Postal/ZIP code |
| AppUser | AppUser | Navigation property (one-to-one) |

#### Settings
**File:** `E-Shop-Engine.Domain/DomainModel/Settings.cs`

| Property | Type | Notes |
|----------|------|-------|
| Id | int | Inherited from DbEntity |
| Name | string | Setting key |
| Value | string | Setting value |

#### AppUser (Identity Model)
**File:** `E-Shop-Engine.Domain/DomainModel/IdentityModel/AppUser.cs`

| Property | Type | Notes |
|----------|------|-------|
| Id | string | Inherited from IdentityUser |
| Email | string | User email (unique) |
| UserName | string | Login username |
| PasswordHash | string | Hashed password |
| Name | string | First name |
| Surname | string | Last name |
| Created | DateTime | Account creation date |
| Address | Address | Navigation property (one-to-one) |
| Orders | ICollection\<Order\> | Navigation property |
| Carts | ICollection\<Cart\> | Navigation property |

#### AppRole (Identity Model)
**File:** `E-Shop-Engine.Domain/DomainModel/IdentityModel/AppRole.cs`

| Property | Type | Notes |
|----------|------|-------|
| Id | string | Inherited from IdentityRole |
| Name | string | Role name (e.g., "Administrators", "Staff") |

---

### View Models (E-Shop-Engine.Website/Models/)

#### Public View Models

- **ProductViewModel** — Product display
- **CategoryViewModel** — Category with products
- **SubcategoryViewModel** — Subcategory display
- **OrderViewModel** — Order display/creation
- **CartViewModel** — Shopping cart
- **CartLineViewModel** — Cart item line
- **UserLoginViewModel** — Login form (Email, Password)
- **UserCreateViewModel** — Registration form
- **UserEditViewModel** — User profile editing
- **UserChangePasswordViewModel** — Password change (OldPassword, NewPassword, ConfirmPassword)
- **UserResetPasswordViewModel** — Password reset
- **AddressViewModel** — Address form
- **ContactViewModel** — Contact form

#### Admin View Models (E-Shop-Engine.Website/Areas/Admin/Models/)

- **ProductAdminViewModel** — Product CRUD with Categories dropdown
- **CategoryAdminViewModel** — Category CRUD
- **SubcategoryAdminViewModel** — Subcategory CRUD
- **OrderAdminViewModel** — Order management
- **UserAdminViewModel** — User management
- **RoleEditViewModel** — Role management
- **RoleModificationViewModel** — Assign users to roles
- **SettingsAdminViewModel** — Application settings

---

## 3. DbContext & DbSets

### AppDbContext
**File:** `E-Shop-Engine.Services/Data/AppDbContext.cs`  
**Inherits:** `IdentityDbContext<AppUser>` (from Microsoft.AspNet.Identity.EntityFramework)  
**Database Initializer:** `NullDatabaseInitializer<AppDbContext>`

#### DbSets

```csharp
public DbSet<Address> Addresses { get; set; }
public DbSet<Category> Categories { get; set; }
public DbSet<Order> Orders { get; set; }
public DbSet<Cart> Carts { get; set; }
public DbSet<CartLine> CartLines { get; set; }
public DbSet<Product> Products { get; set; }
public DbSet<Subcategory> Subcategories { get; set; }
public DbSet<Settings> Settings { get; set; }

// Inherited from IdentityDbContext<AppUser>:
// DbSet<AppUser> Users
// DbSet<AppRole> Roles
// DbSet<IdentityUserRole> UserRoles
// DbSet<IdentityUserLogin> UserLogins
// DbSet<IdentityUserClaim> UserClaims
```

**Total DbSets:** 8 custom + 5 Identity = **13**

#### OnModelCreating Configurations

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

    // Fluent API configurations
    modelBuilder.Configurations.Add(new AddressEntityConfig());
    modelBuilder.Configurations.Add(new CategoryEntityConfig());
    modelBuilder.Configurations.Add(new UserEntityConfig());
    modelBuilder.Configurations.Add(new OrderEntityConfig());
    modelBuilder.Configurations.Add(new CartEntityConfig());
    modelBuilder.Configurations.Add(new CartLineEntityConfig());
    modelBuilder.Configurations.Add(new ProductEntityConfig());
    modelBuilder.Configurations.Add(new SubcategoryEntityConfig());
}
```

**Entity Configurations Location:** `E-Shop-Engine.Services/Data/EntitiesConfigurations/`

#### Connection String
**Name:** `ShopEngineDb`  
**Defined in:** `E-Shop-Engine.Website/Web.config` or external config file  
**Constructor:** `public AppDbContext() : base("ShopEngineDb")`

#### Migrations
**Location:** `E-Shop-Engine.Services/Migrations/`  
**Status:** Multiple migrations exist (EF6 Code First migrations enabled)

---

## 4. Authentication & Authorization

### Authentication Mechanism
**Type:** ASP.NET Identity 2.2.2 with Cookie Authentication  
**Configuration File:** `E-Shop-Engine.Website/App_Start/IdentityAuthConfig.cs`

### Cookie Authentication Settings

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
app.UseExternalSignInCookie(DefaultAuthenticationTypes.ExternalCookie);
```

**Security Stamp Validation Interval:** 30 minutes

### Identity Configuration

#### AppUserManager
**File:** `E-Shop-Engine.Services/Data/Identity/AppUserManager.cs`  
**Inherits:** `UserManager<AppUser>`

**Password Requirements (located in AppUserManager):**
- Configurable via PasswordValidator
- Likely includes: length, uppercase, lowercase, digit, special character requirements

#### AppRoleManager
**File:** `E-Shop-Engine.Services/Data/Identity/AppRoleManager.cs`  
**Inherits:** `RoleManager<AppRole>`

### Role Names Used

1. **Administrators** — Full system access
2. **Staff** — Limited admin access (cannot delete users, manage roles, or change settings)

### Role Restrictions by Feature

| Feature | Administrators | Staff | Public |
|---------|----------------|-------|--------|
| Product Management | ✅ | ✅ | ❌ |
| Category Management | ✅ | ✅ | ❌ |
| Subcategory Management | ✅ | ✅ | ❌ |
| Order Management | ✅ | ✅ | ❌ |
| User Management (View) | ✅ | ✅ | ❌ |
| User Management (Edit/Delete) | ✅ | ❌ | ❌ |
| Role Management | ✅ | ❌ | ❌ |
| Settings Management | ✅ | ❌ | ❌ |
| Shopping/Orders | ✅ | ✅ | ✅ |

### Login/Logout Flow

**Login Endpoints:**
- GET `/Account/Login` — Display login form
- POST `/Account/Login` — Process login (async)

**Logout Endpoint:**
- GET `/Account/Logout` — Sign out and redirect

**Registration Endpoints:**
- GET `/Account/Create` — Registration form
- POST `/Account/Create` — Process registration (async)

**Password Reset Flow:**
- GET `/Account/ForgotPassword` — Request password reset
- POST `/Account/ForgotPassword` — Send reset email (async)
- GET `/Account/ResetPassword?code={token}` — Reset password form
- POST `/Account/ResetPassword` — Complete password reset (async)

**Default Redirect After Login:** `/` (Home/Index)

### Default Admin Account
**Note:** Check database seed or initialization code for default credentials. Commonly:
- Email: admin@eshop.com or similar
- Password: Must be set during initial deployment

---

## 5. NuGet Packages

**Source:** `E-Shop-Engine.Website/packages.config`

### Core Framework (.NET)
| Package | Version | Purpose |
|---------|---------|---------|
| Microsoft.AspNet.Mvc | 5.2.6 | ASP.NET MVC framework |
| Microsoft.AspNet.Razor | 3.2.6 | Razor view engine |
| Microsoft.AspNet.WebPages | 3.2.6 | Web Pages infrastructure |
| Microsoft.AspNet.WebApi | 5.2.3 | Web API framework |
| Microsoft.AspNet.WebApi.Client | 5.2.3 | HTTP client for Web API |
| Microsoft.AspNet.WebApi.Core | 5.2.3 | Web API core |
| Microsoft.AspNet.WebApi.WebHost | 5.2.3 | Web API hosting |
| Microsoft.Web.Infrastructure | 1.0.0.0 | Core web infrastructure |

### Data Access
| Package | Version | Purpose |
|---------|---------|---------|
| EntityFramework | 6.2.0 | ORM framework |

### Authentication & Authorization
| Package | Version | Purpose |
|---------|---------|---------|
| Microsoft.AspNet.Identity.Core | 2.2.2 | ASP.NET Identity core |
| Microsoft.AspNet.Identity.Owin | 2.2.2 | OWIN integration for Identity |
| Microsoft.Owin | 4.0.0 | OWIN core |
| Microsoft.Owin.Host.SystemWeb | 4.0.0 | OWIN hosting in IIS |
| Microsoft.Owin.Security | 4.0.0 | OWIN security middleware |
| Microsoft.Owin.Security.Cookies | 4.0.0 | Cookie authentication |
| Microsoft.Owin.Security.OAuth | 4.0.0 | OAuth support |
| Owin | 1.0 | OWIN specification |

### Dependency Injection
| Package | Version | Purpose |
|---------|---------|---------|
| Autofac | 4.0.1 | IoC container |
| Autofac.Mvc5 | 4.0.2 | MVC 5 integration |
| Autofac.Mvc5.Owin | 4.0.1 | OWIN integration for MVC |
| Autofac.Owin | 4.2.0 | OWIN integration |
| Autofac.WebApi2 | 4.2.0 | Web API 2 integration |
| WebActivatorEx | 2.2.0 | Pre-application start methods |

### Mapping
| Package | Version | Purpose |
|---------|---------|---------|
| AutoMapper | 7.0.1 | Object-object mapping |

### UI & Frontend
| Package | Version | Purpose |
|---------|---------|---------|
| bootstrap | 4.1.3 | Bootstrap CSS framework |
| jQuery | 3.3.1 | JavaScript library |
| jQuery.Validation | 1.17.0 | Client-side validation |
| Microsoft.jQuery.Unobtrusive.Ajax | 3.2.5 | Unobtrusive AJAX |
| Microsoft.jQuery.Unobtrusive.Validation | 3.2.10 | Unobtrusive validation |
| Modernizr | 2.8.3 | Feature detection |
| popper.js | 1.14.3 | Tooltip/popover positioning |
| X.PagedList | 7.6.0 | Pagination library |
| X.PagedList.Mvc | 7.6.0 | MVC pagination helpers |

### Logging
| Package | Version | Purpose |
|---------|---------|---------|
| NLog | 4.5.10 | Logging framework |
| NLog.Config | 4.5.10 | NLog configuration |
| NLog.Schema | 4.5.10 | NLog XML schema |
| NLog.Web | 4.7.0 | ASP.NET integration |

### Build & Optimization
| Package | Version | Purpose |
|---------|---------|---------|
| Microsoft.AspNet.Web.Optimization | 1.1.3 | Bundling & minification |
| WebGrease | 1.5.2 | JS/CSS minification |
| Antlr | 3.4.1.9004 | Parser for WebGrease |
| Microsoft.CodeDom.Providers.DotNetCompilerPlatform | 2.0.0 | Roslyn compiler |
| Microsoft.Net.Compilers | 2.8.2 | C# compiler (dev dependency) |
| Microsoft.TypeScript.Compiler | 3.1.1 | TypeScript compiler (dev dependency) |

### Utilities
| Package | Version | Purpose |
|---------|---------|---------|
| Newtonsoft.Json | 11.0.2 | JSON serialization |
| System.Linq.Expressions | 4.3.0 | LINQ expression trees |
| System.Linq.Queryable | 4.3.0 | LINQ queryable support |
| System.ValueTuple | 4.5.0 | ValueTuple support |

---

## 6. Configuration

### appSettings Keys
**Location:** `E-Shop-Engine.Website/Web.config`

Expected keys (based on codebase analysis):
- SMTP configuration (host, port, credentials, SSL)
- Application-specific settings (likely stored in `Settings` table)

### Connection Strings
**Location:** `E-Shop-Engine.Website/Web.config` (or external config file)

**Primary Connection String:**
- **Name:** `ShopEngineDb`
- **Provider:** System.Data.SqlClient
- **Purpose:** Main application database + Identity tables

### Authentication Configuration

**Cookie Settings:**
- **AuthenticationType:** `ApplicationCookie`
- **LoginPath:** `/Account/Login`
- **LogoutPath:** `/Account/Logout`
- **Security Stamp Validation:** Every 30 minutes

**External Authentication:**
- External sign-in cookie support enabled
- Cookie type: `ExternalCookie`

### Environment Transforms
**Expected Files:**
- `Web.config` (base configuration)
- `Web.Debug.config` (development transform)
- `Web.Release.config` (production transform)

### NLog Configuration
**Location:** `E-Shop-Engine.Services/NLog.config`  
**Schema:** `E-Shop-Engine.Services/NLog.xsd`  
**Log Target:** File system (likely `App_Data/logs/`)

**Configuration Class:** `NLogConfig.cs` in E-Shop-Engine.Services

---

## 7. Frontend Inventory

### Bundles (from BundleConfig.cs)
**Location:** `E-Shop-Engine.Website/App_Start/BundleConfig.cs`

#### Script Bundles

**~/Bundles/universal**
```
~/Scripts/jquery-{version}.js
~/Scripts/modernizr-{version}.js
~/Scripts/bootstrap.bundle.min.js
```

**~/Bundles/validate**
```
~/Scripts/jquery.validate.js
~/Scripts/jquery.validate.unobtrusive.js
```

**~/Bundles/ajax**
```
~/Scripts/jquery.unobtrusive-ajax.js
```

#### Style Bundles

**~/Content/css**
```
~/Content/*.css (all CSS files in Content folder)
```

### Razor Views Count

| Area | Views | Partials | Total |
|------|-------|----------|-------|
| Account | 13 | 2 | 15 |
| Home | 3 | 2 | 5 |
| Product | 1 | 1 | 2 |
| Category | 1 | 1 | 2 |
| Subcategory | 1 | 0 | 1 |
| Cart | 1 | 1 | 2 |
| Order | 3 | 0 | 3 |
| Payment | 1 | 0 | 1 |
| Shared | 0 | 4 | 4 |
| Admin/ProductAdmin | 3 | 0 | 3 |
| Admin/CategoryAdmin | 3 | 0 | 3 |
| Admin/SubcategoryAdmin | 3 | 0 | 3 |
| Admin/OrderAdmin | 3 | 0 | 3 |
| Admin/AccountAdmin | 3 | 0 | 3 |
| Admin/RoleAdmin | 3 | 0 | 3 |
| Admin/SettingsAdmin | 1 | 0 | 1 |
| Admin/Shared | 0 | 2 | 2 |
| **Total** | **43** | **13** | **56** |

### jQuery Plugins Used
- **jQuery** 3.3.1 (core library)
- **jQuery.Validate** 1.17.0 (client-side validation)
- **jQuery.Unobtrusive.Validation** 3.2.10 (data-val-* attributes)
- **jQuery.Unobtrusive.Ajax** 3.2.5 (data-ajax-* attributes)
- **X.PagedList** 7.6.0 (pagination controls)

### Bootstrap Version
**Version:** 4.1.3  
**CSS Classes Used:** Bootstrap 4 conventions (`.btn-primary`, `.table-striped`, `.container-fluid`, `.card`, etc.)  
**JavaScript:** `bootstrap.bundle.min.js` (includes Popper.js)

### Inline Scripts in .cshtml Files
**Common Patterns:**
- AJAX calls for partial view updates (product lists, cart updates)
- Dynamic subcategory dropdown population (ProductAdmin/Edit, Create)
- Form validation initialization
- Pagination AJAX updates
- Special offers carousel/deck loading
- Cart item count updates

**Example Locations:**
- `Areas/Admin/Views/ProductAdmin/Edit.cshtml` — Subcategory AJAX loading
- `Views/Product/_ProductsDeck.cshtml` — Pagination AJAX
- `Views/Cart/Details.cshtml` — Add/remove item AJAX
- `Views/Home/Index.cshtml` — Special offers loading

---

## 8. Project Structure

### Solution Projects

#### 1. E-Shop-Engine.Domain
**Type:** Class Library (.NET Framework 4.7)  
**Purpose:** Domain models, interfaces, enums

**Key Folders:**
- `Abstract/` — Repository interfaces (`IRepository<T>`, `IProductRepository`, etc.)
- `DomainModel/` — Entity classes (Product, Category, Order, Cart, etc.)
- `DomainModel/IdentityModel/` — Identity entities (AppUser, AppRole)
- `Enumerables/` — Enums (OrderStatus, etc.)
- `Models/` — DTOs, payment models
- `Properties/` — Assembly info

**Dependencies:** None (pure domain layer)

---

#### 2. E-Shop-Engine.Services
**Type:** Class Library (.NET Framework 4.7)  
**Purpose:** Data access, repositories, business logic

**Key Folders:**
- `Data/` — DbContext, Identity managers
  - `AppDbContext.cs` — EF6 DbContext
  - `EntitiesConfigurations/` — Fluent API configurations
  - `Identity/` — AppUserManager, AppRoleManager, AppUserStore, AppRoleStore
- `Migrations/` — EF6 Code First migrations
- `Repositories/` — Repository implementations
  - `Repository.cs` — Generic repository
  - `ProductRepository.cs`, `CartRepository.cs`, etc.
- `Services/` — Business logic services
  - `MailingService.cs` — Email functionality
  - `PaymentService.cs` — Payment processing
- `Properties/` — Assembly info

**Configuration Files:**
- `App.config` — Connection strings, EF configuration
- `NLog.config` — Logging configuration
- `NLog.xsd` — NLog schema
- `packages.config` — NuGet packages

**Dependencies:**
- E-Shop-Engine.Domain
- EntityFramework 6.2.0
- Microsoft.AspNet.Identity.EntityFramework 2.2.2
- NLog 4.5.10

---

#### 3. E-Shop-Engine.Utilities
**Type:** Class Library (.NET Framework 4.7)  
**Purpose:** Shared utilities and helpers

**Expected Contents:**
- Extension methods
- Helper classes
- Common utilities

**Dependencies:**
- Minimal (utilities should be self-contained)

---

#### 4. E-Shop-Engine.Website
**Type:** ASP.NET MVC 5 Web Application (.NET Framework 4.7)  
**Purpose:** Main web application (presentation layer)

**Key Folders:**
- `App_Data/` — Data files, logs, configuration files
- `App_Start/` — Startup configuration classes
- `Areas/Admin/` — Admin panel (controllers, models, views)
  - `Controllers/` — Admin controllers
  - `Models/` — Admin view models
  - `Views/` — Admin Razor views
- `Controllers/` — Public controllers
- `CustomFilters/` — Custom MVC filters
  - `ReturnUrlAttribute` — Save/restore return URLs
  - `ResetDataDictionariesAttribute` — Reset temp data
  - `WebApiExceptionFilterAttribute` — API error handling
- `CustomModelBinders/` — Custom model binding
  - `DecimalModelBinder.cs` — Decimal with culture support
- `Extensions/` — Extension methods and helpers
  - `HtmlHelpers.cs` — Custom HTML helpers
  - `IdentityHelpers.cs` — Identity extensions
- `Models/` — Public view models
- `Views/` — Public Razor views
- `Content/` — CSS, images, static files
- `Scripts/` — JavaScript files
- `Properties/` — Assembly info

**Configuration Files:**
- `Web.config` — Main configuration
- `packages.config` — NuGet packages
- `Global.asax` — Application start/end events

**Dependencies:**
- E-Shop-Engine.Services
- E-Shop-Engine.Domain
- E-Shop-Engine.Utilities
- All MVC/Identity/Autofac packages

---

#### 5. E-Shop-Engine.UnitTests
**Type:** NUnit Test Project (.NET Framework 4.7)  
**Purpose:** Unit tests for controllers and services

**Key Folders:**
- `E-Shop-Engine.Website.UnitTests/`
  - `Controllers/` — Controller tests
    - `AccountController/` — Account controller tests
    - `Admin/` — Admin controller tests
    - `Base/` — Base test classes
    - `CategoryControllerTests.cs`
    - `ProductControllerTests.cs`
    - `CartControllerTests.cs`
    - `HomeControllerTests.cs`
    - `SubcategoryControllerTests.cs`

**Test Framework:** NUnit  
**Mocking:** Likely Moq or similar

**Dependencies:**
- E-Shop-Engine.Website
- E-Shop-Engine.Services
- E-Shop-Engine.Domain
- NUnit
- Mocking framework (Moq or similar)

---

### Project Dependencies

```
E-Shop-Engine.Website
├── E-Shop-Engine.Services
│   └── E-Shop-Engine.Domain
└── E-Shop-Engine.Utilities

E-Shop-Engine.UnitTests
├── E-Shop-Engine.Website
│   ├── E-Shop-Engine.Services
│   │   └── E-Shop-Engine.Domain
│   └── E-Shop-Engine.Utilities
```

**Dependency Flow:** Website → Services → Domain (clean architecture layering)

---

### App_Start Files

| File | Purpose | Key Responsibilities |
|------|---------|---------------------|
| `AutofacConfig.cs` | Dependency injection | Register repositories, services, DbContext, Identity managers in Autofac container; OWIN startup |
| `AutoMapperConfig.cs` | Object mapping | Configure AutoMapper profiles (Domain ↔ ViewModels) |
| `BundleConfig.cs` | Asset bundling | Define script/CSS bundles for minification & bundling |
| `FilterConfig.cs` | Global filters | Register global MVC filters (error handling, security, etc.) |
| `IdentityAuthConfig.cs` | Authentication | Configure cookie authentication, security stamp validation, external sign-in |
| `RouteConfig.cs` | URL routing | Define MVC routes, default route configuration |
| `WebApiConfig.cs` | Web API config | Configure Web API routes, exception filters, JSON formatting |

**Initialization Order (in Global.asax.cs):**
1. AutofacConfig (OWIN startup)
2. AreaRegistration
3. RouteConfig
4. BundleConfig
5. FilterConfig
6. AutoMapperConfig

---

### Additional Notable Files

**Global Application:**
- `Global.asax.cs` — Application lifecycle events (Application_Start, Application_Error, etc.)

**Custom Filters:**
- `WebApiExceptionFilterAttribute.cs` — Global Web API error handling
- `ReturnUrlAttribute.cs` — Manage return URLs for redirects after login
- `ResetDataDictionariesAttribute.cs` — Clear sorting/filtering state

**Custom Model Binders:**
- `DecimalModelBinder.cs` — Handle decimal input with different culture formats

**Extensions:**
- `HtmlHelpers.cs` — Custom HTML helpers (e.g., `@Html.SortableColumn()`, `@Html.BackButton()`)
- `IdentityHelpers.cs` — Identity-related helpers (`GetCurrentUser()`, role checks)

**Payment Integration:**
- `BasePaymentController.cs` — Abstract base for payment providers
- Payment implementations in separate controllers/services

---

### Configuration Files

**Web Application:**
- `Web.config` — Main configuration (connection strings, app settings, authentication, compilation)
- `Web.Debug.config` — Debug transformation
- `Web.Release.config` — Release transformation
- `packages.config` — NuGet package references

**Services Layer:**
- `App.config` — EF6 configuration, connection strings
- `NLog.config` — Logging rules and targets
- `packages.config` — NuGet package references

**Solution:**
- `E-Shop-Engine.sln` — Visual Studio solution file
- `.gitignore` — Git ignore rules
- `.gitattributes` — Git attributes
- `README.md` — Project documentation

---

## Migration Planning Notes

### Critical Dependencies for Migration

1. **ASP.NET Identity 2 → ASP.NET Core Identity**
   - Schema differences require migration path
   - AppUser/AppRole custom properties must be preserved
   - Password hashes are compatible

2. **Entity Framework 6 → EF Core**
   - Fluent API configurations need updating
   - Convention removals handled differently in EF Core
   - Migrations must be regenerated
   - `DbSet.Find()` → `FindAsync()` required
   - No lazy loading by default in EF Core

3. **ASP.NET MVC 5 → ASP.NET Core MVC / FastEndpoints**
   - Controllers inherit from Controller (not BaseController)
   - ActionResult → IActionResult
   - Filter attributes differ
   - Model binding changed
   - ViewBag/ViewData/TempData still available

4. **Autofac → Built-in DI or Autofac.Extensions.DependencyInjection**
   - Autofac still supported in .NET Core
   - Migration to built-in DI recommended for simplicity

5. **OWIN → ASP.NET Core Middleware**
   - `Startup.cs` replaces `AutofacConfig.ConfigureAuth()`
   - Cookie authentication middleware similar but configuration differs

6. **X.PagedList → Custom or PagedList.Core**
   - PagedList.Core available for .NET Core
   - Or implement custom pagination

7. **NLog → NLog.Web.AspNetCore or Serilog**
   - NLog has .NET Core version
   - Serilog recommended for structured logging

8. **Bootstrap 4 → Bootstrap 5 (or keep 4)**
   - Bootstrap 4 compatible with modern stacks
   - Bootstrap 5 minor CSS updates needed

---

### Data Migration Considerations

- **Database Schema:** Can remain mostly unchanged
- **Identity Tables:** ASP.NET Core Identity compatible with ASP.NET Identity 2 schema
- **Stored Data:** No migration required (read from existing database)
- **Migrations History:** EF Core migrations history table separate from EF6

---

### Authentication Migration Path

1. Keep existing cookie authentication approach
2. Update to ASP.NET Core Identity with same schema
3. Password hashes compatible (no re-hash needed)
4. Security stamp validation similar in Core
5. Role-based authorization syntax similar (`[Authorize(Roles = "Administrators")]`)

---

### Frontend Migration Notes

- **Razor Views:** Mostly compatible (minor syntax updates)
- **jQuery/Bootstrap:** Can continue using in .NET Core
- **Bundling:** Replace `BundleConfig` with LibMan, NPM, or Webpack
- **Client Validation:** Similar approach in .NET Core
- **AJAX:** jQuery AJAX → Fetch API or continue with jQuery

---

### Recommended Migration Order

1. **Domain Layer** (E-Shop-Engine.Domain) → .NET 8 / .NET Standard 2.1
2. **Services Layer** (E-Shop-Engine.Services) → .NET 8 with EF Core
3. **Web Application** (E-Shop-Engine.Website) → ASP.NET Core 8 / FastEndpoints
4. **Unit Tests** → xUnit or NUnit on .NET 8

---

**Document Generated:** February 25, 2026  
**Source Codebase:** E-Shop-Engine (ASP.NET MVC 5, .NET Framework 4.7)  
**Target Framework:** .NET 8 with FastEndpoints (for migration planning)