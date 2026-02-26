# Frontend Migration Reference — Razor Views → Angular MFE + Bootstrap

## Project Structure Overview

```
frontend/
├── shell-app/           # Angular host — loads and orchestrates MFEs
├── product-mfe/         # Product domain — independent Angular app
├── order-mfe/           # Order domain — independent Angular app
├── auth-mfe/            # Auth/Login — independent Angular app
└── shared-lib/          # Shared types, services, Bootstrap config
```

Each app is independently built, deployed, and versioned.

---

## Module Federation Setup

Install the plugin for each app:
```bash
ng add @angular-architects/module-federation
```

---

### Remote App (Product MFE) — webpack.config.js

```javascript
const { ModuleFederationPlugin } = require('webpack').container;

module.exports = {
  plugins: [
    new ModuleFederationPlugin({
      name: 'productMfe',
      filename: 'remoteEntry.js',      // handshake file — shell downloads this first
      exposes: {
        './ProductModule': './src/app/product/product.module.ts'
      },
      shared: {
        '@angular/core':    { singleton: true, strictVersion: true },
        '@angular/common':  { singleton: true, strictVersion: true },
        '@angular/router':  { singleton: true, strictVersion: true },
        'bootstrap':        { singleton: true }
      }
    })
  ]
};
```

**Key points:**
- `name` must match what the shell references
- `filename: 'remoteEntry.js'` is always this name by convention
- `exposes` maps internal paths to what the shell can load
- `shared.singleton: true` prevents duplicate Angular instances

---

### Shell App — webpack.config.js

```javascript
const { ModuleFederationPlugin } = require('webpack').container;

module.exports = {
  plugins: [
    new ModuleFederationPlugin({
      remotes: {
        productMfe: 'productMfe@http://localhost:4201/remoteEntry.js',
        orderMfe:   'orderMfe@http://localhost:4202/remoteEntry.js',
        authMfe:    'authMfe@http://localhost:4203/remoteEntry.js'
      },
      shared: {
        '@angular/core':    { singleton: true, strictVersion: true },
        '@angular/common':  { singleton: true, strictVersion: true },
        '@angular/router':  { singleton: true, strictVersion: true },
        'bootstrap':        { singleton: true }
      }
    })
  ]
};
```

In production, replace `localhost:420X` with actual deployed URLs per environment.

---

### Shell App Routing — Lazy Loading MFEs

```typescript
// app-routing.module.ts (Shell)
import { loadRemoteModule } from '@angular-architects/module-federation';

const routes: Routes = [
  {
    path: '',
    redirectTo: '/products',
    pathMatch: 'full'
  },
  {
    path: 'products',
    loadChildren: () =>
      loadRemoteModule({
        remoteEntry: 'http://localhost:4201/remoteEntry.js',
        remoteName: 'productMfe',
        exposedModule: './ProductModule'
      }).then(m => m.ProductModule)
  },
  {
    path: 'orders',
    loadChildren: () =>
      loadRemoteModule({
        remoteEntry: 'http://localhost:4202/remoteEntry.js',
        remoteName: 'orderMfe',
        exposedModule: './OrderModule'
      }).then(m => m.OrderModule)
  },
  {
    path: 'auth',
    loadChildren: () =>
      loadRemoteModule({
        remoteEntry: 'http://localhost:4203/remoteEntry.js',
        remoteName: 'authMfe',
        exposedModule: './AuthModule'
      }).then(m => m.AuthModule)
  }
];
```

---

### Shell App Layout

```html
<!-- app.component.html (Shell) -->
<nav class="navbar navbar-expand-lg navbar-dark bg-dark">
  <div class="container-fluid">
    <a class="navbar-brand" routerLink="/">MyApp</a>
    <div class="navbar-nav">
      <a class="nav-link" routerLink="/products">Products</a>
      <a class="nav-link" routerLink="/orders">Orders</a>
    </div>
  </div>
</nav>

<main class="container-fluid mt-3">
  <router-outlet></router-outlet>   <!-- MFEs render here -->
</main>
```

