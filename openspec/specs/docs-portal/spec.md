# docs-portal Specification

## Purpose

Provides a bilingual (PT-BR and EN) public documentation portal for TicketReserver.IO that combines portfolio-grade storytelling with direct traceability to repository source code and validation artifacts.

## Requirements

### Requirement: Bilingual localization with structural parity
The documentation portal SHALL support Portuguese (`pt-br`) and English (`en`) locales with a built-in locale switcher and matching page hierarchy across both languages.

#### Scenario: Switching between Portuguese and English
- **WHEN** a reader selects the alternate locale from any documentation page
- **THEN** the portal navigates to the equivalent translated page in the selected language without broken routes

### Requirement: Portfolio landing page
The portal SHALL provide a landing page per locale presenting a concise 2-minute architectural pitch, key platform metrics, and direct navigation cards to architecture, sagas, ADRs, and validation guides.

#### Scenario: First-time visitor inspects the landing page
- **WHEN** a visitor opens the portal root for either locale
- **THEN** the page displays the TicketReserver.IO value proposition, core resilience highlights, and links to deep-dive sections

### Requirement: Architecture deep-dive section
The portal SHALL include an Architecture section covering system topology and network isolation, Clean Architecture with Vertical Slices and CQRS Lite, and full-stack W3C observability over Kafka.

#### Scenario: Reader explores internal architecture patterns
- **WHEN** a reader opens the Clean Architecture and Observability pages
- **THEN** the pages explain the pattern constraints (no MediatR/AutoMapper, `JsonResponse`, W3C `traceparent` propagation) and link to the corresponding components

### Requirement: Interactive flows and sagas section
The portal SHALL document the five core runtime flows—Seat Hold & Concurrency, Payment & Ticketing Happy Path, Auto-Refund Compensation Saga, 10-Minute Timeout Expiration, and CDC-to-ElasticSearch Search Pipeline—with embedded interactive diagrams.

#### Scenario: Reader inspects a distributed saga flow
- **WHEN** a reader opens any of the five flow pages
- **THEN** the page presents the business problem, failure modes, and an embedded interactive diagram walking through each step

### Requirement: System Design Architecture Decision Records
The portal SHALL publish five structured ADRs covering CQRS Lite without MediatR, Redis Lock with `noeviction`, Transactional Outbox vs Dual Write, Choreographed Saga with Auto-Refund, and Debezium CDC to ElasticSearch.

#### Scenario: Interviewer reviews architectural trade-offs
- **WHEN** a reader opens any ADR page
- **THEN** the ADR states the Context, Decision, Alternatives Considered, and Consequences with references to repository evidence

### Requirement: Practical validation and execution guides
The portal SHALL provide reproducible guides for running the stack locally via Docker Compose, executing `k6` E2E and Thundering Herd load tests, and deploying to local Kubernetes with Kustomize and KEDA.

#### Scenario: Engineer reproduces Thundering Herd validation
- **WHEN** an engineer follows the `k6` load testing validation page
- **THEN** the guide provides the exact repository commands (`scripts/test-e2e.sh`, `scripts/test-load.sh contention`) and expected assertions (`1` `201 Created`, `N-1` `409 Conflict`)

### Requirement: Direct codebase traceability
Documentation pages SHALL include clickable links pointing directly to relevant repository source directories and scripts (`components/`, `k8s/`, `tests/e2e-load/`, `docker/`).

#### Scenario: Clicking a code reference during a technical review
- **WHEN** a reader clicks a component or script reference link in the portal
- **THEN** the link resolves to the corresponding path in the TicketReserver.IO GitHub repository
