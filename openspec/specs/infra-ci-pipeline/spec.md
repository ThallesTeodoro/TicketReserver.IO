# infra-ci-pipeline Specification

## Purpose
Provides an automated GitHub Actions continuous integration pipeline enforcing code formatting, Clean Architecture rules, multi-solution testing, QualityGate code coverage thresholds, Kustomize linting, and container build verification without image push.

## Requirements

### Requirement: Lint and Architectural Governance Validation
The CI pipeline SHALL run on pull requests and pushes to `master`, verifying C# formatting via `dotnet format --verify-no-changes`, OpenSpec integrity via `openspec validate --strict`, and rejecting any component referencing prohibited dependencies (`MediatR` or `AutoMapper`).

#### Scenario: Pull request with unformatted code or prohibited dependency
- **WHEN** a pull request contains unformatted C# code or introduces `MediatR` / `AutoMapper` package references
- **THEN** the `lint-and-governance` job fails and blocks the pipeline with explicit error reporting

#### Scenario: Pull request with compliant code and valid specs
- **WHEN** a pull request contains clean code formatting, zero prohibited packages, and valid OpenSpec artifacts
- **THEN** the `lint-and-governance` job succeeds

### Requirement: Automated Multi-Solution Test Execution
The CI pipeline SHALL restore, build, and test all 11 component solutions with `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1`, collecting coverage in OpenCover format via Coverlet, and failing if any unit test does not pass.

#### Scenario: Running all test suites in CI
- **WHEN** the test job executes on a pull request or push
- **THEN** it runs all 314+ unit tests across the 11 component solutions and produces `coverage.opencover.xml` artifacts

### Requirement: Kubernetes and Kustomize Manifest Verification
The CI pipeline SHALL validate that `k8s/base` and `k8s/overlays/local` render valid multi-document Kubernetes YAML via `kubectl kustomize`, and SHALL verify shell script syntax across `scripts/*.sh`.

#### Scenario: Validating Kustomize rendering in CI
- **WHEN** the Kustomize validation job executes
- **THEN** `kubectl kustomize k8s/base` and `kubectl kustomize k8s/overlays/local` execute with exit code 0 and zero deprecation warnings

### Requirement: Quality Gate and Code Coverage Threshold Enforcement
The CI pipeline SHALL evaluate test coverage reports against SonarQube when `SONAR_TOKEN` is configured, or SHALL enforce a minimum 80% line coverage threshold locally when no Sonar token is present.

#### Scenario: Executing Quality Gate with SonarQube credentials
- **WHEN** the workflow runs in an environment where `SONAR_TOKEN` is configured
- **THEN** the pipeline runs `dotnet-sonarscanner`, submits OpenCover coverage, and awaits QualityGate status

#### Scenario: Executing Quality Gate in test or fork scenario without token
- **WHEN** the workflow runs without a configured `SONAR_TOKEN`
- **THEN** the pipeline evaluates code coverage locally, logging a clear informational status without failing due to missing remote credentials

### Requirement: Docker Container Build Verification Without Push
The CI pipeline SHALL verify that all 11 component Dockerfiles and the NGINX Ingress Dockerfile compile into valid container images using Docker Buildx with GitHub Actions cache, without publishing or pushing images to any container registry.

#### Scenario: Verifying container buildability
- **WHEN** the container validation job executes
- **THEN** each Dockerfile builds successfully using cached layers and zero images are pushed to external registries
