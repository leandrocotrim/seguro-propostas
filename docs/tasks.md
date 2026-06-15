# Backlog de Implementação — Plataforma de Seguros INDT

**Versão:** 1.0  
**Data:** 2026-06-15  
**Referências:** [PRD](./prd.md) | [SDD](./sdd.md)

---

## Legenda

**Prioridade**
- 🔴 **P0** — Bloqueante (outros dependem disso)
- 🟠 **P1** — Crítico (core do produto)
- 🟡 **P2** — Importante (completa a entrega)
- 🟢 **P3** — Bonus / melhorias

**Esforço**
- **S** < 1h | **M** 1–3h | **L** 3–6h | **XL** > 6h

---

## Fase 1 — Setup e Infraestrutura

| # | Task | Prior. | Esf. | Descrição detalhada |
|---|------|:------:|:----:|---------------------|
| T01 | Criar estrutura da solução .NET | 🔴 P0 | M | `dotnet new sln -n Seguro.Propostas`. Criar os 10 projetos (`classlib` para Domain/Application/Infrastructure, `webapi` para Api, `xunit` para Tests) de ambos os serviços. Adicionar referências entre projetos conforme dependências da arquitetura hexagonal. |
| T02 | Configurar `docker-compose.yml` | 🔴 P0 | M | Dois serviços .NET (proposta-service :8080, contratacao-service :8081), dois PostgreSQL (db_propostas :5432, db_contratacoes :5433). Redes internas, volumes nomeados, `healthcheck` com `pg_isready`, `depends_on` com `condition: service_healthy`. |
| T03 | Configurar EF Core nos projetos de Infrastructure | 🔴 P0 | S | Instalar `Microsoft.EntityFrameworkCore`, `Npgsql.EntityFrameworkCore.PostgreSQL` e `Microsoft.EntityFrameworkCore.Design`. Criar `DbContext` base em cada serviço com leitura de connection string via `IConfiguration`. |
| T04 | Configurar `Result<T>` compartilhado | 🔴 P0 | S | Criar `Result<T>` com métodos estáticos `Ok(T valor)` e `Falha(string erro)`. Colocar em `PropostaService.Domain` e `ContratacaoService.Domain` respectivamente (sem projeto compartilhado — serviços são independentes). |
| T05 | Criar `Dockerfile` para cada serviço | 🟡 P2 | S | Multi-stage build: `sdk:8.0` para build, `aspnet:8.0` para runtime. `ENTRYPOINT ["dotnet", "*.Api.dll"]`. |

---

## Fase 2 — PropostaService: Domínio

| # | Task | Prior. | Esf. | Descrição detalhada |
|---|------|:------:|:----:|---------------------|
| T06 | Enum `StatusProposta` | 🔴 P0 | S | `EmAnalise = 1, Aprovada = 2, Rejeitada = 3` em `PropostaService.Domain/Enums/`. |
| T07 | Entidade `Proposta` | 🔴 P0 | M | Propriedades privadas de set. Construtor valida nome não vazio e valor > 0. Método `AlterarStatus(StatusProposta novo)` retorna `Result` — permite só `EmAnalise → Aprovada` e `EmAnalise → Rejeitada`; estados finais não têm saída. `Id = Guid.NewGuid()`, `DataCriacao = DateTime.UtcNow` no construtor. |
| T08 | Interface `IPropostaRepository` | 🔴 P0 | S | Em `PropostaService.Domain/Ports/`: `ObterPorIdAsync(Guid)`, `ListarAsync()`, `AdicionarAsync(Proposta)`, `AtualizarAsync(Proposta)`. Todos retornam `Task` ou `Task<T?>`. |

---

## Fase 3 — PropostaService: Application

| # | Task | Prior. | Esf. | Descrição detalhada |
|---|------|:------:|:----:|---------------------|
| T09 | DTOs de entrada e saída | 🟠 P1 | S | `CriarPropostaCommand(string NomeSegurado, string TipoSeguro, decimal ValorProposto)`, `AlterarStatusCommand(Guid Id, StatusProposta NovoStatus)`, `PropostaDto(Guid Id, string NomeSegurado, string TipoSeguro, decimal ValorProposto, string Status, DateTime DataCriacao)`. Usar `record`. |
| T10 | Use Case: `CriarPropostaUseCase` | 🟠 P1 | M | Recebe `CriarPropostaCommand`, instancia `Proposta`, chama `IPropostaRepository.AdicionarAsync`, retorna `Result<PropostaDto>`. Validar campos obrigatórios antes de criar a entidade. |
| T11 | Use Case: `ListarPropostasUseCase` | 🟠 P1 | S | Chama `IPropostaRepository.ListarAsync()`, mapeia para `IEnumerable<PropostaDto>`, retorna `Result<IEnumerable<PropostaDto>>`. |
| T12 | Use Case: `ObterPropostaPorIdUseCase` | 🟠 P1 | S | Chama `IPropostaRepository.ObterPorIdAsync(id)`, retorna `Result.Falha("Proposta não encontrada")` se null, senão mapeia para `PropostaDto`. |
| T13 | Use Case: `AlterarStatusPropostaUseCase` | 🟠 P1 | M | Busca proposta pelo id (404 se não encontrada), chama `proposta.AlterarStatus(novoStatus)`, propaga `Result.Falha` se transição inválida (422), chama `AtualizarAsync`, retorna `PropostaDto` atualizada. |

