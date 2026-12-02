# Design

## Context

See `proposal.md` for motivation and scope. TicketReserver.IO currently maintains architectural and operational knowledge across `README.md`, `PROJECT.md`, `.agents/specification/architecture/arch-decisions.md`, `.agents/specification/infra/infra-spec.md`, `k8s/README.md`, and `tests/e2e-load/README.md`. The repository uses Node.js 20 in CI (`.github/workflows/ci.yml`), targets `main` / `master` branches, and contains 11 .NET 10 components under `components/` plus Docker, Kubernetes, and `k6` assets.

## Goals / Non-Goals

**Goals:**
- Deliver an isolated Node.js 20+ Astro Starlight + LikeC4 workspace inside `docs/` with zero impact on `.NET 10` builds, Docker Compose, or `.github/workflows/ci.yml`.
- Maintain a single neutral-English LikeC4 model (`docs/architecture/*.c4`) shared across `pt-br` and `en` MDX pages to prevent diagram drift.
- Provide direct traceability from every diagram node and architectural claim to actual files in `components/`, `k8s/`, `tests/e2e-load/`, and `docker/`.
- Automate PR build verification and GitHub Pages deployment via `.github/workflows/docs.yml`.

**Non-Goals:**
- Replacing or auto-generating `.agents/specification/**` or OpenSpec capability specs.
- Runtime API mocking or live backend execution inside the static documentation site (validation guides instruct how to run the real local Docker/K8s/k6 stack).
- Adding Node.js dependencies to the repository root (`package.json` stays scoped to `docs/`).

## Decisions

### 1. Portal Engine: Astro Starlight with Native i18n (`pt-br` & `en`)
- **Decision:** Use Astro Starlight (`@astrojs/starlight`) inside `docs/` with `defaultLocale: 'pt-br'` (or root-redirected `pt-br` and `en` locales) and Starlight's built-in sidebar i18n labels and Pagefind search.
- **Alternatives considered:**
  - *Docusaurus*: Heavier React runtime and more boilerplate for custom diagram embeds.
  - *EventCatalog*: Great for Kafka topics/schemas, but too narrow for Clean Architecture, `k6` load testing, Kubernetes/KEDA, and portfolio storytelling.
  - *MkDocs Material*: Python toolchain, whereas Node.js 20 is already standardized in `.github/workflows/ci.yml` and required by LikeC4.
- **Rationale:** Starlight ships fast static builds, clean dark/light UI, instant search, native MDX support, and first-class i18n.

### 2. LikeC4 Integration: `@purview-dev/astroc4` with Official `likec4/vite-plugin` Fallback
- **Decision:** Integrate LikeC4 into Starlight using `@purview-dev/astroc4` (`astroc4()` plugin + `<LikeC4View viewId="..." />` component), pointing to `docs/architecture/*.c4`.
- **Fallback:** If `@purview-dev/astroc4` exhibits peer-dependency or Astro/LikeC4 version incompatibilities during implementation, fall back to the official `likec4/vite-plugin` + `@astrojs/react` (`ReactLikeC4` client-only island wrapper) without changing any `.c4` model files or MDX page structure.
- **Rationale:** `@purview-dev/astroc4` provides the cleanest Starlight DX (`<LikeC4View />` and `.c4` syntax highlighting), while the official Vite plugin guarantees a supported escape hatch.

### 3. Single-Source Neutral `.c4` Model Shared Across Locales
- **Decision:** Author all LikeC4 files (`spec.c4`, `model.c4`, `views-static.c4`, `views-sagas.c4`) in neutral technical English (matching service names `TR.API.*`, `TR.HW.*`, Kafka topics `reservation.v1.checkout_req`, `ticketing.v1.failed`, etc.) and embed the exact same `viewId`s in both `src/content/docs/pt-br/` and `src/content/docs/en/`.
- **Alternatives considered:** Duplicating `.c4` models per language (`model.pt-br.c4` / `model.en.c4`).
- **Rationale:** Eliminates diagram drift and halves maintenance effort while keeping technical identifiers consistent with the codebase.

### 4. Code Traceability & Canonical Repository Links
- **Decision:** Define a single repository URL helper/constant (e.g., `https://github.com/thallesteodoro/ticket-reservation-pdi/tree/main/...` or derived from GitHub Actions `GITHUB_REPOSITORY` / `GITHUB_REF_NAME` with fallback) used by both LikeC4 `link` metadata and MDX reference links.
- **Rationale:** Ensures every diagram node and deep-dive page links cleanly to the live GitHub source during portfolio browsing and interviews, while staying easy to update if the repo slug changes.

