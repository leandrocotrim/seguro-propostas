# SDD — System Design Document: Plataforma de Seguros

**Versão:** 2.0  
**Data:** 2026-06-15  
**Referência:** [PRD — Plataforma de Seguros](./prd.md)

---

## 1. Objetivo do Documento

Descrever as decisões de design técnico para os microserviços `PropostaService`, `ContratacaoService` e `ProcessadorContratacao.Worker`, incluindo arquitetura, modelo de domínio, contratos de API, modelo de dados, mensageria e estratégia de testes.

---

## 2. Contexto e Motivação

O sistema implementa o ciclo de vida de uma proposta de seguro: criação, análise, contratação e processamento pós-venda. A contratação é síncrona (HTTP REST) e aciona eventos assíncronos via Kafka para desacoplar o processamento pós-venda (emissão de apólice, notificação ao segurado). A arquitetura hexagonal garante que as regras de negócio não vazem para camadas de infraestrutura e que qualquer adapter (Kafka, e-mail, PDF) seja substituível.

---

## 3. Arquitetura Geral

```
┌──────────────────────────────────────────────────────────────────────────────────┐
│                                  Docker Compose                                  │
│                                                                                  │
│  ┌─────────────────┐    HTTP     ┌──────────────────┐    Publish                │
│  │ PropostaService │◄───────────►│ContratacaoService│──────────────────┐        │
│  │    :8080        │GET /propostas│    :8081         │                  ▼        │
│  └────────┬────────┘             └────────┬─────────┘           ┌────────────┐  │
│           │ EF Core                       │ EF Core             │   Kafka    │  │
│           ▼                               ▼                     │   :9092    │  │
│  ┌──────────────────┐        ┌─────────────────────┐            └─────┬──────┘  │
│  │   db_propostas   │        │   db_contratacoes   │                  │ Consume  │
│  └──────────────────┘        └─────────────────────┘                  ▼        │
│                                                              ┌───────────────┐  │
│                                                              │  Processador  │  │
│                                                              │   Worker      │  │
│                                                              └───────┬───────┘  │
│                                                                      │ EF Core  │
│                                                                      ▼          │
│                                                              ┌───────────────┐  │
│                                                              │ db_processador│  │
│                                                              └───────────────┘  │
└──────────────────────────────────────────────────────────────────────────────────┘
```

> Cada serviço possui seu próprio banco de dados isolado — sem banco compartilhado.

---

## 4. Diagrama de Componentes

### PropostaService

```
[API Layer]
  PropostasController
        │ chama
        ▼
[Application Layer]
  CriarPropostaUseCase
  ListarPropostasUseCase
  ObterPropostaPorIdUseCase
  AlterarStatusPropostaUseCase
        │ usa port
        ▼
[Domain Layer]
  Proposta (Entidade)
  StatusProposta (Enum)
  IPropostaRepository (Port de saída)
        │ implementado por
        ▼
[Infrastructure Layer]
  PropostaRepository (EF Core)
  PropostaDbContext
  PropostaConfiguration (Fluent API)
```

### ContratacaoService

```
[API Layer]
  ContratoesController
        │ chama
        ▼
[Application Layer]
  ContratarPropostaUseCase
  ObterContratacaoPorPropostaUseCase
        │ usa ports
        ▼
[Domain Layer]
  Contratacao (Entidade)
  ContratacaoEfetivadaEvento (Event record)
  IContratacaoRepository (Port de saída)
  IPropostaServiceClient (Port de saída)
  IEventoContratacaoPublisher (Port de saída → Kafka)
        │ implementado por
        ▼
[Infrastructure Layer]
  ContratacaoRepository (EF Core)
  PropostaServiceHttpClient (HttpClient tipado)
  KafkaEventoContratacaoPublisher (Confluent.Kafka producer)
  ContratacaoDbContext
```

### ProcessadorContratacao.Worker

```
[Worker Layer]  ← adapter primário (driving)
  ContratacaoConsumerWorker (BackgroundService)
        │ usa port
        ▼
[Application Layer]
  IContratacaoMensagemConsumer (Port primário)
  ProcessarContratacaoUseCase
        │ usa ports
        ▼
[Domain Layer]
  RegistroContratacao (Entidade)
  IRegistroContratacaoRepository (Port de saída)
  IApoliceService (Port de saída)
  INotificacaoSeguradoService (Port de saída)
        │ implementado por
        ▼
[Infrastructure Layer]
  KafkaContratacaoConsumer   → adapter de IContratacaoMensagemConsumer
  RegistroContratacaoRepository → adapter de IRegistroContratacaoRepository
  ApoliceServiceFake         → adapter fake de IApoliceService
  NotificacaoSeguradoServiceFake → adapter fake de INotificacaoSeguradoService
  ProcessadorDbContext (EF Core)
```

