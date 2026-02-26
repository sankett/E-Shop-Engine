# Architecture & Patterns Reference

## Full System Architecture

```
Browser
  └── Angular Shell App (port 4200)
        ├── Product MFE  ──┐
        ├── Order MFE    ──┤──→  API Gateway (port 5000)
        ├── Auth MFE     ──┘         ├── /api/products → Product Service (5001) → ProductDB
        └── Reporting MFE            ├── /api/orders   → Order Service   (5002) → OrderDB
                                     ├── /api/auth     → Auth Service    (5003) → AuthDB
                                     └── /api/reports  → Report Service  (5004) → ReportDB
```

## Strangler Fig Pattern — Detailed

The strangler fig grows around an old tree until the old tree is gone.
Applied to software:

```
Stage 1: New infrastructure exists, old app still primary
  [Legacy MVC App] ← all traffic
  [New Stack]      ← development only

Stage 2: Route new modules to new stack
  [Legacy MVC App] ← legacy module traffic only
  [New Stack]      ← migrated module traffic

Stage 3: Decommission
  [Legacy MVC App] ← nothing (decommissioned)
  [New Stack]      ← all traffic
```

## Domain Decomposition Strategy

Identify bounded contexts from controller groupings:

```
Controller Group         Bounded Context       Database Tables
──────────────────────────────────────────────────────────────
Product*, Category*   →  Product Domain     →  Products, Categories, Inventory
Order*, Cart*         →  Order Domain       →  Orders, OrderItems, Cart
Account*, Auth*, User →  Identity Domain    →  Users, Roles, Sessions
Report*, Dashboard*   →  Analytics Domain   →  (read from others via events)
```

## Inter-Service Communication

### Synchronous (REST via Gateway)
Use for: user-initiated requests, reads, CRUD operations

```
Angular → Gateway → Service A
```

### Asynchronous (Message Bus)
Use for: cross-domain events, notifications, eventual consistency

```
Order Service publishes → "order.created" event
Product Service subscribes → updates inventory
(Services never call each other directly)
```

Recommended: Azure Service Bus or RabbitMQ

## Data Decomposition Strategy

### Phase 1 (Crawl) — Shared DB acceptable
```
All microservices → Single legacy database
Each service owns its own schema/tables logically
```

### Phase 2 (Walk) — Separate per service
```
Product Service  → ProductDB
Order Service    → OrderDB
Auth Service     → AuthDB
```

### Handling Cross-Domain Data Needs
- **Read replicas** — reporting service reads from replicated data
- **Event sourcing** — publish domain events, each service maintains its own read model
- **API composition** — gateway aggregates multiple service responses

## Security Architecture

```
Request Flow:
Angular → [JWT in header] → API Gateway → [validates token] → Microservice

Token Flow:
Angular → Auth Service → returns JWT (15min) + Refresh Token (7 days)
Angular stores JWT in memory, Refresh Token in HttpOnly cookie
On expiry → Angular silently refreshes using cookie
```

Never validate JWT in individual microservices unless required for performance.
Let the gateway handle it.
