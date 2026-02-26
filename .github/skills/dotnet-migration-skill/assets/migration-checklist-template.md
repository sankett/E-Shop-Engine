# Migration Assessment Checklist Template

## Legacy App Inventory

### Controllers → Endpoint Inventory
- [ ] List all controllers and count **actions** (not just controllers) — each action = one FastEndpoints class
- [ ] Group controllers by domain/bounded context
- [ ] Identify actions with heavy business logic (extract to service layer first)
- [ ] Flag any actions returning both Views and JSON (mixed usage)
- [ ] Total action count per domain = effort estimate for FastEndpoints migration

### Database
- [ ] Total number of DB tables
- [ ] Identify which tables belong to which domain
- [ ] Find shared tables used by multiple domains (cross-cutting concern)
- [ ] Check for stored procedures — need to migrate to EF Core or Dapper
- [ ] Note any direct ADO.NET usage

### Authentication
- [ ] Current auth type: Forms Auth / Windows Auth / Custom
- [ ] Check for role-based authorization attributes
- [ ] Identify any SSO integrations

### Configuration
- [ ] Count `<appSettings>` keys in Web.config
- [ ] Count `<connectionStrings>` entries
- [ ] Find any environment-specific Web.config transforms (Debug/Release/Staging)

### Frontend
- [ ] Count Razor views per controller
- [ ] List all jQuery plugins in use
- [ ] Identify any inline scripts in .cshtml files
- [ ] Check Bootstrap version currently in use

### Dependencies
- [ ] List all NuGet packages — find EF Core equivalents
- [ ] Identify any COM interop or Windows-specific dependencies
- [ ] Check for WCF service references (separate migration path)

---

## Module Priority Matrix

Rate each module 1–5 on each dimension:

| Module | Business Value | Technical Risk | Complexity | Recommended Order |
|--------|---------------|----------------|------------|-------------------|
| Auth   | High          | High           | Medium     | Last              |
| Product Catalog | High | Low          | Low        | First (PoC)       |
| Orders | High          | Medium         | High       | Third             |
| Reports | Medium       | Low            | Low        | Second            |

**Order recommendation:** Start with highest value + lowest risk for Crawl phase PoC.

---

## Per Module Migration Checklist

### Backend (per microservice) — FastEndpoints
- [ ] New .NET Core API project created
- [ ] `FastEndpoints` NuGet package installed
- [ ] Program.cs configured (`AddFastEndpoints`, `UseFastEndpoints`, auth, swagger)
- [ ] `Endpoints/` folder created — grouped by domain subfolder
- [ ] One endpoint class created per legacy MVC action
- [ ] Request DTO created per endpoint (bound from route/body/query automatically)
- [ ] Response DTO created (shared where appropriate)
- [ ] `Validator<TRequest>` created per endpoint with FluentValidation rules
- [ ] Service layer created — business logic extracted from old controller
- [ ] Repository layer — EF Core DbContext with own connection string
- [ ] EF Core migrations run — schema validated
- [ ] appsettings.json configured — no Web.config references
- [ ] Unit tests written for service layer
- [ ] Integration tests written per endpoint (FastEndpoints has built-in test helpers)
- [ ] Dockerfile created
- [ ] CI/CD pipeline added
- [ ] Route added to API Gateway ocelot.json

### Frontend (per MFE)
- [ ] New Angular app created (`ng new product-mfe`)
- [ ] Module Federation configured (webpack.config.js)
- [ ] Module exposed via `exposes` config
- [ ] Bootstrap 5 installed and configured in styles.scss
- [ ] Angular service created pointing to `environment.apiUrl`
- [ ] JWT Auth interceptor added
- [ ] Components created replacing old Razor views
- [ ] MFE registered in Shell app routing
- [ ] Remote entry URL added to Shell webpack.config.js
- [ ] Tested in isolation AND within shell

---

## Go-Live Readiness

- [ ] All modules migrated and tested
- [ ] Load testing completed
- [ ] Auth cutover validated in staging
- [ ] Rollback plan documented
- [ ] Monitoring/alerting configured
- [ ] Legacy app traffic reduced to zero (verify in logs)
- [ ] Legacy app decommission date set