---

## 5. Modelo de Domínio

### PropostaService

#### Entidade: `Proposta`

```csharp
public class Proposta
{
    public Guid Id { get; private set; }
    public string NomeSegurado { get; private set; }
    public string TipoSeguro { get; private set; }
    public decimal ValorProposto { get; private set; }
    public StatusProposta Status { get; private set; }
    public DateTime DataCriacao { get; private set; }

    // Construtor de criação — nasce sempre EmAnalise
    public Proposta(string nomeSegurado, string tipoSeguro, decimal valorProposto) { ... }

    // Transição de status com invariante de negócio
    public Result AlterarStatus(StatusProposta novoStatus) { ... }
}
```

**Invariantes:**
- `Status` nasce como `EmAnalise`
- Única transição válida a partir de `EmAnalise`: → `Aprovada` ou → `Rejeitada`
- `Aprovada` e `Rejeitada` são estados finais (sem transição saindo deles)

#### Enum: `StatusProposta`

```csharp
public enum StatusProposta
{
    EmAnalise = 1,
    Aprovada  = 2,
    Rejeitada = 3
}
```

#### Port: `IPropostaRepository`

```csharp
public interface IPropostaRepository
{
    Task<Proposta?> ObterPorIdAsync(Guid id);
    Task<IEnumerable<Proposta>> ListarAsync();
    Task AdicionarAsync(Proposta proposta);
    Task AtualizarAsync(Proposta proposta);
}
```

---

### ContratacaoService

#### Entidade: `Contratacao`

```csharp
public class Contratacao
{
    public Guid Id { get; private set; }
    public Guid PropostaId { get; private set; }
    public DateTime DataContratacao { get; private set; }

    public Contratacao(Guid propostaId)
    {
        Id = Guid.NewGuid();
        PropostaId = propostaId;
        DataContratacao = DateTime.UtcNow;
    }
}
```

#### Port: `IContratacaoRepository`

```csharp
public interface IContratacaoRepository
{
    Task<Contratacao?> ObterPorPropostaIdAsync(Guid propostaId);
    Task AdicionarAsync(Contratacao contratacao);
}
```

#### Port: `IPropostaServiceClient`

```csharp
public interface IPropostaServiceClient
{
    Task<PropostaDto?> ObterPropostaPorIdAsync(Guid propostaId);
}

public record PropostaDto(Guid Id, string Status);
```

#### Event: `ContratacaoEfetivadaEvento`

```csharp
public record ContratacaoEfetivadaEvento(Guid Id, Guid PropostaId, DateTime DataContratacao);
```

#### Port: `IEventoContratacaoPublisher`

```csharp
public interface IEventoContratacaoPublisher
{
    Task PublicarAsync(ContratacaoEfetivadaEvento evento);
}
```

> **Adapter:** `KafkaEventoContratacaoPublisher` implementa este port usando `Confluent.Kafka`. O domain não conhece Kafka.

---

### ProcessadorContratacao.Worker

#### Entidade: `RegistroContratacao`

```csharp
public class RegistroContratacao
{
    public Guid Id { get; private set; }
    public Guid ContratacaoId { get; private set; }  // UNIQUE — garante idempotência
    public Guid PropostaId { get; private set; }
    public DateTime DataContratacao { get; private set; }
    public DateTime DataProcessamento { get; private set; }
}
```

#### Port: `IRegistroContratacaoRepository`

```csharp
public interface IRegistroContratacaoRepository
{
    Task AdicionarAsync(RegistroContratacao registro);
    Task<bool> ExisteAsync(Guid contratacaoId);
}
```

#### Ports de saída (fakes):

```csharp
public interface IApoliceService
{
    Task EmitirAsync(Guid contratacaoId, Guid propostaId);
}

public interface INotificacaoSeguradoService
{
    Task NotificarAsync(Guid propostaId, DateTime dataContratacao);
}
```

#### Port primário (driving): `IContratacaoMensagemConsumer`

```csharp
// Definido na camada Application — abstrai o transporte de mensagens
public interface IContratacaoMensagemConsumer : IDisposable
{
    ContratacaoMensagemDto? Consumir(CancellationToken cancellationToken);
    void Confirmar();  // commit do offset
}
```

