# Diretrizes do Projeto - Sistema de Reserva de Ingressos (TicketReserver.IO)

Este documento define as diretrizes de arquitetura, padrões de design, convenções de código e stack tecnológica para o desenvolvimento do sistema de reservas de ingressos de alta concorrência da plataforma **TicketReserver.IO**.

O sistema é orientado a eventos (Event-Driven Architecture), baseado em **Clean Architecture**, **CQRS Lite Nativo** e microsserviços distribuídos, com foco em resiliência extrema, consistência eventual e eliminação de contenção de inventário (Seat Hold distribuído).

---

## 1. Visão Geral da Arquitetura

O ecossistema é composto por microsserviços e workers independentes operando sobre Apache Kafka e PostgreSQL. Cada microsserviço adota internamente **Clean Architecture** combinada com **Vertical Slices** na camada de Aplicação.

### 1.1. Camadas da Solução (Clean Architecture)
A solução possui isolamento estrito entre quatro camadas e a suíte de testes:
*   **Domain:** O coração da aplicação. Contém Entidades ricas, Value Objects, Enums e Exceções de Domínio. Não possui dependências de pacotes externos além do BCL do .NET (zero referências a ORMs ou frameworks).
*   **Application:** Casos de uso organizados em *Vertical Slices* (`Application/{Aggregate}/{UseCase}/`), contendo Commands, Queries, Handlers nativos, validadores FluentValidation, mapeamentos estáticos e contratos/portas de infraestrutura (`IRepository`, `IUnitOfWork`, `IMessagePublisher`).
*   **Infrastructure:** Implementação das portas. Persistência híbrida via EF Core e Dapper, adaptadores de mensageria (Kafka/Confluent.Kafka), Redis e clientes externos.
*   **WebApi:** Ponto de entrada HTTP utilizando **Carter** (`CarterModule`), contratos de requisição/resposta, envelope padronizado `JsonResponse<TData, TError>` e middleware global de exceções.
*   **UnitTests:** Testes unitários com `xUnit`, `Moq` e `FluentAssertions` seguindo o padrão AAA.

### 1.2. CQRS Lite Nativo (Sem MediatR)
*   **Sem Bibliotecas Pesadas:** É expressamente proibido o uso de `MediatR` ou `AutoMapper`.
*   **Contratos Próprios:** Utilizamos interfaces enxutas (`ICommand<TResponse>`, `ICommandHandler<TCommand, TResponse>`, `IQuery<TResponse>`, `IQueryHandler<TQuery, TResponse>`).
*   **Registro por DI:** Os handlers são registrados via Assembly Scan nativo ou extensão determinística no container de DI.
*   **Mapeamento Explícito:** Mapeamentos entre Entidades e DTOs/Responses são implementados exclusivamente através de métodos de extensão estáticos (`{Entity}MappingExtensions.cs`).

---

## 2. Stack Tecnológica (.NET Ecosystem)

*   **Linguagem & Runtime:** C# / .NET 10 (com `<Nullable>enable</Nullable>`).
*   **API & Endpoints:** ASP.NET Core Minimal APIs gerenciadas via **Carter** (`CarterModule`).
*   **CQRS:** CQRS Lite nativo em C# (sem dependências externas).
*   **Validação de Entrada:** FluentValidation (validação de contratos HTTP e formato sintático).
*   **Persistência Relacional:**
    *   **EF Core (PostgreSQL / Npgsql):** Para comandos, transações de escrita e Unit of Work (mapeamento 100% via Fluent API).
    *   **Dapper:** Para consultas de leitura de alta performance e paginação rápida (estritamente parametrizadas).
*   **Cache & Lock Distribuído:** StackExchange.Redis (Seat Hold via `SET NX EX`).
*   **Mensageria:** Apache Kafka via `Confluent.Kafka` ou abstração compatível com Outbox/Inbox resiliente.
*   **Busca:** ElasticSearch sincronizado via Debezium (CDC) e Worker de Replicação.
*   **Resiliência & Políticas:** Polly (Retry com Exponential Backoff e Circuit Breaker).
*   **Telemetria:** OpenTelemetry (Traces com W3C `traceparent`, Metrics) com Serilog e OTLP.
*   **Testes:** xUnit, Moq, FluentAssertions e Bogus.

---

## 3. Topologia de Microsserviços e Fluxos (System Design)

Conforme formalizado nas decisões arquiteturais (`.agents/specification/architecture/arch-decisions.md`):