---

## Fase 4 — PropostaService: Infrastructure

| # | Task | Prior. | Esf. | Descrição detalhada |
|---|------|:------:|:----:|---------------------|
| T14 | `PropostaDbContext` e configuração Fluent API | 🟠 P1 | M | `DbSet<Proposta>`. `PropostaConfiguration : IEntityTypeConfiguration<Proposta>` — mapear coluna `Status` como `int`, `NomeSegurado` max 200, `ValorProposto` como `decimal(18,2)`, index em `Status`. |
| T15 | `PropostaRepository` (adapter EF Core) | 🟠 P1 | M | Implementa `IPropostaRepository`. Métodos com `async/await`. `AtualizarAsync` usa `_context.Update(proposta)`. |
| T16 | Migration inicial — tabela `Propostas` | 🟠 P1 | S | `dotnet ef migrations add CriarTabelaPropostas`. Verificar DDL gerado (UUID como PK, colunas corretas, índice em Status). |

---

## Fase 5 — PropostaService: API

| # | Task | Prior. | Esf. | Descrição detalhada |
|---|------|:------:|:----:|---------------------|
| T17 | Configurar DI em `Program.cs` | 🟠 P1 | M | Registrar `PropostaDbContext` com Npgsql, `PropostaRepository` como `IPropostaRepository` (Scoped), todos os use cases (Scoped). Adicionar `AddHealthChecks().AddNpgsql(...)`. Aplicar `db.Database.Migrate()` no startup. Swagger em Development. |
| T18 | `PropostasController` | 🟠 P1 | M | `[ApiController] [Route("propostas")]`. Métodos: `POST /` → 201 ou 400; `GET /` → 200; `GET /{id}` → 200 ou 404; `PATCH /{id}/status` → 200, 404 ou 422. Mapear `Result.Falha` para `ProblemDetails` com status correto. |
| T19 | `AlterarStatusRequest` e validação de entrada | 🟡 P2 | S | Record com `string Status`. Validar que o valor é um `StatusProposta` válido antes de passar ao use case (400 se inválido). |

---

## Fase 6 — ContratacaoService: Domínio

| # | Task | Prior. | Esf. | Descrição detalhada |
|---|------|:------:|:----:|---------------------|
| T20 | Entidade `Contratacao` | 🟠 P1 | S | `Id = Guid.NewGuid()`, `PropostaId`, `DataContratacao = DateTime.UtcNow` no construtor. Propriedades com set privado. |
| T21 | Interface `IContratacaoRepository` | 🟠 P1 | S | `ObterPorPropostaIdAsync(Guid propostaId)` → `Task<Contratacao?>`, `AdicionarAsync(Contratacao)` → `Task`. |
| T22 | Interface `IPropostaServiceClient` | 🔴 P0 | S | Port de saída em `ContratacaoService.Domain/Ports/`: `ObterPropostaPorIdAsync(Guid propostaId)` → `Task<PropostaExternaDto?>`. `PropostaExternaDto(Guid Id, string Status)` como record no domínio. |

---

## Fase 7 — ContratacaoService: Application

| # | Task | Prior. | Esf. | Descrição detalhada |
|---|------|:------:|:----:|---------------------|
| T23 | DTOs de entrada e saída | 🟠 P1 | S | `ContratarPropostaCommand(Guid PropostaId)`, `ContratacaoDto(Guid Id, Guid PropostaId, DateTime DataContratacao)`. Usar `record`. |
| T24 | Use Case: `ContratarPropostaUseCase` | 🟠 P1 | L | 1) Chama `IPropostaServiceClient.ObterPropostaPorIdAsync` — se null → `Result.Falha("Proposta não encontrada")` (404); se exceção HTTP → `Result.Falha("Serviço indisponível")` (502). 2) Verifica `dto.Status == "Aprovada"` — senão → `Result.Falha($"Proposta não está aprovada. Status atual: {dto.Status}")` (422). 3) Verifica duplicidade via `IContratacaoRepository.ObterPorPropostaIdAsync` — se existe → `Result.Falha("Proposta já foi contratada")` (422). 4) Cria `Contratacao`, persiste, retorna `ContratacaoDto`. |
| T25 | Use Case: `ObterContratacaoPorPropostaUseCase` | 🟡 P2 | S | Busca por `PropostaId`, retorna 404 se não encontrada. |