> **Adapter:** `KafkaContratacaoConsumer` implementa este port. O `ContratacaoConsumerWorker` depende apenas da interface.

---

## 6. Design das APIs

### PropostaService — Base URL: `http://localhost:8080`

| Método | Endpoint | Request Body | Response Body | Status Codes |
|--------|----------|-------------|---------------|:------------:|
| POST | `/propostas` | `CriarPropostaRequest` | `PropostaResponse` | 201, 400 |
| GET | `/propostas` | — | `PropostaResponse[]` | 200 |
| GET | `/propostas/{id}` | — | `PropostaResponse` | 200, 404 |
| PATCH | `/propostas/{id}/status` | `AlterarStatusRequest` | `PropostaResponse` | 200, 404, 422 |

#### Contratos

```json
// POST /propostas — Request
{
  "nomeSegurado": "João da Silva",
  "tipoSeguro": "Vida",
  "valorProposto": 1500.00
}

// POST /propostas — Response 201
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "nomeSegurado": "João da Silva",
  "tipoSeguro": "Vida",
  "valorProposto": 1500.00,
  "status": "EmAnalise",
  "dataCriacao": "2026-06-15T10:00:00Z"
}

// PATCH /propostas/{id}/status — Request
{
  "status": "Aprovada"
}

// Erro 422 — Transição inválida
{
  "erro": "Transição de status inválida: Aprovada → Rejeitada"
}
```

---

### ContratacaoService — Base URL: `http://localhost:8081`

| Método | Endpoint | Request Body | Response Body | Status Codes |
|--------|----------|-------------|---------------|:------------:|
| POST | `/contratacoes` | `ContratarPropostaRequest` | `ContratacaoResponse` | 201, 404, 422, 502 |
| GET | `/contratacoes/proposta/{propostaId}` | — | `ContratacaoResponse` | 200, 404 |

#### Contratos

```json
// POST /contratacoes — Request
{
  "propostaId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}

// POST /contratacoes — Response 201
{
  "id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "propostaId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "dataContratacao": "2026-06-15T10:05:00Z"
}

// Erro 422 — Proposta não aprovada
{
  "erro": "Proposta não está aprovada. Status atual: EmAnalise"
}

// Erro 502 — PropostaService indisponível
{
  "erro": "Não foi possível verificar o status da proposta. Tente novamente."
}
```

---

## 7. Modelo de Dados

### PropostaService — tabela `Propostas`

```sql
CREATE TABLE "Propostas" (
    "Id"            UUID            NOT NULL PRIMARY KEY,
    "NomeSegurado"  VARCHAR(200)    NOT NULL,
    "TipoSeguro"    VARCHAR(100)    NOT NULL,
    "ValorProposto" DECIMAL(18,2)   NOT NULL,
    "Status"        INTEGER         NOT NULL DEFAULT 1,
    "DataCriacao"   TIMESTAMPTZ     NOT NULL DEFAULT NOW()
);

CREATE INDEX IX_Propostas_Status ON "Propostas" ("Status");
```

### ContratacaoService — tabela `Contratacoes`

```sql
CREATE TABLE "Contratacoes" (
    "Id"               UUID         NOT NULL PRIMARY KEY,
    "PropostaId"       UUID         NOT NULL UNIQUE,
    "DataContratacao"  TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

CREATE UNIQUE INDEX IX_Contratacoes_PropostaId ON "Contratacoes" ("PropostaId");
```

> `UNIQUE` em `PropostaId` garante que uma proposta não seja contratada duas vezes, mesmo com requisições concorrentes.

### ProcessadorContratacao — tabela `RegistroContratacao`

```sql
CREATE TABLE "RegistroContratacao" (
    "Id"                UUID         NOT NULL PRIMARY KEY,
    "ContratacaoId"     UUID         NOT NULL UNIQUE,
    "PropostaId"        UUID         NOT NULL,
    "DataContratacao"   TIMESTAMPTZ  NOT NULL,
    "DataProcessamento" TIMESTAMPTZ  NOT NULL
);

CREATE UNIQUE INDEX IX_RegistroContratacao_ContratacaoId ON "RegistroContratacao" ("ContratacaoId");
```

> `UNIQUE` em `ContratacaoId` garante idempotência no worker — reprocessar a mesma mensagem Kafka não gera duplicata.

---

## 8. Fluxos de Dados

### Fluxo: Criar Proposta

