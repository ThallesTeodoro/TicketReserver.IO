# Suíte de Testes E2E e Carga (`k6`)

Esta suíte valida o comportamento ponta a ponta (Saga completa) e a resistência à concorrência extrema do **TicketReserver.IO** através do NGINX API Gateway, utilizando `k6` (via binário local ou container `grafana/k6:latest`).

## Pré-requisitos

1. Stack em execução via Docker Compose (`docker compose up -d`) ou Kubernetes local (`./scripts/k8s-local-up.sh`).
2. `Docker` instalado (não é necessário instalar `k6` no host; os scripts usam `grafana/k6:latest` automaticamente se `k6` não estiver no `$PATH`).
3. Pelo menos 1 `Venue` populado no banco `catalog_events_db` (via migrations/seeds).

## Cenários Disponíveis

| Script | Descrição | O que valida |
| :--- | :--- | :--- |
| `e2e-saga.js` | Fluxo E2E completo | `GET /venues` -> `POST /events` -> `PATCH /status` (`SALES_OPEN`) -> Polling CDC (`GET /search`) -> Cancelamento + Re-Hold -> Hold + Checkout -> Convergência de status |
| `load-seat-contention.js` | *Thundering Herd* (Concorrência) | `N` VUs disputando exatamente o mesmo `SeatId` simultaneamente: garante `1` HTTP `201 Created`, `N-1` HTTP `409 Conflict` e `0` erros 5xx |
| `load-catalog-search.js` | Estresse de Leitura | Carga sustentada (`ramping-vus`) em `/venues`, `/events` e `/search` validando SLOs de latência p95 (< 500ms) e erro (< 1%) |

## Como Executar

### 1. Teste E2E da Saga Completa
```bash
./scripts/test-e2e.sh
```

Contra outra URL (ex.: Kubernetes port-forward na porta `8080`):
```bash
BASE_URL=http://localhost:8080 ./scripts/test-e2e.sh
```

### 2. Teste de Concorrência (*Thundering Herd* no mesmo assento)
```bash
# Padrão: 50 VUs simultâneos no mesmo SeatId
./scripts/test-load.sh contention

# Customizado: 100 VUs simultâneos
VUS=100 ./scripts/test-load.sh contention
```

### 3. Teste de Estresse de Leitura (Catálogo e Busca)
```bash
# Padrão: 20 VUs por 30s
./scripts/test-load.sh search

# Customizado: 40 VUs por 1 minuto
VUS=40 DURATION=1m ./scripts/test-load.sh search
```

## Observabilidade durante os Testes

Todas as requisições injetam automaticamente o header W3C `traceparent` e `X-Request-ID`, permitindo acompanhar os traces distribuídos completos no **Grafana Tempo** e o consumo/lag no **Prometheus** e **KEDA** durante a execução da carga.