### 3.1. Microsserviços e Domínios
1. **Catálogo de Eventos (`SVC_EVENTOS`):** API de Eventos (`TR.API.Events`), Redis Cache, Eventos DB (PostgreSQL) e Debezium (CDC) enviando eventos para o Kafka.
2. **Busca (`SVC_BUSCA`):** API Search (TR.API.Search) sobre ElasticSearch, atualizada pelo worker de replicação que consome o CDC do Kafka.
3. **Reserva (`SVC_RESERVA`):**
   * **API de Reserva (`TR.API.Reservation`):** Endpoints `/hold` (garantia de assento temporária) e `/checkout` (envio para pagamento).
   * **Worker OutboxRelay:** Lê tabela Outbox do PostgreSQL e publica mensagens no Kafka.
   * **Worker Timeout (`TR.HW.ResTimeout`):** Consome de tópicos com atraso (`Kafka_Delayed`) e cancela/expira reservas não pagas após 10 minutos.
   * **Worker de Compensação:** Atualiza reserva para `CANCELLED` em caso de estorno.
4. **Pagamento (`SVC_PAGAMENTO`):**
   * **Worker Pagamento (`TR.HW.Payment`):** Consome `reservation.checkout_req`, processa transação e publica `payment.approved`.
   * **Worker Estorno Automático (`TR.HW.Refund`):** Consome `ticketing.failed`, invoca o Gateway de Pagamento para Void/Refund, marca transação como `REFUNDED` e publica `payment.refunded`.
5. **Emissão de Ingressos (`SVC_TICKETING`):**
   * **Worker Ticketing (`TR.HW.Ticketing`):** Consome `payment.approved` e persiste o ingresso. Em caso de falha de concorrência, emite `ticketing.failed`.
6. **Notificação (`SVC_NOTIFICACAO`):** Worker para envio de confirmações e avisos de estorno por e-mail/push.

### 3.2. Padrões de Resiliência e Concorrência
*   **Seat Hold (Lock em Memória):** `/hold` realiza lock atômico no Redis (`SET seat:{id} NX EX 600`) antes de qualquer gravação no Postgres.
*   **Transactional Outbox:** Toda alteração de estado no Postgres grava a mensagem na tabela `outbox_messages` na mesma transação atômica. O `OutboxRelay` despacha os eventos para o Kafka.
*   **Delayed Messaging (Timeout 10 min):** O evento `reservation.hold_created` é roteado para tópicos Kafka de atraso/TTL, entregando a mensagem ao `TR.HW.ResTimeout` após 10 minutos para reconciliação.
*   **Saga de Compensação e Auto-Refund:** Falhas na emissão (`ticketing.failed`) desencadeiam estorno imediato no Gateway de Pagamento (`TR.HW.Refund`), publicação de `payment.refunded`, cancelamento da reserva e notificação do cliente.

---

## 4. Estrutura de Solução, Componentes e Namespaces

A nomenclatura padrão do ecossistema segue rigorosamente o formato de namespace:
`TR.[Tipo].[Descricao]`
Onde `[Tipo]` pode ser:
*   `API`: APIs HTTP públicas (ex: `TR.API.Events`, `TR.API.Search`, `TR.API.Reservation`)
*   `HW`: Heavy Workers / Background Services (ex: `TR.HW.Payment`, `TR.HW.Ticketing`, `TR.HW.ResTimeout`, `TR.HW.Refund`)
*   `KFK`: Componentes ou conectores dedicados de streaming Kafka

Cada componente reside no diretório `components/` com uma subpasta nomeada com seu namespace base, contendo sua solução (.sln), Dockerfile e arquivo `docker-compose.yml` fragmentado:

```text
ticket-reservation-pdi/
├── docker-compose.yml                                # Compose raiz que agrega serviços via `include`
├── components/                                       # Diretório agregador de componentes da plataforma
│   ├── TR.API.Events/                                # Pasta do componente
│   │   ├── TR.API.Events.sln                         # Solução dedicada .NET 10
│   │   ├── Dockerfile                                # Build multi-stage .NET 10
│   │   ├── docker-compose.yml                        # Compose fragmentado do serviço
│   │   ├── source/
│   │   │   ├── TR.API.Events.Domain/                 # Entidades ricas, Value Objects, Enums, Exceptions
│   │   │   │   ├── Contracts/Persistence/            # IRepository<T>, IUnitOfWork
│   │   │   │   └── Entities/                         # Entidades com invariantes e IReadOnlyCollection
│   │   │   ├── TR.API.Events.Application/            # Casos de uso em Vertical Slices
│   │   │   │   ├── Common/Messaging/                 # ICommand, IQuery, ICommandHandler, IQueryHandler
│   │   │   │   └── {Aggregate}/{UseCase}/            # Command/Query, Handler, Validator, Mappings
│   │   │   ├── TR.API.Events.Infrastructure/         # EF Core, Repositories, Dapper, Postgres
│   │   │   │   ├── Messaging/                        # Producers, Consumers, OutboxPublisher
│   │   │   │   └── Persistence/                      # DbContext, Configurations (Fluent API), Repositories
│   │   │   └── TR.API.Events.WebApi/                 # CarterModules, Program.cs, JsonResponse, Middlewares
│   │   │       ├── Contracts/                        # JsonResponse<TData, TError>
│   │   │       ├── Endpoints/                        # CarterModules por agregado
│   │   │       └── Middlewares/                      # ExceptionHandlerMiddleware global
│   │   └── tests/
│   │       └── TR.API.Events.UnitTests/              # Testes AAA com xUnit, Moq e FluentAssertions
│   │           └── Application/{Aggregate}/{UseCase}Tests.cs
│   ├── TR.API.Reservation/
│   ├── TR.API.Search/
│   └── TR.HW.*/
```

### 4.1. Orquestração Modular de Containers (Docker Compose `include`)
Para evitar um `docker-compose.yml` monolítico e inchado na raiz, cada componente define seu próprio `docker-compose.yml` conectado à rede bridge compartilhada (`ticketreserver-internal-net`). O `docker-compose.yml` da raiz utiliza a diretiva nativa `include:` para agregar todos os módulos:
```yaml
include:
  - ./components/TR.API.Events/docker-compose.yml
```