```
Cliente → POST /propostas
  → PropostasController recebe CriarPropostaRequest
  → Chama CriarPropostaUseCase.ExecutarAsync(command)
  → Use case instancia new Proposta(nome, tipo, valor)
  → Chama IPropostaRepository.AdicionarAsync(proposta)
  → PropostaRepository persiste via EF Core
  → Retorna PropostaResponse com status 201
```

### Fluxo: Alterar Status

```
Cliente → PATCH /propostas/{id}/status
  → AlterarStatusPropostaUseCase.ExecutarAsync(id, novoStatus)
  → IPropostaRepository.ObterPorIdAsync(id) → retorna Proposta ou null
  → Se null: retorna Result.Falha("Proposta não encontrada") → 404
  → proposta.AlterarStatus(novoStatus)
    → Se transição inválida: retorna Result.Falha(...) → 422
    → Se válida: atualiza Status internamente
  → IPropostaRepository.AtualizarAsync(proposta)
  → Retorna PropostaResponse atualizada com status 200
```

### Fluxo: Contratar Proposta + Publicar Evento

```
Cliente → POST /contratacoes
  → ContratoesController recebe ContratarPropostaRequest
  → ContratarPropostaUseCase.ExecutarAsync(propostaId)
  
  → IPropostaServiceClient.ObterPropostaPorIdAsync(propostaId)
    → PropostaServiceHttpClient: GET http://proposta-service/propostas/{id}
    → Se HTTP 404: retorna Result.Falha("Proposta não encontrada") → 404
    → Se falha de rede: retorna Result.Falha("Serviço indisponível") → 502
    → Se HTTP 200: retorna PropostaDto com Status
  
  → Se PropostaDto.Status != "Aprovada":
    → retorna Result.Falha("Proposta não está aprovada. Status atual: {status}") → 422
  
  → IContratacaoRepository.ObterPorPropostaIdAsync(propostaId)
    → Se já existe: retorna Result.Falha("Proposta já foi contratada") → 422
  
  → new Contratacao(propostaId)
  → IContratacaoRepository.AdicionarAsync(contratacao)
  
  → IEventoContratacaoPublisher.PublicarAsync(ContratacaoEfetivadaEvento)
    → KafkaEventoContratacaoPublisher: Produce → tópico "contratacoes-efetivadas"
  
  → Retorna ContratacaoResponse com status 201
```

### Fluxo: Processar Evento (Worker)

```
[BackgroundService] ContratacaoConsumerWorker.ExecuteAsync()
  → IContratacaoMensagemConsumer.Consumir(cancellationToken)
    → KafkaContratacaoConsumer: _consumer.Consume() → bloqueia até receber mensagem
    → Deserializa JSON → ContratacaoMensagemDto
  
  → ProcessarContratacaoUseCase.ExecutarAsync(mensagem)
    → IRegistroContratacaoRepository.ExisteAsync(mensagem.Id)
      → Se já existe: loga "duplicata ignorada" e retorna (idempotência)
    → new RegistroContratacao(mensagem.Id, mensagem.PropostaId, mensagem.DataContratacao)
    → IRegistroContratacaoRepository.AdicionarAsync(registro) → persiste no DB
    → IApoliceService.EmitirAsync(...)     → [FAKE] loga + TODO
    → INotificacaoSeguradoService.NotificarAsync(...) → [FAKE] loga + TODO
  
  → IContratacaoMensagemConsumer.Confirmar()
    → KafkaContratacaoConsumer: _consumer.Commit(offset)
```

---

## 9. Mensageria — Kafka

### Configuração

```yaml
# docker-compose.yml
kafka:
  image: apache/kafka:latest
  environment:
    KAFKA_PROCESS_ROLES: broker,controller         # KRaft (sem Zookeeper)
    KAFKA_LISTENERS: PLAINTEXT://:9092,CONTROLLER://:9093
    KAFKA_ADVERTISED_LISTENERS: PLAINTEXT://kafka:9092
    KAFKA_CONTROLLER_LISTENER_NAMES: CONTROLLER
    KAFKA_CONTROLLER_QUORUM_VOTERS: 1@kafka:9093
    KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR: 1
    CLUSTER_ID: MkU3OEVBNTcwNTJENDM2Qk

kafka-ui:
  image: provectuslabs/kafka-ui:latest
  ports:
    - "8090:8080"
  environment:
    KAFKA_CLUSTERS_0_NAME: local
    KAFKA_CLUSTERS_0_BOOTSTRAPSERVERS: kafka:9092
  depends_on:
    kafka:
      condition: service_healthy
```