### 5. Directory Layout & Sidebar Structure
```text
docs/
├── package.json                        # Isolated Node 20+ Astro + Starlight + LikeC4 scripts
├── astro.config.mjs                    # Starlight i18n (pt-br, en), sidebar, site/base, astroc4
├── architecture/                       # Shared LikeC4 model (neutral technical English)
│   ├── spec.c4                         # Element kinds, relationship styles, tags (api, worker, db, kafka, otel)
│   ├── model.c4                        # 11 .NET components, TR.Common.Diagnostics, Ingress, PG, Redis, Kafka, ES, OTel
│   ├── views-static.c4                 # C1 Context, C2 Containers/Networks, C3 Clean Arch & Vertical Slices
│   └── views-sagas.c4                  # 5 Dynamic Views (Hold, Happy Path, Auto-Refund, Timeout 10m, CDC Search)
└── src/
    ├── content.config.ts               # Starlight docsLoader + docsSchema
    └── content/docs/
        ├── pt-br/                      # Portuguese (PT-BR) content
        │   ├── index.mdx               # Portfolio landing (2-min pitch, metrics, C1/C2 preview)
        │   ├── arquitetura/            # visao-geral, clean-arch-cqrs, observabilidade
        │   ├── fluxos/                 # seat-hold-concorrencia, saga-pagamento-emissao, saga-auto-refund, timeout-expiracao, busca-cdc
        │   ├── adrs/                   # 001..005 System Design ADRs
        │   └── validacao/              # rodar-local, testes-carga-k6, kubernetes-keda
        └── en/                         # English (EN) content with 1:1 structural parity
            ├── index.mdx
            ├── architecture/
            ├── flows/
            ├── adrs/
            └── validation/
```

### 6. CI/CD Deployment Flow (`.github/workflows/docs.yml`)
- **Decision:** Use a dedicated workflow triggered on `push` (`main`, `master`) and `pull_request` filtered by `paths: ['docs/**', '.github/workflows/docs.yml']`, plus `workflow_dispatch`.
- **Jobs:**
  1. `build`: Runs `npm ci` and `npm run build` in `docs/` (Node 20), configuring `SITE_URL` and `BASE_PATH` from GitHub Pages metadata (`actions/configure-pages@v5`), and uploads `docs/dist` via `actions/upload-pages-artifact@v3` on deployable branches.
  2. `deploy`: Runs only on `push` to `main`/`master` or `workflow_dispatch` (`needs: build`), deploying via `actions/deploy-pages@v4` with `pages: write` and `id-token: write` permissions.

## Risks / Trade-offs

- **[Risk] `@purview-dev/astroc4` compatibility with latest Astro Starlight / LikeC4 versions** → Pin compatible versions in `docs/package.json` and verify `npm run build` early in Phase 1; if blocked, switch to the official `likec4/vite-plugin` + `@astrojs/react` wrapper.
- **[Risk] GitHub Pages subpath (`/<repo>/`) breaking root-relative links or LikeC4 assets** → Configure `site` and `base` in `astro.config.mjs` using `actions/configure-pages` output (or `BASE_PATH` env var) and test locally with `astro preview` using the subpath.
- **[Risk] Bilingual content drift over time (`pt-br` vs `en`)** → Enforce 1:1 file/section parity during initial authoring and keep diagrams in a single neutral-English LikeC4 model.
- **[Risk] GitHub Pages repository setting not enabled (`Source: GitHub Actions`)** → Document the one-time repository Settings -> Pages -> Source: GitHub Actions prerequisite in `tasks.md` / deployment notes.

## Migration / Deployment Plan

1. Implement `docs/` and `.github/workflows/docs.yml` in a feature branch and open a PR to verify the `build` job passes cleanly.
2. Merge to `main`/`master` and ensure GitHub repository **Settings -> Pages -> Build and deployment -> Source** is set to **GitHub Actions**.
3. Verify the live site at `https://<owner>.github.io/<repo>/` for both `/pt-br/` and `/en/`, including interactive LikeC4 zoom/dynamic steps and GitHub source links.
4. Rollback is trivial: revert the commit or disable `.github/workflows/docs.yml` with zero effect on runtime services.
