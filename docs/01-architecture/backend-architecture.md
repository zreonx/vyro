# Backend Architecture

VYRO Backend is an **ASP.NET Core 10 modular monolith** (`vyro-backend/Vyro.sln`).

## Solution Layout

```text
vyro-backend/
├── building-blocks/
│   ├── Vyro.BuildingBlocks.Abstractions/   # IVyroModule, Result<T>, Error, PagedResponse<T>, IClock, IDomainEvent
│   ├── Vyro.BuildingBlocks.Persistence/    # Entity base, ModuleDbContext (schema + UTC timestamps), DatabaseOptions
│   ├── Vyro.BuildingBlocks.Security/       # JwtOptions, Pbkdf2PasswordHasher, JwtTokenService, ICurrentUser
│   └── Vyro.BuildingBlocks.Observability/  # CorrelationIdMiddleware, Serilog structured logging setup
├── src/
│   ├── Vyro.Api/                           # Composition root, middleware, OpenAPI, rate limiting, health checks
│   ├── Vyro.Modules.Identity/              # Schema: "identity" (Users, RefreshTokens)
│   ├── Vyro.Modules.Channels/              # Schema: "channels" (Channels)
│   └── Vyro.Modules.Videos/                # Schema: "videos" (Videos, visibility/status enums)
└── tests/
    ├── Vyro.UnitTests/                     # Result, PagedResponse, password hashing, JWT token generation
    ├── Vyro.ArchitectureTests/             # NetArchTest boundary enforcement
    └── Vyro.IntegrationTests/              # WebApplicationFactory API, OpenAPI, correlation ID, 401 auth checks
```

## Module Boundary Rules

1. Every module implements `IVyroModule` (`Name`, `RegisterServices`, `MapEndpoints`).
2. `Domain` namespaces must never depend on `Microsoft.EntityFrameworkCore` or `Microsoft.AspNetCore`.
3. Modules must never directly reference another module's `Infrastructure` namespace.
4. Cross-module communication uses explicit contracts or integration events (added only when needed).
5. No MediatR, CQRS boilerplate, event sourcing, or microservices until a concrete scaling bottleneck justifies them.

## Planned Modules (Phases 2–8)

- `Users`, `Uploads`, `Streaming`, `Comments`, `Reactions`, `Subscriptions`, `Playlists`, `History`, `Notifications`, `Recommendations`, `Moderation`.