### Kafka UI

Interface web disponível em `http://localhost:8090` após `docker compose up`. Permite:
- Visualizar e pesquisar mensagens no tópico `contratacoes-efetivadas`
- Monitorar o consumer group `processador-contratacoes` e seu lag de offset
- Inspecionar configurações do broker e listar todos os tópicos

### Tópico

| Tópico | Producer | Consumer | Formato |
|--------|----------|----------|---------|
| `contratacoes-efetivadas` | ContratacaoService | ProcessadorWorker | JSON |

### Mensagem

```json
{
  "id": "7c9e6679-...",
  "propostaId": "3fa85f64-...",
  "dataContratacao": "2026-06-15T10:05:00Z"
}
```

### Garantias

| Propriedade | Valor | Justificativa |
|-------------|-------|---------------|
| `EnableAutoCommit` | `false` | Commit manual após processamento bem-sucedido |
| `AutoOffsetReset` | `Earliest` | Reprocessa mensagens perdidas após reinício |
| UNIQUE em `ContratacaoId` | Sim | Garante idempotência se a mesma mensagem chegar duas vezes |

---

## 10. Decisões de Design (ADRs simplificados)

| Decisão | Alternativas Consideradas | Motivo da Escolha |
|---------|--------------------------|-------------------|
| **Result pattern** nos use cases | Exceções de domínio | Evita try/catch no controller; torna o fluxo explícito e testável |
| **Banco separado por serviço** | Banco compartilhado | Isolamento real de microserviços; sem acoplamento de schema |
| **HTTP síncrono** para validação | Mensageria pura | Resposta imediata ao cliente sobre elegibilidade da proposta |
| **Kafka para pós-venda** | HTTP síncrono, RabbitMQ | Desacopla processamento pesado; worker pode falhar e reprocessar |
| **KRaft** (sem Zookeeper) | Kafka + Zookeeper | Menos containers, setup mais simples para ambiente de teste |
| **Port `IEventoContratacaoPublisher`** | Confluent.Kafka direto no use case | Domain não conhece Kafka; adapter substituível |
| **Port `IContratacaoMensagemConsumer`** | Kafka direto no worker | Worker testável sem Kafka; adapter substituível |
| **Fakes com TODO** | Mocks ou stubs de teste | Demonstra pontos de extensão reais; fácil de substituir por implementação real |
| **PostgreSQL** como banco | SQL Server, SQLite | Gratuito, robusto, suporte nativo a UUID, fácil no Docker |
| **EF Core Migrations** | Scripts SQL manuais | Versionamento integrado ao código; apply automático no startup |
| **Validação no Domínio** | Validação no Controller | Invariantes de negócio ficam junto da entidade; controllers ficam finos |
| **HttpClient tipado** | `IHttpClientFactory` direto | Encapsula a dependência HTTP atrás de um port; substituível em testes |

---

## 10. Tratamento de Erros

### Result Pattern

```csharp
public class Result<T>
{
    public bool Sucesso { get; }
    public T? Valor { get; }
    public string? Erro { get; }

    public static Result<T> Ok(T valor) => new(true, valor, null);
    public static Result<T> Falha(string erro) => new(false, default, erro);
}
```

### Mapeamento de erros para HTTP

| Tipo de falha | HTTP Status |
|---------------|:-----------:|
| Entidade não encontrada | 404 |
| Transição/regra de negócio inválida | 422 |
| Validação de request (FluentValidation) | 400 |
| Serviço externo indisponível | 502 |
| Erro inesperado | 500 |

### Logging
- Usar `ILogger<T>` injetado nos use cases
- Log de erro com contexto: `propostaId`, `statusAtual`, mensagem de falha
- Sem stack trace exposto nas respostas de API em ambiente de produção

---

## 11. Segurança

- **Validação de entrada:** FluentValidation nos commands da Application layer
- **Sem autenticação** nesta versão (fora do escopo do teste)
- **Connection strings** via variáveis de ambiente (`ConnectionStrings__DefaultConnection`)
- **URL do PropostaService** via configuração (`PropostaService__BaseUrl`) — sem hard-code
- **HTTPS** não obrigatório no escopo Docker local

---

## 12. Observabilidade

### Health Checks

```csharp
// Registro no DI — verifica conectividade com PostgreSQL
builder.Services.AddHealthChecks()
    .AddNpgSql(connectionString);

// Expõe endpoint /health
app.MapHealthChecks("/health");
```

