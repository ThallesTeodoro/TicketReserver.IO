# Tasks

## 1. CI Helper Scripts and Local Parity

- [x] 1.1 Implement `scripts/ci-audit-architecture.sh` to audit clean code formatting and verify prohibition of `MediatR` and `AutoMapper` dependencies, verifying execution locally
- [x] 1.2 Implement `scripts/ci-test-all.sh` to run unit tests across all 11 component solutions with OpenCover coverage collection, verifying execution and report generation

## 2. GitHub Actions Workflow Configuration

- [x] 2.1 Implement the `lint-and-governance` job in `.github/workflows/ci.yml` running `dotnet format --verify-no-changes`, architectural guardrails, and `openspec validate --strict`
- [x] 2.2 Implement the `unit-tests-and-coverage` job in `.github/workflows/ci.yml` with .NET 10 setup, NuGet caching, multi-solution execution, and OpenCover artifact upload
- [x] 2.3 Implement the `k8s-kustomize-validation` job in `.github/workflows/ci.yml` validating `k8s/base` and `k8s/overlays/local` rendering with `kubectl kustomize`
- [x] 2.4 Implement the `quality-gate-sonar` job in `.github/workflows/ci.yml` evaluating SonarQube when `SONAR_TOKEN` is configured with automated fallback to local 80% coverage threshold verification
- [x] 2.5 Implement the `docker-build-verification` job in `.github/workflows/ci.yml` executing Docker Buildx build validation across all 11 component Dockerfiles and Ingress without pushing images

## 3. Workflow Validation and Documentation

- [x] 3.1 Validate `.github/workflows/ci.yml` syntax and job dependencies using YAML linting, verifying valid GitHub Actions workflow structure
- [x] 3.2 Update `PROJECT.md` with documentation on CI pipeline architecture, quality gates, and local verification commands, verifying formatting and links

## Workflow follow-up

- Validate the complete change with `openspec validate setup-ci-pipeline --strict`
- Present proposal and plan to user for review and proceed to implementation when requested