### 4.2. Orquestração em Kubernetes com Kustomize
Para escalabilidade horizontal (HPA v2), autoscaling orientado a eventos via KEDA (lag de filas Kafka), gerenciamento de réplicas e simulação de ambiente de produção, a plataforma disponibiliza manifestos declarativos organizados via **Kustomize** no diretório `k8s/`:
* `k8s/base/`: Definições agnósticas de Deployments, ClusterIP Services, Ingress, HPA, KEDA ScaledObjects e bridges de rede `ExternalName` para a infraestrutura de dados local (`host.docker.internal`).
* `k8s/overlays/local/`: Overlay para clusters locais de desenvolvimento (Kind, Minikube, K3d ou Docker Desktop) no namespace `ticketreserver`.
* Automação via scripts: `scripts/k8s-local-up.sh` (build de imagens locais e deploy) e `scripts/k8s-local-down.sh` (teardown). Veja detalhes em [k8s/README.md](file:///home/thallesteodoro/development/ticket-reservation-pdi/k8s/README.md).

### 4.3. Pipeline de Integração Contínua (CI/CD com GitHub Actions)
A integridade da plataforma é validada a cada push e pull request através do workflow automatizado em `.github/workflows/ci.yml`, composto por 5 jobs paralelos:
* **`lint-and-governance`:** Auditoria de formatação C# (`dotnet format`), integridade OpenSpec e verificação estática das Regras de Ouro (bloqueio de `MediatR` e `AutoMapper`).
* **`unit-tests-and-coverage`:** Compilação e execução de todos os testes unitários das 11 soluções com coleta OpenCover via Coverlet.
* **`k8s-kustomize-validation`:** Validação de renderização de manifestos `k8s/base` e `k8s/overlays/local` via `kubectl kustomize` e checagem de sintaxe de scripts shell.
* **`quality-gate-sonar`:** Análise com SonarScanner quando `SONAR_TOKEN` estiver configurado, com fallback automático para validação de QualityGate de cobertura local (mínimo de 80%).
* **`docker-build-verification`:** Validação pura de compilação de todas as 11 imagens dos componentes + Ingress via Docker Buildx com cache GHA (sem efetuar push para registries).
* **Paridade local:** Desenvolvedores podem executar as mesmas verificações localmente via `scripts/ci-audit-architecture.sh` e `scripts/ci-test-all.sh`.

### 4.4. Testes End-to-End (E2E) e Carga com `k6`
A validação comportamental ponta a ponta e a prova de exclusão mútua sob alta concorrência residem em `tests/e2e-load/` utilizando `k6` (executado portavelmente via container `grafana/k6` ou binário local):
* **`scripts/test-e2e.sh`:** Executa a Saga completa (`e2e-saga.js`) passando por criação de evento, transição `SALES_OPEN`, polling de replicação CDC no ElasticSearch, cancelamento voluntário + re-hold, e checkout com propagação W3C `traceparent`.
* **`scripts/test-load.sh contention`:** Executa o cenário *Thundering Herd* (`load-seat-contention.js`), onde dezenas de VUs disputam o mesmo `SeatId` simultaneamente, garantindo exatamente 1 `201 Created` e `N-1` `409 Conflict` (zero *overselling*).
* **`scripts/test-load.sh search`:** Executa carga sustentada de leitura (`load-catalog-search.js`) com verificação de SLOs de latência p95 e taxa de erro. Veja detalhes em [tests/e2e-load/README.md](file:///home/thallesteodoro/development/ticket-reservation-pdi/tests/e2e-load/README.md).

---

## 5. Diretrizes de Desenvolvimento (Regras de Ouro & Hard Blockers)

1. **Domínio Rico e Invariantes:**
   * Entidades de domínio não podem ser anêmicas. Construtores ou métodos de fábrica estáticos (`Create`) devem validar as regras de negócio essenciais antes da instanciação.
   * Propriedades devem usar `private set` ou `init`. `public set` é proibido sem justificativa documentada.
   * Propriedades de navegação/coleções DEVEM ser expostas como `IReadOnlyCollection<T>` com campo privado de apoio (`private readonly List<T> _items = new();`).
   * Proibido usar Data Annotations de ORM (`[Table]`, `[Key]`) no Domínio. Mapeamentos residem na Infraestrutura via `IEntityTypeConfiguration<T>`.
2. **Proibição de MediatR e AutoMapper:**
   * Qualquer inclusão desses pacotes quebrará a auditoria da solução. Utilize CQRS Lite nativo e Extension Methods de mapeamento.
3. **Endpoints Carter e Envelope `JsonResponse`:**
   * Endpoints HTTP devem herdar de `CarterModule` e expor metadados OpenAPI (`.WithOpenApi()`).
   * 100% das respostas HTTP devem ser envelopadas em `JsonResponse<TData, TError>`. Proibido retornar tipos crus ou `Results.Ok(...)` sem o envelope.
4. **Segurança em Consultas Dapper:**
   * É estritamente proibida concatenação ou interpolação de strings (`$"SELECT ... WHERE id = {id}"`). Todas as consultas devem utilizar parâmetros nomeados tipados (`new { Id = id }`).
5. **Resiliência e Mensageria no Kafka:**
   * **Producers:** Devem operar com `Acks = Acks.All` e `EnableIdempotence = true`.
   * **Consumers (`BackgroundService`):**
     * `EnableAutoCommit = false` e `EnableAutoOffsetStore = false`. O commit do offset DEVE ser efetuado manualmente após o sucesso da transação do negócio.
     * **Inbox Pattern:** Checagem de duplicação por chave única antes de aplicar efeitos colaterais.
     * **Poison Pills & DLQ:** Erros de deserialização/incompatibilidade devem ser roteados para o tópico `.DLQ` com headers diagnósticos (`x-original-topic`, `x-exception-message`, etc.).
     * **Polly:** Aplicar Retry com Exponential Backoff e Circuit Breaker para falhas transientes de infraestrutura.
     * Honrar o `CancellationToken` no loop de consumo para suportar *Graceful Shutdown*.
6. **Qualidade de Testes (Padrão AAA):**
   * Todo Handler gerado deve possuir testes unitários correspondentes em `tests/UnitTests`.
   * Estrutura visual obrigatória com comentários `// Arrange`, `// Act`, `// Assert`.
   * Uso exclusivo de asserções expressivas via `FluentAssertions` (`.Should().Be(...)`).
7. **Formatação Determinística:**
   * O código gerado deve passar com sucesso no comando `dotnet format --verify-no-changes`.
8. **Conformidade Estrita com as Especificações de Banco de Dados:**
   * Toda modelagem de entidade, migration EF Core, query Dapper ou índice DEVE seguir rigorosamente os esquemas, tipos, constraints e tabelas de resiliência (Outbox/Inbox) definidos em `.agents/specification/db/`:
     - `catalog-events.md` (Domínio de Catálogo de Eventos)
     - `reservation-db.md` (Domínio de Reserva e Distributed Lock no Redis)
     - `payment-db.md` (Domínio de Pagamento e Ledger Financeiro)
     - `ticketing-db.md` (Domínio de Ticketing e Alocação Atômica de Assentos)
     - `search-db.md` (Domínio de Busca e ElasticSearch)
   * Nenhuma constraint de unicidade (`UNIQUE`), tipo de dado, chave composta ou política de retenção de Outbox/Inbox pode ser omitida ou alterada sem atualização prévia da respectiva especificação.