---

## Bootstrap Integration

Install in each MFE and Shell:
```bash
npm install bootstrap @ng-bootstrap/ng-bootstrap
```

**In `angular.json`** for each app:
```json
"styles": [
  "node_modules/bootstrap/dist/css/bootstrap.min.css",
  "src/styles.scss"
],
"scripts": []
```

**In `styles.scss`** (preferred — allows SCSS variable overrides):
```scss
// Override Bootstrap variables before import
$primary: #0066cc;
$border-radius: 0.375rem;

// Then import Bootstrap
@import 'bootstrap/scss/bootstrap';

// Custom global styles
.page-header {
  border-bottom: 2px solid $primary;
  margin-bottom: 1.5rem;
}
```

**In AppModule** (for ng-bootstrap components):
```typescript
import { NgbModule } from '@ng-bootstrap/ng-bootstrap';

@NgModule({
  imports: [NgbModule]  // provides ng-bootstrap directives
})
export class AppModule {}
```

---

## API Communication — Angular Service Pattern

```typescript
// environment.ts
export const environment = {
  production: false,
  apiUrl: 'http://localhost:5000'   // API Gateway — single URL
};
```

```typescript
// product.service.ts
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../environments/environment';
import { Product } from '../models/product.model';

@Injectable({ providedIn: 'root' })
export class ProductService {
  private baseUrl = `${environment.apiUrl}/api/products`;

  constructor(private http: HttpClient) {}

  getAll(): Observable<Product[]> {
    return this.http.get<Product[]>(this.baseUrl);
  }

  getById(id: number): Observable<Product> {
    return this.http.get<Product>(`${this.baseUrl}/${id}`);
  }

  create(product: Partial<Product>): Observable<Product> {
    return this.http.post<Product>(this.baseUrl, product);
  }

  update(id: number, product: Partial<Product>): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, product);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
```

---

## JWT Auth Interceptor

Attach JWT token to every outgoing API request:

```typescript
// auth.interceptor.ts
import { Injectable } from '@angular/core';
import { HttpInterceptor, HttpRequest, HttpHandler } from '@angular/common/http';
import { AuthService } from './auth.service';

@Injectable()
export class AuthInterceptor implements HttpInterceptor {
  constructor(private auth: AuthService) {}

  intercept(req: HttpRequest<any>, next: HttpHandler) {
    const token = this.auth.getToken();  // from in-memory storage, not localStorage
    if (token) {
      req = req.clone({
        setHeaders: { Authorization: `Bearer ${token}` }
      });
    }
    return next.handle(req);
  }
}
```

Register in AppModule:
```typescript
providers: [
  { provide: HTTP_INTERCEPTORS, useClass: AuthInterceptor, multi: true }
]
```

---

## Razor to Angular — Component Mapping

```
Razor / MVC                         Angular Equivalent
─────────────────────────────────────────────────────────
@Html.BeginForm()               →   <form [formGroup]="form" (ngSubmit)="onSubmit()">
@Html.TextBoxFor(m => m.Name)   →   <input formControlName="name">
@Html.DropDownListFor(...)      →   <select formControlName="..."><option>
@Html.Partial("_ProductCard")   →   <app-product-card [product]="p">
@foreach (var p in Model)       →   *ngFor="let p of products"
@if (Model.IsActive)            →   *ngIf="product.isActive"
TempData["Message"]             →   Toast service / ngb-toast component
ViewBag.Title                   →   Component property binding
Html.ActionLink(...)            →   [routerLink]="['/products', id]"
@Scripts.Render(...)            →   Webpack handles — no manual script tags
@Styles.Render(...)             →   styles.scss / angular.json styles array
_Layout.cshtml (master page)    →   Shell app.component.html with <router-outlet>
```
