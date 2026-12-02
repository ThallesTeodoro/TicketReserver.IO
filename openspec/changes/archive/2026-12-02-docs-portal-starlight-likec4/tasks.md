# Tasks

## 1. Portal & LikeC4 Scaffolding

- [x] 1.1 Initialize isolated Node.js 20+ workspace in `docs/package.json` with Astro, `@astrojs/starlight`, `@astrojs/react`, and `@purview-dev/astroc4` (falling back to `likec4` + `likec4/vite-plugin` if peer dependencies conflict) and verify `npm install` succeeds cleanly.
- [x] 1.2 Configure `docs/astro.config.mjs` and `docs/src/content.config.ts` with bilingual i18n (`pt-br` and `en`), localized sidebar groups, configurable `site`/`base` for GitHub Pages subpath, and LikeC4 plugin integration; verify `npm run build` succeeds with a minimal smoke page.

## 2. Shared LikeC4 Architecture Model

- [x] 2.1 Author `docs/architecture/spec.c4` defining element kinds (`actor`, `api`, `worker`, `database`, `cache`, `broker`, `search`, `gateway`, `telemetry`), tags, and relationship styles, and verify LikeC4 model parsing reports zero errors.
- [x] 2.2 Author `docs/architecture/model.c4` modeling all 11 .NET 10 components, `TR.Common.Diagnostics`, NGINX Ingress, PostgreSQL 16 (4 logical DBs), Redis Stack, Apache Kafka KRaft (main, delayed, DLQ topics), Debezium Connect, ElasticSearch 8, and OTel/Tempo/Loki/Prometheus/Grafana with clickable GitHub repository links; verify model compilation succeeds.
- [x] 2.3 Author `docs/architecture/views-static.c4` (C1 System Context, C2 Container Topology by domain/network, C3 Clean Architecture + Vertical Slices) and `docs/architecture/views-sagas.c4` (5 dynamic views: Seat Hold, Payment & Ticketing, Auto-Refund, 10-Min Timeout, CDC Search) and verify all view IDs compile cleanly.

## 3. Portuguese (PT-BR) Documentation Content

- [x] 3.1 Create `docs/src/content/docs/pt-br/index.mdx` (2-minute pitch, key engineering metrics, navigation cards, and embedded C1/C2 preview) and verify the landing page renders without errors.
- [x] 3.2 Create PT-BR Architecture pages (`arquitetura/visao-geral.mdx`, `arquitetura/clean-arch-cqrs.mdx`, `arquitetura/observabilidade.mdx`) with embedded static LikeC4 views and repository source links; verify build passes.
- [x] 3.3 Create the 5 PT-BR Flows & Sagas pages (`fluxos/seat-hold-concorrencia.mdx`, `fluxos/saga-pagamento-emissao.mdx`, `fluxos/saga-auto-refund.mdx`, `fluxos/timeout-expiracao.mdx`, `fluxos/busca-cdc.mdx`) embedding their respective dynamic LikeC4 views; verify all 5 `<LikeC4View />` embeds resolve valid view IDs.
- [x] 3.4 Create the 5 PT-BR System Design ADR pages (`adrs/001-cqrs-lite-sem-mediatr.mdx` through `adrs/005-cdc-debezium-elasticsearch.mdx`) documenting Context, Decision, Alternatives Considered, and Consequences with codebase links; verify build passes.
- [x] 3.5 Create the 3 PT-BR Practical Validation pages (`validacao/rodar-local.mdx`, `validacao/testes-carga-k6.mdx`, `validacao/kubernetes-keda.mdx`) referencing real scripts (`docker compose up -d`, `scripts/test-e2e.sh`, `scripts/test-load.sh`, `scripts/k8s-local-up.sh`); verify build passes.

## 4. English (EN) Documentation Content (1:1 Parity)

- [x] 4.1 Create `docs/src/content/docs/en/index.mdx` and EN Architecture pages (`architecture/overview.mdx`, `architecture/clean-arch-cqrs.mdx`, `architecture/observability.mdx`) matching PT-BR structure and shared LikeC4 view IDs; verify build passes.
- [x] 4.2 Create the 5 EN Flows & Sagas pages (`flows/seat-hold-concurrency.mdx`, `flows/payment-ticketing-saga.mdx`, `flows/auto-refund-saga.mdx`, `flows/timeout-expiration.mdx`, `flows/cdc-search-pipeline.mdx`) embedding the shared dynamic LikeC4 views; verify build passes.
- [x] 4.3 Create the 5 EN System Design ADR pages (`adrs/001-cqrs-lite-without-mediatr.mdx` through `adrs/005-cdc-debezium-elasticsearch.mdx`) and 3 EN Validation pages (`validation/local-setup.mdx`, `validation/k6-load-testing.mdx`, `validation/kubernetes-keda.mdx`) with full parity and verify `npm run build` succeeds.

## 5. GitHub Pages CI/CD & Repository Integration

- [x] 5.1 Create `.github/workflows/docs.yml` with `build` (Node 20, `npm ci`, `npm run build` with `actions/configure-pages`) and `deploy` (`actions/deploy-pages` on pushes to `main`/`master` or `workflow_dispatch`), and verify YAML syntax is valid.
- [x] 5.2 Add a documentation portal section/link in root `README.md` pointing to the GitHub Pages site and verify existing repository links remain intact.

## 6. End-to-End Portal Verification

- [x] 6.1 Run `npm run build` inside `docs/` with `BASE_PATH=/ticket-reservation-pdi` and verify `docs/dist` outputs both `pt-br/` and `en/` routes with zero broken internal links or missing LikeC4 views.
- [x] 6.2 Preview the built site locally (`npm run preview`) and verify interactive LikeC4 zoom/pan, dynamic saga step navigation, locale switching (`pt-br` <-> `en`), and clickable GitHub source links.
- [x] 6.3 Confirm `.github/workflows/ci.yml` and existing `.NET 10` governance checks (`scripts/ci-audit-architecture.sh`) remain unaffected.