---

## Fase 8 — ContratacaoService: Infrastructure

| # | Task | Prior. | Esf. | Descrição detalhada |
|---|------|:------:|:----:|---------------------|
| T26 | `ContratacaoDbContext` e Fluent API | 🟠 P1 | M | `DbSet<Contratacao>`. `ContratacaoConfiguration`: PK UUID, `PropostaId` com `HasIndex(...).IsUnique()`, `DataContratacao` como `timestamptz`. |
| T27 | `ContratacaoRepository` (adapter EF Core) | 🟠 P1 | M | Implementa `IContratacaoRepository`. `ObterPorPropostaIdAsync` usa `FirstOrDefaultAsync(c => c.PropostaId == propostaId)`. |
| T28 | `PropostaServiceHttpClient` (adapter HTTP) | 🟠 P1 | M | Implementa `IPropostaServiceClient`. Usa `HttpClient` tipado injetado. GET `{baseUrl}/propostas/{id}`. Retorna null em 404, propaga `HttpRequestException` em falhas de rede (o use case captura e converte em 502). |
| T29 | Migration inicial — tabela `Contratacoes` | 🟠 P1 | S | `dotnet ef migrations add CriarTabelaContratacoes`. Verificar unique index em `PropostaId`. |

---

## Fase 9 — ContratacaoService: API

| # | Task | Prior. | Esf. | Descrição detalhada |
|---|------|:------:|:----:|---------------------|
| T30 | Configurar DI em `Program.cs` | 🟠 P1 | M | Registrar `ContratacaoDbContext`, `ContratacaoRepository`, `PropostaServiceHttpClient` (como `IPropostaServiceClient` via `AddHttpClient<>()`), use cases. Configurar `PropostaService:BaseUrl` via `IConfiguration`. Aplicar migrations no startup. Swagger em Development. |
| T31 | `ContratoesController` | 🟠 P1 | M | `POST /contratacoes` → 201, 404, 422 ou 502. `GET /contratacoes/proposta/{propostaId}` → 200 ou 404. Mapear tipos de falha para status HTTP corretos via helper ou middleware. |

---

## Fase 10 — Testes Unitários

| # | Task | Prior. | Esf. | Cenários |
|---|------|:------:|:----:|----------|
| T32 | Testes — Entidade `Proposta` | 🟡 P2 | M | ✓ Criada com `EmAnalise`; ✓ `EmAnalise→Aprovada`; ✓ `EmAnalise→Rejeitada`; ✗ `Aprovada→Rejeitada`; ✗ `Rejeitada→Aprovada`; ✗ `Aprovada→EmAnalise`; ✗ nome vazio lança exceção; ✗ valor negativo lança exceção |
| T33 | Testes — `CriarPropostaUseCase` | 🟡 P2 | M | ✓ Persiste e retorna `PropostaDto`; ✗ falha se nome vazio; mock de `IPropostaRepository` com Moq |
| T34 | Testes — `AlterarStatusPropostaUseCase` | 🟡 P2 | M | ✓ Atualiza status válido; ✗ retorna falha (404) se proposta não encontrada; ✗ retorna falha (422) se transição inválida |
| T35 | Testes — `ContratarPropostaUseCase` | 🟡 P2 | L | ✓ Cria contratação quando `Aprovada`; ✗ falha (422) se `EmAnalise`; ✗ falha (422) se `Rejeitada`; ✗ falha (404) se PropostaService retorna null; ✗ falha (502) se PropostaService lança `HttpRequestException`; ✗ falha (422) se proposta já contratada; mock de `IPropostaServiceClient` e `IContratacaoRepository` |
| T36 | Testes — `Entidade Contratacao` | 🟡 P2 | S | ✓ `DataContratacao` preenchida no construtor; ✓ `Id` gerado como UUID não nulo |

---

## Fase 11 — Entregáveis Finais

