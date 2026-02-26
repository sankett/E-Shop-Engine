# Backend Migration Reference — .NET 4.7 MVC → .NET Core Microservices

## Microservice Folder Structure — FastEndpoints (REPR Pattern)

One class per route. No controllers. Each endpoint owns its own request, response, and validator.

```
ProductService/
├── Endpoints/
│   └── Products/
│       ├── GetAllProductsEndpoint.cs      # GET  /api/products
│       ├── GetProductByIdEndpoint.cs      # GET  /api/products/{id}
│       ├── CreateProductEndpoint.cs       # POST /api/products
│       ├── UpdateProductEndpoint.cs       # PUT  /api/products/{id}
│       └── DeleteProductEndpoint.cs       # DELETE /api/products/{id}
├── Models/
│   ├── Entities/
│   │   └── Product.cs                    # EF Core entity (DB shape)
│   ├── Requests/
│   │   ├── GetProductByIdRequest.cs      # one request DTO per endpoint
│   │   ├── CreateProductRequest.cs
│   │   └── UpdateProductRequest.cs
│   ├── Responses/
│   │   └── ProductResponse.cs            # shared response shape
│   └── Validators/
│       ├── CreateProductValidator.cs     # FluentValidation per endpoint
│       └── UpdateProductValidator.cs
├── Services/
│   ├── IProductService.cs
│   └── ProductService.cs                 # business logic
├── Repositories/
│   ├── IProductRepository.cs
│   └── ProductRepository.cs             # EF Core data access
├── Data/
│   └── ProductDbContext.cs              # own DbContext, own DB
├── Middleware/
│   └── ExceptionMiddleware.cs
├── Migrations/
├── appsettings.json
├── appsettings.Development.json
├── appsettings.Production.json
└── Program.cs
```

---

## Program.cs — FastEndpoints Wiring

Replaces: `Global.asax` + `App_Start/RouteConfig` + `App_Start/FilterConfig` + `Web.config` auth

```csharp
var builder = WebApplication.CreateBuilder(args);

// ── Services (DI Registration) ──────────────────────────────
builder.Services.AddFastEndpoints();             // replaces AddControllers()
builder.Services.AddSwaggerGen();

// Database — own context, own connection string
builder.Services.AddDbContext<ProductDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("ProductDb")));

// Business logic — scoped lifetime
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();

// Auth — JWT Bearer
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => {
        options.Authority = builder.Configuration["Auth:Authority"];
        options.Audience  = builder.Configuration["Auth:Audience"];
    });

// ── App Pipeline (Middleware) ────────────────────────────────
var app = builder.Build();

if (app.Environment.IsDevelopment()) {
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionMiddleware>();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

// Auto-discovers all Endpoint<,> classes in assembly — no manual route registration
app.UseFastEndpoints(c => {
    c.Endpoints.RoutePrefix = "api";
    c.Errors.ResponseBuilder = (failures, ctx, statusCode) => new {
        StatusCode = statusCode,
        Errors = failures.Select(f => new { f.PropertyName, f.ErrorMessage })
    };
});

app.Run();
```

---

## Endpoint Pattern — Old MVC vs FastEndpoints

**Old EF6 MVC Controller — one class, many actions:**
```csharp
public class ProductController : Controller {
    private AppDbContext db = new AppDbContext();  // no DI

    public ActionResult Index() {
        var products = db.Products.ToList();       // sync, fat controller
        return View(products);                      // returns Razor view
    }

    public ActionResult Details(int id) {
        var product = db.Products.Find(id);
        if (product == null) return HttpNotFound();
        return View(product);
    }
}
```

**FastEndpoints — one class, one action, full REPR pattern:**

```csharp
// GetProductByIdEndpoint.cs
public class GetProductByIdEndpoint : Endpoint<GetProductByIdRequest, ProductResponse>
{
    private readonly IProductService _service;

    public GetProductByIdEndpoint(IProductService service) {
        _service = service;                         // only what this endpoint needs
    }

    public override void Configure() {
        Get("/products/{id}");                      // route prefix "api" set in Program.cs
        Roles("User", "Admin");                     // or AllowAnonymous()
    }

    public override async Task HandleAsync(GetProductByIdRequest req, CancellationToken ct) {
        var product = await _service.GetByIdAsync(req.Id, ct);

        if (product is null) {
            await SendNotFoundAsync(ct);
            return;
        }

        await SendOkAsync(product.ToResponse(), ct);
    }
}

// Request DTO — bound automatically from route {id}
public class GetProductByIdRequest {
    public int Id { get; set; }
}

// Response DTO — serialized to JSON automatically
public class ProductResponse {
    public int Id { get; set; }
    public string Name { get; set; }
    public decimal Price { get; set; }
    public string Category { get; set; }
}
```

