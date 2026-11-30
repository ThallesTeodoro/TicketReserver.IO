# Proposal

## Why

The TicketReserver.IO platform comprises 11 microservices and workers, centralized OpenTelemetry observability, and declarative Kubernetes Kustomize manifests. Currently, testing and validating code formatting, architectural rules, test execution, Kubernetes rendering, and container builds are manual processes performed on developer workstations. 

Implementing a comprehensive GitHub Actions CI pipeline establishes continuous engineering validation for every pull request and push to `master`. It enforces project architectural rules (preventing forbidden packages such as MediatR and AutoMapper), ensures 100% test passing across all 11 solutions with coverage collection, validates Kustomize manifests, checks SonarQube/Coverlet QualityGates, and verifies Docker container builds without publishing images to external registries.

## What Changes

- **GitHub Actions CI Workflow (`.github/workflows/ci.yml`)**:
  - **Job 1 (`lint-and-governance`)**: Verifies code formatting with `dotnet format --verify-no-changes`, performs OpenSpec specification validation (`openspec validate --strict`), and executes an automated architectural audit blocking forbidden dependencies (`MediatR`, `AutoMapper`).
  - **Job 2 (`unit-tests-and-coverage`)**: Restores and compiles all 11 component solutions using .NET 10, runs all 314+ unit tests with `coverlet.collector` in OpenCover format, and uploads combined test results.
  - **Job 3 (`k8s-kustomize-validation`)**: Validates `k8s/base` and `k8s/overlays/local` rendering with `kubectl kustomize`, and verifies shell script syntax (`scripts/*.sh`).
  - **Job 4 (`quality-gate-sonar`)**: Analyzes code quality and test coverage reports against SonarQube / SonarScanner. Configured conditionally: if `SONAR_TOKEN` is present, it validates against the remote SonarQube QualityGate; if absent (test/fork scenario), it evaluates a local code coverage threshold (>= 80%) using `reportgenerator` or coverage metrics.
  - **Job 5 (`docker-build-verification`)**: Executes build-only validation for all 11 component Dockerfiles and the NGINX Ingress image using Docker Buildx with GitHub Actions cache (`type=gha`), without pushing images to any container registry.
- **Helper Scripts (`scripts/`)**:
  - `scripts/ci-audit-architecture.sh`: Script to audit forbidden dependencies and Clean Architecture invariants.
  - `scripts/ci-test-all.sh`: Script to run all solution tests and collect coverage reports deterministically.
- **Documentation**:
  - Updates to `PROJECT.md` detailing the CI pipeline structure and quality gates.

## Capabilities

### New Capabilities

- `infra-ci-pipeline`: Automated continuous integration pipeline executing code formatting checks, architectural rule enforcement, multi-solution unit testing, SonarQube/Coverlet QualityGate validation, Kustomize manifest verification, and container build validation without image push.

### Modified Capabilities

None. Existing microservice domain logic, APIs, and Kubernetes manifests remain unchanged.

## Impact

- **CI/CD Infrastructure**: New directory `.github/workflows/` containing `ci.yml`.
- **Operational Scripts**: Additions to `scripts/` to enable local parity with CI execution.
- **Repository Health**: Automated feedback on pull requests and commits to `master`.