- Usado pelo Docker Compose como critério de `condition: service_healthy`
- Verificação de conectividade real com o banco (`AddNpgSql`)

### Swagger / OpenAPI

```csharp
// Program.cs — ambos os serviços
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Habilitado incondicionalmente (não restrito ao ambiente Development)
app.UseSwagger();
app.UseSwaggerUI();
```

**Decisão:** Swagger habilitado em todos os ambientes para facilitar inspeção em ambiente Docker sem rebuild com variável de ambiente diferente.

| Serviço | URL Swagger |
|---------|------------|
| PropostaService | `http://localhost:8080/swagger` |
| ContratacaoService | `http://localhost:8081/swagger` |

### Logs

- Logs estruturados com `Microsoft.Extensions.Logging` (padrão ASP.NET Core)
- JSON em produção via configuração do host
- Contexto recomendado nos use cases: `propostaId`, `statusAtual`, mensagem de falha

---

## 13. Estratégia de Testes

| Tipo | Ferramentas | O que testar |
|------|-------------|--------------|
| **Unitário — Domínio** | xUnit | Invariantes de `Proposta`, transições de status válidas e inválidas |
| **Unitário — Use Cases** | xUnit + Moq | Cada use case com repositório e clients mockados |
| **Integração (bonus)** | xUnit + Testcontainers | Endpoints HTTP com banco real em container efêmero |

### Casos de teste prioritários

```
Proposta
  ✓ Deve criar com status EmAnalise
  ✓ Deve transitar de EmAnalise para Aprovada
  ✓ Deve transitar de EmAnalise para Rejeitada
  ✗ Não deve transitar de Aprovada para Rejeitada
  ✗ Não deve transitar de Rejeitada para Aprovada

CriarPropostaUseCase
  ✓ Deve persistir proposta e retornar dados
  ✗ Deve falhar se nome vazio

AlterarStatusPropostaUseCase
  ✓ Deve atualizar status válido
  ✗ Deve retornar falha se proposta não encontrada
  ✗ Deve retornar falha se transição inválida

ContratarPropostaUseCase
  ✓ Deve criar contratação quando proposta Aprovada
  ✗ Deve retornar falha quando status EmAnalise
  ✗ Deve retornar falha quando status Rejeitada
  ✗ Deve retornar falha quando PropostaService retorna 404
  ✗ Deve retornar falha quando proposta já contratada
  ✗ Deve retornar falha quando PropostaService indisponível
```

---

## 14. Plano de Deploy

### Variáveis de Ambiente

**PropostaService:**
```env
ConnectionStrings__DefaultConnection=Host=db_propostas;Database=propostas;Username=postgres;Password=postgres
ASPNETCORE_URLS=http://+:8080
```

**ContratacaoService:**
```env
ConnectionStrings__DefaultConnection=Host=db_contratacoes;Database=contratacoes;Username=postgres;Password=postgres
PropostaService__BaseUrl=http://proposta-service:8080
ASPNETCORE_URLS=http://+:8081
```

### Ordem de inicialização no Docker Compose

```
1. db_propostas, db_contratacoes, db_processador (PostgreSQL, em paralelo)
2. kafka (KRaft, aguarda healthcheck)
3. proposta-service (depends_on: db_propostas healthy)
4. contratacao-service (depends_on: db_contratacoes healthy + proposta-service healthy + kafka healthy)
5. processador-worker (depends_on: db_processador healthy + kafka healthy)
6. kafka-ui (depends_on: kafka healthy)
```

### Migrations no startup

```csharp
// Program.cs — aplicar migrations automaticamente
using var scope = app.Services.CreateScope();
var db = scope.ServiceProvider.GetRequiredService<PropostaDbContext>();
db.Database.Migrate();
```

### Estrutura de Projetos

```
Seguro.Propostas/
├── docker-compose.yml
├── src/
│   ├── PropostaService/
│   │   ├── PropostaService.Domain/
│   │   ├── PropostaService.Application/
│   │   ├── PropostaService.Infrastructure/
│   │   ├── PropostaService.Api/
│   │   │   └── Dockerfile
│   │   └── PropostaService.Tests/
│   └── ContratacaoService/
│       ├── ContratacaoService.Domain/
│       ├── ContratacaoService.Application/
│       ├── ContratacaoService.Infrastructure/
│       ├── ContratacaoService.Api/
│       │   └── Dockerfile
│       └── ContratacaoService.Tests/
└── docs/
    ├── prd.md
    └── sdd.md
```