**Validator — auto-discovered, runs before HandleAsync:**
```csharp
public class GetProductByIdValidator : Validator<GetProductByIdRequest> {
    public GetProductByIdValidator() {
        RuleFor(x => x.Id)
            .GreaterThan(0)
            .WithMessage("Id must be a positive number");
    }
}
```
If validation fails → FastEndpoints returns HTTP 400 automatically. `HandleAsync` is never called.

---

## Full CRUD — All 5 Endpoints Pattern

```
MVC Action                    FastEndpoints Class                    HTTP
──────────────────────────────────────────────────────────────────────────
Index()    → return View()    GetAllProductsEndpoint                 GET  /api/products
Details(id)→ return View()    GetProductByIdEndpoint                 GET  /api/products/{id}
Create()   → return View()    CreateProductEndpoint                  POST /api/products
Edit(id)   → return View()    UpdateProductEndpoint                  PUT  /api/products/{id}
Delete(id) → return View()    DeleteProductEndpoint                  DELETE /api/products/{id}
```

**Create endpoint example:**
```csharp
public class CreateProductEndpoint : Endpoint<CreateProductRequest, ProductResponse>
{
    private readonly IProductService _service;

    public CreateProductEndpoint(IProductService service) => _service = service;

    public override void Configure() {
        Post("/products");
        Roles("Admin");
    }

    public override async Task HandleAsync(CreateProductRequest req, CancellationToken ct) {
        var product = await _service.CreateAsync(req, ct);
        await SendCreatedAtAsync<GetProductByIdEndpoint>(
            new { product.Id },
            product.ToResponse(),
            cancellation: ct);
    }
}

public class CreateProductRequest {
    public string Name { get; set; }
    public decimal Price { get; set; }
    public int CategoryId { get; set; }
}

public class CreateProductValidator : Validator<CreateProductRequest> {
    public CreateProductValidator() {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Price).GreaterThan(0);
        RuleFor(x => x.CategoryId).GreaterThan(0);
    }
}
```

---

## EF Core DbContext — Per Service

```csharp
public class ProductDbContext : DbContext {
    public ProductDbContext(DbContextOptions<ProductDbContext> options)
        : base(options) { }

    public DbSet<Product> Products { get; set; }
    public DbSet<Category> Categories { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder) {
        modelBuilder.Entity<Product>(entity => {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Name).IsRequired().HasMaxLength(200);
            entity.Property(p => p.Price).HasPrecision(18, 2);
            entity.HasOne(p => p.Category)
                  .WithMany(c => c.Products)
                  .HasForeignKey(p => p.CategoryId);
        });
    }
}
```

---

## EF Core Key Differences from EF6

### No Lazy Loading by Default
```csharp
// ❌ EF6 silent N+1 — lazy load fires on each iteration
foreach (var order in db.Orders.ToList())
    Console.WriteLine(order.Product.Name);  // hidden DB hit

// ✅ EF Core explicit eager loading
var orders = await context.Orders
    .Include(o => o.Product)
    .ToListAsync();
```

### Bulk Operations (EF Core 7+)
```csharp
// ❌ EF6 — loads all into memory
var products = db.Products.Where(p => p.CategoryId == 5).ToList();
foreach (var p in products) p.IsActive = false;
db.SaveChanges();

// ✅ EF Core 7+ — single SQL UPDATE
await context.Products
    .Where(p => p.CategoryId == 5)
    .ExecuteUpdateAsync(p => p.SetProperty(x => x.IsActive, false));
```

### Migrations CLI
```bash
# Run from microservice project folder
dotnet ef migrations add InitialCreate
dotnet ef database update

# For CI/CD pipelines — generate SQL script
dotnet ef migrations script --output migration.sql
```

---

## appsettings.json — Replaces Web.config

```json
{
  "ConnectionStrings": {
    "ProductDb": "Server=localhost;Database=ProductDb;Trusted_Connection=true;"
  },
  "Auth": {
    "Authority": "https://your-identity-server",
    "Audience": "product-api"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft": "Warning"
    }
  }
}
```

Environment-specific overrides via `appsettings.Production.json` or environment variables.
No XML. No connection string names in code.

---

## Global Exception Middleware

Replaces scattered `try/catch` and `HandleErrorAttribute` in EF6:

```csharp
public class ExceptionMiddleware {
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger) {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context) {
        try {
            await _next(context);
        } catch (Exception ex) {
            _logger.LogError(ex, "Unhandled exception");
            context.Response.StatusCode = 500;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new {
                error = "An unexpected error occurred",
                traceId = context.TraceIdentifier
            });
        }
    }
}
```