| # | Task | Prior. | Esf. | Descrição detalhada |
|---|------|:------:|:----:|---------------------|
| T37 | `README.md` com instruções de build e execução | 🟡 P2 | M | Pré-requisitos (Docker, .NET 8 SDK), `docker-compose up --build`, URLs dos serviços, exemplos de requisição com `curl`, como rodar os testes. |
| T38 | Diagrama de arquitetura em Mermaid | 🟢 P3 | S | Diagrama de sequência para o fluxo de contratação (o mais complexo) + diagrama de componentes. Embutir no README. |
| T39 | `git init` + `.gitignore` + primeiro commit | 🟡 P2 | S | `.gitignore` para .NET (bin, obj, *.user, appsettings.Development.json). Commit inicial com estrutura e documentação. |

---

## Fase 12 — Mensageria Kafka (ContratacaoService)

| # | Task | Prior. | Esf. | Descrição detalhada |
|---|------|:------:|:----:|---------------------|
| T40 | Event record `ContratacaoEfetivadaEvento` | 🟡 P2 | S | `record ContratacaoEfetivadaEvento(Guid Id, Guid PropostaId, DateTime DataContratacao)` em `ContratacaoService.Domain/Events/`. |
| T41 | Port `IEventoContratacaoPublisher` | 🟡 P2 | S | Interface em `ContratacaoService.Domain/Ports/` com `Task PublicarAsync(ContratacaoEfetivadaEvento evento)`. |
| T42 | Adapter `KafkaEventoContratacaoPublisher` | 🟡 P2 | M | Implementa `IEventoContratacaoPublisher` usando `Confluent.Kafka`. Lê `Kafka:BootstrapServers` e `Kafka:Topico` da configuração. Serializa para JSON. Implementa `IDisposable` com `Flush`. |
| T43 | Integrar publisher no `ContratarPropostaUseCase` | 🟡 P2 | S | Injetar `IEventoContratacaoPublisher` no use case. Chamar `PublicarAsync` após `AdicionarAsync`. Atualizar testes para incluir mock do publisher. |
| T44 | Registrar publisher no DI e configurar appsettings | 🟡 P2 | S | `AddSingleton<IEventoContratacaoPublisher, KafkaEventoContratacaoPublisher>()` em `Program.cs`. Adicionar seção `Kafka` no `appsettings.json` e variáveis no `docker-compose.yml`. |

---

## Fase 13 — ProcessadorContratacao.Worker

| # | Task | Prior. | Esf. | Descrição detalhada |
|---|------|:------:|:----:|---------------------|
| T45 | Criar estrutura do projeto Worker (4 camadas) | 🟡 P2 | M | Criar `ProcessadorContratacao.Domain`, `Application`, `Infrastructure`, `Worker`. Adicionar referências entre projetos. Registrar na solução `.sln`. |
| T46 | Domain: entidade `RegistroContratacao` e ports | 🟡 P2 | M | `RegistroContratacao` com `ContratacaoId`, `PropostaId`, `DataContratacao`, `DataProcessamento`. Ports de saída: `IRegistroContratacaoRepository`, `IApoliceService`, `INotificacaoSeguradoService`. |
| T47 | Application: DTOs, port `IContratacaoMensagemConsumer` e use case | 🟡 P2 | M | `ContratacaoMensagemDto(Guid Id, Guid PropostaId, DateTime DataContratacao)`. `IContratacaoMensagemConsumer` com `Consumir()` e `Confirmar()`. `ProcessarContratacaoUseCase`: verifica idempotência, persiste, chama fakes. |
| T48 | Infrastructure: adapter Kafka consumer | 🟡 P2 | M | `KafkaContratacaoConsumer` implementa `IContratacaoMensagemConsumer`. `ConsumerConfig` com `EnableAutoCommit=false` e `AutoOffsetReset=Earliest`. `Commit` manual em `Confirmar()`. |
| T49 | Infrastructure: `RegistroContratacaoRepository` e DbContext | 🟡 P2 | M | `ProcessadorDbContext` com `DbSet<RegistroContratacao>`. `RegistroContratacaoConfiguration` com UNIQUE em `ContratacaoId`. `IDesignTimeDbContextFactory`. Migration `CriarTabelaRegistroContratacao`. |
| T50 | Infrastructure: fakes com TODO | 🟡 P2 | S | `ApoliceServiceFake` implementa `IApoliceService` — loga + TODOs (PDF, API seguradora). `NotificacaoSeguradoServiceFake` implementa `INotificacaoSeguradoService` — loga + TODOs (SendGrid, Twilio). |
| T51 | Worker: `ContratacaoConsumerWorker` e `Program.cs` | 🟡 P2 | M | `BackgroundService` que consome via `IContratacaoMensagemConsumer`, cria scope para `ProcessarContratacaoUseCase`, faz commit após sucesso, aguarda 5s em caso de erro. `Program.cs` com DI, migrations no startup. |
| T52 | Dockerfile e docker-compose para o Worker | 🟡 P2 | S | Dockerfile multi-stage com `runtime:8.0` (sem aspnet — sem HTTP). Serviço `processador-worker` no compose com `depends_on: db_processador (healthy) + kafka (healthy)`. |

