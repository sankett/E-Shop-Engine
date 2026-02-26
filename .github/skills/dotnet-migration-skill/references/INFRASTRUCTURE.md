# Infrastructure Reference — API Gateway, Auth, Deployment

## API Gateway Options

```
Tool          Best For                          Config Style
──────────────────────────────────────────────────────────
Ocelot        .NET shops, simple routing        JSON config file
YARP          Code-first, high performance      C# / appsettings.json
Azure APIM    Enterprise, managed cloud         Portal / ARM templates
NGINX         Infrastructure level              nginx.conf
Kong          Plugin ecosystem, polyglot        YAML / Admin API
```

**Recommendation for .NET Core migration:** Start with **Ocelot** (simple), graduate to **YARP** (more control).

---

## Ocelot Gateway — Complete Setup

### Project Structure
```
ApiGateway/
├── ocelot.json          # Route definitions
├── appsettings.json     # Gateway config
└── Program.cs           # Ocelot middleware
```

### Program.cs
```csharp
var builder = WebApplication.CreateBuilder(args);

// Load Ocelot config
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

// CORS — handle here, NOT in individual microservices
builder.Services.AddCors(options => {
    options.AddPolicy("AllowAngular", policy => {
        policy.WithOrigins(
                "http://localhost:4200",          // Shell
                "http://localhost:4201",          // Product MFE
                "http://localhost:4202"           // Order MFE
              )
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();               // for HttpOnly cookie refresh tokens
    });
});

builder.Services.AddOcelot();

var app = builder.Build();

app.UseCors("AllowAngular");
await app.UseOcelot();

app.Run();
```

### ocelot.json — Route Definitions
```json
{
  "Routes": [
    {
      "DownstreamPathTemplate": "/api/products/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [
        { "Host": "product-service", "Port": 5001 }
      ],
      "UpstreamPathTemplate": "/api/products/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT", "DELETE" ],
      "AuthenticationOptions": {
        "AuthenticationProviderKey": "Bearer"
      },
      "RateLimitOptions": {
        "EnableRateLimiting": true,
        "Period": "1s",
        "Limit": 100
      }
    },
    {
      "DownstreamPathTemplate": "/api/orders/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [
        { "Host": "order-service", "Port": 5002 }
      ],
      "UpstreamPathTemplate": "/api/orders/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT" ]
    },
    {
      "DownstreamPathTemplate": "/api/auth/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [
        { "Host": "auth-service", "Port": 5003 }
      ],
      "UpstreamPathTemplate": "/api/auth/{everything}",
      "UpstreamHttpMethod": [ "POST" ]
    }
  ],
  "GlobalConfiguration": {
    "BaseUrl": "http://api-gateway:5000"
  }
}
```

---

## JWT Auth Flow — End to End

```
1. Angular → POST /api/auth/login { email, password }
2. Gateway → Auth Service (no JWT validation on auth routes)
3. Auth Service → validates credentials, issues:
     - JWT access token (15 min expiry)
     - Refresh token (7 days, stored in HttpOnly cookie)
4. Angular → stores JWT in memory (component/service state)
5. Angular subsequent requests → Authorization: Bearer <jwt>
6. Gateway → validates JWT signature/expiry
7. Gateway → forwards to correct service (no auth header inspection needed)
8. On JWT expiry → Angular silently POSTs /api/auth/refresh
9. Auth Service → validates HttpOnly cookie, issues new JWT
```

### Auth Service — Token Generation
```csharp
[HttpPost("login")]
public async Task<IActionResult> Login(LoginDto dto) {
    var user = await _userService.ValidateAsync(dto.Email, dto.Password);
    if (user is null) return Unauthorized();

    var jwt = GenerateJwt(user);
    var refresh = await _tokenService.CreateRefreshTokenAsync(user.Id);

    // Refresh token in HttpOnly cookie — Angular can't read it (XSS safe)
    Response.Cookies.Append("refreshToken", refresh, new CookieOptions {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Expires = DateTime.UtcNow.AddDays(7)
    });

    return Ok(new { accessToken = jwt, expiresIn = 900 });
}

private string GenerateJwt(User user) {
    var claims = new[] {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Email, user.Email),
        new Claim(ClaimTypes.Role, user.Role)
    };

    var key = new SymmetricSecurityKey(
        Encoding.UTF8.GetBytes(_config["Jwt:Secret"]));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    var token = new JwtSecurityToken(
        issuer: _config["Jwt:Issuer"],
        audience: _config["Jwt:Audience"],
        claims: claims,
        expires: DateTime.UtcNow.AddMinutes(15),
        signingCredentials: creds
    );

    return new JwtSecurityTokenHandler().WriteToken(token);
}
```

---

## Docker — Containerizing Each Service

### Microservice Dockerfile
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["ProductService.csproj", "./"]
RUN dotnet restore
COPY . .
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ProductService.dll"]
```

### docker-compose.yml — Local Development
```yaml
version: '3.8'
services:
  api-gateway:
    build: ./ApiGateway
    ports: ["5000:80"]
    depends_on: [product-service, order-service, auth-service]

  product-service:
    build: ./ProductService
    ports: ["5001:80"]
    environment:
      - ConnectionStrings__ProductDb=Server=sqlserver;Database=ProductDb;...

  order-service:
    build: ./OrderService
    ports: ["5002:80"]

  auth-service:
    build: ./AuthService
    ports: ["5003:80"]

  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    environment:
      SA_PASSWORD: "YourPassword123!"
      ACCEPT_EULA: "Y"
    ports: ["1433:1433"]
```

---

## CI/CD Pipeline Concept (Per Microservice)

Each service has its own pipeline — independent deployments:

```yaml
# .github/workflows/product-service.yml
on:
  push:
    paths: ['ProductService/**']   # only triggers when this service changes

jobs:
  build-and-deploy:
    steps:
      - name: Build
        run: dotnet build ProductService/

      - name: Test
        run: dotnet test ProductService.Tests/

      - name: Run EF Migrations
        run: dotnet ef database update --project ProductService/

      - name: Docker Build & Push
        run: |
          docker build -t myregistry/product-service:${{ github.sha }} .
          docker push myregistry/product-service:${{ github.sha }}

      - name: Deploy to AKS / App Service
        run: # kubectl set image or az webapp deploy
```

---

## Observability — Replacing IIS Logs

```csharp
// Program.cs — Structured logging with Serilog
builder.Host.UseSerilog((ctx, config) => {
    config
        .ReadFrom.Configuration(ctx.Configuration)
        .WriteTo.Console()
        .WriteTo.ApplicationInsights(
            ctx.Configuration["ApplicationInsights:ConnectionString"],
            TelemetryConverter.Traces);
});
```

Each service logs with a `ServiceName` property for filtering in centralized logging (App Insights, Splunk, Grafana).

---

## Migration from Web.config to Environment Variables

```xml
<!-- Old Web.config -->
<appSettings>
  <add key="ApiTimeout" value="30" />
  <add key="FeatureFlag:NewCheckout" value="true" />
</appSettings>
<connectionStrings>
  <add name="AppDb" connectionString="Server=...;" />
</connectionStrings>
```

```json
// New appsettings.json
{
  "ApiTimeout": 30,
  "FeatureFlags": {
    "NewCheckout": true
  },
  "ConnectionStrings": {
    "AppDb": "Server=...;"
  }
}
```

```bash
# Production override via environment variables (no config file changes)
export ConnectionStrings__AppDb="Server=prod-server;..."
export FeatureFlags__NewCheckout="false"
# Double underscore __ maps to nested JSON keys
```
