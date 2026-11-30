# Design

## Context

The TicketReserver.IO platform comprises 11 independent microservices and workers in `components/`, shared OpenTelemetry telemetry in `common/`, Kubernetes manifests in `k8s/`, and deployment scripts in `scripts/`. While 314 unit tests exist with `coverlet.collector` and all manifests are validated locally, the project currently lacks an automated Continuous Integration pipeline to protect the codebase against regressions, enforce architectural invariants, and validate container builds.

See `proposal.md` for the motivation and high-level scope.

## Goals / Non-Goals

**Goals:**
- Provide a robust GitHub Actions workflow in `.github/workflows/ci.yml` triggered on pull requests and pushes to `master`.
- Structure the pipeline into 5 decoupled jobs with maximum parallelism for fast developer feedback.
- Enforce strict architectural compliance (prohibiting `MediatR` and `AutoMapper` per `PROJECT.md` rules).
- Run all unit test suites across the 11 component solutions with OpenCover coverage collection and invariant globalization.
- Validate Kubernetes Kustomize manifests (`k8s/base` and `k8s/overlays/local`) and shell script syntax.
- Support SonarQube QualityGate evaluation when `SONAR_TOKEN` is supplied, with an automated fallback to a local 80% code coverage threshold when credentials are not configured.
- Verify container image buildability for all 11 components + Ingress NGINX with Docker Buildx and GHA caching, strictly without pushing images to any registry.
- Provide local helper scripts (`scripts/ci-audit-architecture.sh` and `scripts/ci-test-all.sh`) for seamless developer-to-CI parity.

**Non-Goals:**
- Pushing container images to Docker Hub, GitHub Container Registry (GHCR), or cloud registries.
- Continuous Deployment (CD) or live cluster provisioning.
- Hosting or provisioning a self-hosted SonarQube server instance.

## Decisions

### Decision 1: Pipeline Topology and Job Dependencies

We organize the workflow into five focused jobs:

```text
[ Trigger: Push / Pull Request ]
       │
       ├──► Job 1: lint-and-governance (Parallel)
       ├──► Job 2: unit-tests-and-coverage (Parallel)
       │         │
       │         └──► Job 4: quality-gate-sonar (Needs: tests)
       ├──► Job 3: k8s-kustomize-validation (Parallel)
       └──► Job 5: docker-build-verification (Parallel)
```

*Rationale*: Jobs 1, 2, 3, and 5 run immediately in parallel on distinct runner nodes, providing feedback on syntax, K8s, and tests within ~90 seconds. Job 4 depends only on Job 2's coverage report artifact.

### Decision 2: Architectural Governance Guardrail

Per `PROJECT.md`, the platform mandates native CQRS Lite and explicitly forbids `MediatR` and `AutoMapper`. We implement an automated check in `scripts/ci-audit-architecture.sh` and Job 1:
```bash
if grep -rnE "PackageReference.*(MediatR|AutoMapper)" components/; then
  echo "[ERROR] Prohibited libraries (MediatR / AutoMapper) detected!"
  exit 1
fi
```
*Rationale*: Prevents accidental introduction of heavy reflection-based libraries that violate the core architectural guidelines.

### Decision 3: SonarQube QualityGate with Local Coverage Fallback

In a test or open-source PDI scenario, remote SonarQube credentials may not always be available (e.g. forks, local test runs, or environments without a SonarCloud subscription). 

We handle this via conditional orchestration in `Job 4`:
1. Check if `secrets.SONAR_TOKEN` is non-empty.
2. If **present**: Setup Java 17, install `dotnet-sonarscanner`, begin analysis, compile, import OpenCover reports, and enforce Sonar QualityGate check.
3. If **absent**: Execute a local coverage gate parsing the generated OpenCover XML files to verify overall line coverage >= 80% and print a structured summary report. The job succeeds without failing due to missing remote secrets.

### Decision 4: Docker Buildx Verification Without Registry Push

Job 5 verifies all 12 Dockerfiles (11 services + Ingress):
- Uses `docker/setup-buildx-action@v3`.
- Uses `actions/cache` and Buildx GitHub Actions cache (`cache-from: type=gha`, `cache-to: type=gha,mode=max`).
- Passes `--output type=image,push=false` (or `--load` dry-run).

*Rationale*: Fully validates multi-stage Docker build recipes, dependency installations, and layer assembly while adhering to the user's explicit requirement of no image pushes.

## Risks / Trade-offs

- **[Risk]**: Running 11 solutions builds sequentially in a single runner could consume 3-4 minutes.
  - *Mitigation*: Enable NuGet caching via `actions/setup-dotnet@v4` with `cache: true` and run compilation with `-m` (parallel build threads).
- **[Risk]**: Java 17 dependency for SonarScanner tool.
  - *Mitigation*: Isolate Java setup exclusively inside Job 4 using `actions/setup-java@v4`, leaving Jobs 1, 2, 3, and 5 lightweight and fast.
- **[Risk]**: Globalization invariant discrepancy on Linux runners.
  - *Mitigation*: Set `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT: "1"` as a workflow-level environment variable.

## Migration Plan

1. Commit `.github/workflows/ci.yml` and supporting helper scripts under `scripts/`.
2. Push branch or commit to `master` to trigger the initial automated GitHub Actions run.
3. Verify all 5 jobs complete successfully in GitHub Actions.