---

## Fase 14 — Bonus

| # | Task | Prior. | Esf. | Descrição detalhada |
|---|------|:------:|:----:|---------------------|
| T53 | Retry com Polly no `PropostaServiceHttpClient` | 🟢 P3 | S | Adicionar `AddPolicyHandler(Policy.WaitAndRetryAsync(...))` no registro do `HttpClient`. 3 tentativas com backoff exponencial. |
| T54 | Testes de integração com Testcontainers | 🟢 P3 | XL | Subir PostgreSQL e Kafka reais em containers efêmeros. Testar endpoints HTTP de ponta a ponta com `WebApplicationFactory`. |
| T55 | Outbox Pattern para garantia de entrega no Kafka | 🟢 P3 | XL | Gravar evento em tabela `OutboxEvents` na mesma transação que persiste a contratação. Background job publica e marca como enviado. Garante atomicidade entre persistência e publicação. |
| T56 | Kafka UI (`provectuslabs/kafka-ui`) | 🟢 P3 | S | Adicionar serviço `kafka-ui` no `docker-compose.yml` na porta `8090`. Configurar `KAFKA_CLUSTERS_0_BOOTSTRAPSERVERS=kafka:9092`. `depends_on: kafka: service_healthy`. Sem rebuild necessário — apenas `docker compose up -d kafka-ui`. Permite inspecionar tópicos, mensagens e consumer group `processador-contratacoes` via browser. |

---

## Resumo por Fase

| Fase | Tasks | Prioridade dominante | Esforço estimado | Status |
|------|:-----:|----------------------|:----------------:|:------:|
| 1 — Setup e Infra | T01–T05 | P0 / P2 | ~6h | ✅ |
| 2 — Proposta: Domínio | T06–T08 | P0 | ~3h | ✅ |
| 3 — Proposta: Application | T09–T13 | P1 | ~5h | ✅ |
| 4 — Proposta: Infrastructure | T14–T16 | P1 | ~4h | ✅ |
| 5 — Proposta: API | T17–T19 | P1 / P2 | ~4h | ✅ |
| 6 — Contratacao: Domínio | T20–T22 | P0 / P1 | ~2h | ✅ |
| 7 — Contratacao: Application | T23–T25 | P1 / P2 | ~5h | ✅ |
| 8 — Contratacao: Infrastructure | T26–T29 | P1 | ~5h | ✅ |
| 9 — Contratacao: API | T30–T31 | P1 | ~3h | ✅ |
| 10 — Testes Unitários | T32–T36 | P2 | ~7h | ✅ |
| 11 — Entregáveis Finais | T37–T39 | P2 | ~3h | ✅ |
| 12 — Kafka: ContratacaoService | T40–T44 | P2 | ~4h | ✅ |
| 13 — ProcessadorContratacao Worker | T45–T52 | P2 | ~8h | ✅ |
| 14 — Bonus | T53–T56 | P3 | ~15h | ✅ T56 |
| **Total implementado** | **53 tasks** | | **~59h (~8 dias)** | |
| **Total com bonus** | **56 tasks** | | **~74h (~10 dias)** | |

---

## Ordem de implementação recomendada

```
T01 → T02 → T03 → T04    (setup base)
→ T06 → T07 → T08        (domínio Proposta)
→ T09 → T10 → T11 → T12 → T13  (application Proposta)
→ T14 → T15 → T16        (infra Proposta)
→ T17 → T18 → T19        (API Proposta)
→ T32 → T33 → T34        (testes Proposta)
→ T20 → T21 → T22        (domínio Contratacao)
→ T23 → T24 → T25        (application Contratacao)
→ T26 → T27 → T28 → T29 (infra Contratacao)
→ T30 → T31              (API Contratacao)
→ T35 → T36              (testes Contratacao)
→ T05 → T37 → T38 → T39 (Dockerfiles, README, git)
→ T40 → T41 → T42 → T43 → T44  (Kafka: publisher no ContratacaoService)
→ T45 → T46 → T47        (Worker: Domain + Application)
→ T48 → T49 → T50        (Worker: Infrastructure)
→ T51 → T52              (Worker: entry point + Docker)
→ T43 (atualizar testes do ContratarPropostaUseCase com mock do publisher)
→ T53 → T54 → T55        (bonus)
```
