# docs-deployment Specification

## Purpose

Automates build validation of the LikeC4 model and Astro Starlight portal on pull requests and publishes the static documentation site to GitHub Pages on pushes to the default branch.

## Requirements

### Requirement: Dedicated documentation CI/CD workflow
A GitHub Actions workflow at `.github/workflows/docs.yml` SHALL trigger on pushes and pull requests affecting `docs/**` (or `.github/workflows/docs.yml`), as well as manual `workflow_dispatch`.

#### Scenario: Documentation pull request triggers validation
- **WHEN** a pull request modifies files under `docs/`
- **THEN** the `docs.yml` workflow executes the build validation job without modifying or blocking `.github/workflows/ci.yml`

### Requirement: Build-only validation on pull requests
On pull requests, `.github/workflows/docs.yml` SHALL install dependencies in `docs/`, compile the LikeC4 model, and run the Astro Starlight production build without deploying to GitHub Pages.

#### Scenario: Pull request with valid docs build
- **WHEN** a pull request passes `npm run build` inside `docs/`
- **THEN** the workflow reports success and skips the GitHub Pages deployment job

### Requirement: Automated GitHub Pages deployment on default branch
On pushes to `main` or `master` (or manual dispatch), `.github/workflows/docs.yml` SHALL upload `docs/dist` as a Pages artifact and deploy it to GitHub Pages using official GitHub Pages actions.

#### Scenario: Push to default branch publishes portal
- **WHEN** changes under `docs/` are pushed to `main` or `master` and the build succeeds
- **THEN** the workflow deploys `docs/dist` to the `github-pages` environment

### Requirement: Subpath-safe base and site configuration
The portal build SHALL support configurable `site` and `base` settings so all routes, locale links, assets, and embedded LikeC4 diagrams resolve accurately under a GitHub Pages project subpath.

#### Scenario: Accessing localized routes under project subpath
- **WHEN** the portal is served from `https://<owner>.github.io/<repo>/`
- **THEN** navigating to `/<repo>/pt-br/` and `/<repo>/en/` loads all styles, scripts, and LikeC4 views without 404 asset errors
