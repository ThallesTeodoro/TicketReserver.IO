# architecture-diagrams Specification

## Purpose

Defines the shared LikeC4 architecture-as-code model for TicketReserver.IO, providing interactive C1/C2/C3 static diagrams, step-by-step dynamic saga views, and clickable repository links embedded across both portal locales.

## Requirements

### Requirement: Single-source neutral architecture model
The LikeC4 model SHALL be authored in neutral technical English inside `docs/architecture/` (`spec.c4`, `model.c4`, `views-static.c4`, `views-sagas.c4`) and shared without duplication across both `pt-br` and `en` portal pages.

#### Scenario: Updating a service in the architecture model
- **WHEN** a component or relationship is updated in `docs/architecture/model.c4`
- **THEN** both Portuguese and English documentation pages reflect the updated interactive diagram from the same model source

### Requirement: Complete coverage of platform components and infrastructure
The model SHALL represent all 11 .NET 10 components, `TR.Common.Diagnostics`, NGINX Ingress, PostgreSQL 16 (4 logical databases), Redis Stack, Apache Kafka KRaft (main, delayed, and DLQ topics), Debezium Connect, ElasticSearch 8, and the OTel/Tempo/Loki/Prometheus/Grafana telemetry stack.

#### Scenario: Inspecting platform topology completeness
- **WHEN** the C2 container view is rendered
- **THEN** all 3 APIs, 8 background workers, 3 data stores, Kafka streaming/CDC components, Ingress, and telemetry stack are visible and grouped by domain/network

### Requirement: Multi-level static C4 views
The model SHALL expose static views for C1 System Context, C2 Container Topology, and C3 Component Layering (Clean Architecture + Vertical Slices).

#### Scenario: Navigating architectural zoom levels
- **WHEN** a reader interacts with a static view in the portal
- **THEN** the reader can zoom, pan, and drill down from system context into domain containers and internal Clean Architecture layers

### Requirement: Step-by-step dynamic saga views
The model SHALL provide five interactive dynamic views illustrating: Seat Hold & Concurrency, Payment & Ticketing Happy Path, Auto-Refund Compensation Saga, 10-Minute Timeout Reconciliation, and Debezium CDC to ElasticSearch.

#### Scenario: Stepping through the Auto-Refund compensation saga
- **WHEN** a reader opens the Auto-Refund dynamic view
- **THEN** the diagram allows stepping sequentially through `TR.HW.Ticketing` failure, `ticketing.v1.failed`, `TR.HW.Refund`, `payment.v1.refunded`, `TR.HW.ResCompensator`, and `TR.HW.Notification`

### Requirement: Clickable repository links on model elements
Model elements representing services, workers, or infrastructure assets SHALL include metadata links pointing to their corresponding repository paths on GitHub.

#### Scenario: Jumping from a diagram node to source code
- **WHEN** a reader inspects a node such as `TR.HW.Refund` or `TR.API.Reservation` in an embedded diagram
- **THEN** the node exposes a clickable link to the corresponding directory in the TicketReserver.IO repository

### Requirement: Embedded interactive rendering with build-time validation
LikeC4 views SHALL render interactively inside documentation pages and be validated for syntax and view resolution during the portal build.

#### Scenario: Invalid model reference fails build
- **WHEN** a `.c4` file contains a syntax error or an MDX page references a non-existent view ID
- **THEN** the portal build fails with a diagnostic error before deployment
