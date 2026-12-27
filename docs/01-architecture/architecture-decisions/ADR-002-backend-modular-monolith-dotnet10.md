# ADR-002: Backend Modular Monolith on .NET 10

- **Status:** Accepted
- **Date:** 2026-12-28

## Context
VYRO needs clear domain separation (Identity, Channels, Videos, Uploads, Engagement, etc.) without premature distributed-systems overhead (service discovery, distributed transactions, multi-repo deployments).

## Decision
Build `vyro-backend` as a .NET 10 / ASP.NET Core 10 modular monolith (`Vyro.sln`) using PostgreSQL with schema-per-module isolation and central package management (`Directory.Packages.props`). Enforce domain purity and cross-module boundaries with automated `NetArchTest.Rules` tests. Avoid MediatR, event sourcing, and microservices unless future scale warrants extraction.

## Consequences
- Simple local development and single-artifact deployment.
- Clean seams exist to extract high-throughput modules (e.g., transcoding worker or streaming metadata) later.
