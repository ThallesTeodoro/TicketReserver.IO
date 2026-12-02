# Proposal

## Why

TicketReserver.IO is a high-concurrency PDI platform spanning 11 .NET 10 components, NGINX Ingress, PostgreSQL 16 (4 logical databases), Redis Stack (`SET NX EX 600` + `noeviction`), Apache Kafka KRaft (main, delayed, and DLQ topics), Debezium CDC to ElasticSearch 8, OpenTelemetry (Tempo/Loki/Prometheus/Grafana), Kubernetes/Kustomize/KEDA, and `k6` Thundering Herd load tests. Today, its architectural and operational documentation is scattered across `README.md`, `PROJECT.md`, and `.agents/specification/**`, making it hard to present cohesively in a public portfolio or navigate live during technical interviews. We need a didactic, bilingual (PT-BR & EN) documentation portal that presents the big picture clearly while staying directly linked to the real codebase and validation artifacts.

## What Changes

- Create a bilingual (**PT-BR** and **EN**) documentation portal in `docs/` built with **Astro Starlight** and native i18n routing.
- Author an architecture-as-code model in **LikeC4** (`docs/architecture/*.c4`) in neutral technical English, shared across both locales, and embedded interactively inside Starlight MDX pages.
- Structure the portal for both portfolio storytelling and technical interview deep dives:
  - **Landing page**: 2-minute architectural pitch, key engineering metrics (11 components, zero overselling via Redis lock, W3C distributed tracing), and quick navigation.
  - **Architecture**: System topology & network isolation, Clean Architecture + Vertical Slices + CQRS Lite (without MediatR/AutoMapper), and Full-Stack Observability (W3C `traceparent` over Kafka to Tempo/Loki/Prometheus).
  - **Flows & Sagas** (5 interactive walkthroughs): Seat Hold & Concurrency, Payment & Ticketing Happy Path, Auto-Refund Compensation Saga, 10-Minute Timeout Expiration, and CDC-to-ElasticSearch Search Pipeline.
  - **System Design ADRs** (5 decision records): CQRS Lite without MediatR, Redis Lock & `noeviction`, Transactional Outbox vs Dual Write, Choreographed Saga & Auto-Refund, and Debezium CDC to ElasticSearch.
  - **Practical Validation**: Local Docker Compose setup, `k6` E2E & Thundering Herd load tests, and Kubernetes/Kustomize + KEDA autoscaling.
- Add `.github/workflows/docs.yml` to validate LikeC4 + Starlight builds on pull requests and deploy the static site to GitHub Pages on pushes to `main`/`master`.
- Optionally add a reference link in root `README.md` pointing to the published documentation portal.

## Capabilities

### New Capabilities
- `docs-portal`: Bilingual (PT-BR & EN) Astro Starlight documentation portal with portfolio landing, architecture deep dives, saga walkthroughs, System Design ADRs, practical validation guides, and direct links to repository source files.
- `architecture-diagrams`: Shared LikeC4 architecture-as-code model (`spec.c4`, `model.c4`, `views-static.c4`, `views-sagas.c4`) providing interactive C1/C2/C3 static views, 5 step-by-step dynamic saga views, and clickable links to repository paths embedded in Starlight pages.
- `docs-deployment`: Dedicated GitHub Actions workflow (`.github/workflows/docs.yml`) that validates LikeC4 model compilation and Astro Starlight static builds on PRs and deploys `docs/dist` to GitHub Pages on `main`/`master`.

### Modified Capabilities
<!-- None: existing .NET services, infrastructure, and CI jobs remain unchanged. -->

## Impact

- **New directories/files**: `docs/` (isolated Node.js 20+ Astro Starlight + LikeC4 project) and `.github/workflows/docs.yml`.
- **Minor doc update**: Root `README.md` link to the published documentation portal.
- **Zero runtime/CI impact**: Existing .NET 10 solutions (`components/`), `docker-compose.yml`, `k8s/`, `tests/e2e-load/`, and `.github/workflows/ci.yml` are unaffected.
