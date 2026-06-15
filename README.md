# Seguro.Propostas — Teste Técnico INDT

Plataforma de seguros com microserviços independentes em **C# .NET 8**, seguindo **Arquitetura Hexagonal (Ports & Adapters)**, DDD e Clean Architecture.

---

## Serviços

| Serviço | Porta | Responsabilidade |
|---------|:-----:|-----------------|
| **PropostaService** | `8080` | Criar, listar e alterar status de propostas de seguro |
| **ContratacaoService** | `8081` | Contratar proposta (somente se `Aprovada`) — publica evento no Kafka |
| **ProcessadorContratacao.Worker** | — | Consome eventos do Kafka e processa contratações (emite apólice + notifica segurado) |
| **Kafka UI** | `8090` | Interface visual para inspecionar tópicos, mensagens e consumer groups do Kafka |

---

## Pré-requisitos

- [Docker](https://www.docker.com/) + Docker Compose
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8) *(apenas para desenvolvimento local)*

---

## Execução com Docker

```bash
# Clonar o repositório
git clone <url-do-repositorio>
cd Seguro.Propostas

# Subir todos os serviços, aguarde todos os serviços estarem prontos
docker compose up --build
```

O Docker Compose irá:
1. Subir três bancos PostgreSQL (propostas, contratacoes, processador)
2. Subir o Kafka (KRaft — sem Zookeeper)
3. Aguardar bancos e Kafka ficarem prontos
4. Subir `proposta-service` (migrations automáticas)
5. Subir `contratacao-service` quando proposta-service e Kafka estiverem saudáveis
6. Subir `processador-worker` quando banco processador e Kafka estiverem prontos
7. Subir `kafka-ui` quando Kafka estiver saudável

**URLs disponíveis:**

| URL | Descrição |
|-----|-----------|
| `http://localhost:8080` | PropostaService |
| `http://localhost:8081` | ContratacaoService |
| `http://localhost:8080/swagger` | Swagger PropostaService |
| `http://localhost:8081/swagger` | Swagger ContratacaoService |
| `http://localhost:8080/health` | Health check PropostaService |
| `http://localhost:8081/health` | Health check ContratacaoService |
| `http://localhost:8090` | Kafka UI — tópicos, mensagens, consumer groups |
| `localhost:9092` | Kafka broker (interno e externo) |

> O Swagger está habilitado em todos os ambientes (inclusive Docker/produção) sem necessidade de configuração adicional.

---

## Execução local (sem Docker)

Requer PostgreSQL local nas portas `5432` / `5433` / `5434` e Kafka em `localhost:9092`.

```bash
# PropostaService
cd src/PropostaService/PropostaService.Api
ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=propostas;Username=postgres;Password=postgres" \
dotnet run

# ContratacaoService (outro terminal)
cd src/ContratacaoService/ContratacaoService.Api
ConnectionStrings__DefaultConnection="Host=localhost;Port=5433;Database=contratacoes;Username=postgres;Password=postgres" \
PropostaService__BaseUrl="http://localhost:8080" \
Kafka__BootstrapServers="localhost:9092" \
Kafka__Topico="contratacoes-efetivadas" \
dotnet run

# ProcessadorContratacao.Worker (outro terminal)
cd src/ProcessadorContratacao/ProcessadorContratacao.Worker
ConnectionStrings__DefaultConnection="Host=localhost;Port=5434;Database=processador;Username=postgres;Password=postgres" \
Kafka__BootstrapServers="localhost:9092" \
Kafka__Topico="contratacoes-efetivadas" \
Kafka__GroupId="processador-contratacoes" \
dotnet run
```

---

## Testes

```bash
dotnet test
```

**23 testes unitários** cobrindo:
- Invariantes de domínio (`Proposta`, `Contratacao`)
- Todos os use cases com repositórios e clientes HTTP mockados (Moq)
- 6 cenários de falha do `ContratarPropostaUseCase` (incluindo verificação de que o publisher é chamado só no caminho feliz)

---

## Exemplos de uso

### Via Swagger (interface interativa)

Após `docker compose up --build`, acesse pelo navegador:

- **PropostaService:** [http://localhost:8080/swagger](http://localhost:8080/swagger)
- **ContratacaoService:** [http://localhost:8081/swagger](http://localhost:8081/swagger)

**Fluxo completo pelo Swagger:**

1. Abra `http://localhost:8080/swagger`
2. Expanda **POST /propostas** → clique em **Try it out**
3. Preencha o body e clique em **Execute**:
   ```json
   {
     "nomeSegurado": "João Silva",
     "tipoSeguro": "Vida",
     "valorProposto": 1500.00
   }
   ```
4. Copie o `id` retornado no campo `"id"` da resposta 201
5. Expanda **PATCH /propostas/{id}/status** → **Try it out**
6. Cole o `id` no campo de path e preencha o body:
   ```json
   { "status": "Aprovada" }
   ```
7. Abra `http://localhost:8081/swagger`
8. Expanda **POST /contratacoes** → **Try it out** → preencha o body:
   ```json
   { "propostaId": "<id-copiado>" }
   ```
9. Execute e verifique a resposta 201 — o evento é publicado no Kafka automaticamente
10. Acesse `http://localhost:8090` (Kafka UI) → **Topics** → `contratacoes-efetivadas` para visualizar a mensagem publicada
11. Nos logs do `processador-worker` você verá a mensagem processada com `[FAKE]` de emissão de apólice e notificação

---

### Via curl (linha de comando)

#### Fluxo completo: criar → aprovar → contratar → processar

```bash
# 1. Criar proposta
curl -s -X POST http://localhost:8080/propostas \
  -H "Content-Type: application/json" \
  -d '{"nomeSegurado":"João Silva","tipoSeguro":"Vida","valorProposto":1500.00}' | jq .

# Guarde o "id" retornado:
# { "id": "3fa85f64-...", "status": "EmAnalise", ... }

# 2. Listar propostas
curl -s http://localhost:8080/propostas | jq .

# 3. Aprovar proposta (substitua {id} pelo id retornado)
curl -s -X PATCH http://localhost:8080/propostas/{id}/status \
  -H "Content-Type: application/json" \
  -d '{"status":"Aprovada"}' | jq .

# 4. Contratar proposta — publica evento no Kafka após persistir
curl -s -X POST http://localhost:8081/contratacoes \
  -H "Content-Type: application/json" \
  -d '{"propostaId":"{id}"}' | jq .
# → processador-worker recebe a mensagem e processa em background

# 5. Consultar contratação por proposta
curl -s http://localhost:8081/contratacoes/proposta/{id} | jq .
```

#### Respostas de erro esperadas

```bash
# Tentar contratar proposta em análise → 422
curl -s -X POST http://localhost:8081/contratacoes \
  -H "Content-Type: application/json" \
  -d '{"propostaId":"{id-em-analise}"}' | jq .
# { "erro": "Proposta não está aprovada. Status atual: EmAnalise" }

# Transição de status inválida (Aprovada → Rejeitada) → 422
curl -s -X PATCH http://localhost:8080/propostas/{id-aprovado}/status \
  -H "Content-Type: application/json" \
  -d '{"status":"Rejeitada"}' | jq .
# { "erro": "Transição de status inválida: Aprovada → Rejeitada" }
```

---

## Diagrama de Arquitetura

```mermaid
graph TB
    Cliente(["Cliente (curl / frontend)"])

    subgraph Docker Compose
        subgraph proposta-service [:8080]
            PA[PropostasController]
            PAP[Application\nUseCases]
            PAD[Domain\nProposta]
            PAI[Infrastructure\nPropostaRepository]
        end

        subgraph contratacao-service [:8081]
            CA[ContratoesController]
            CAP[Application\nUseCases]
            CAD[Domain\nContratacao + Events]
            CAI[Infrastructure\nContratacaoRepository]
            CAH[HttpClient\nIPropostaServiceClient]
            CAK[KafkaEventoPublisher\nIEventoContratacaoPublisher]
        end

        subgraph processador-worker
            PW[ContratacaoConsumerWorker]
            PWP[Application\nProcessarContratacaoUseCase]
            PWD[Domain\nRegistroContratacao]
            PWI[Infrastructure\nRegistroContratacaoRepository]
            PWF[Fakes\nApoliceService\nNotificacaoService]
            PWK[KafkaContratacaoConsumer\nIContratacaoMensagemConsumer]
        end

        KAFKA[[Kafka\ntopic: contratacoes-efetivadas]]
        DB1[(PostgreSQL\npropostas)]
        DB2[(PostgreSQL\ncontratacoes)]
        DB3[(PostgreSQL\nprocessador)]
    end

    Cliente -->|POST /propostas\nGET /propostas\nPATCH /status| PA
    Cliente -->|POST /contratacoes| CA

    PA --> PAP --> PAD
    PAP --> PAI --> DB1

    CA --> CAP --> CAD
    CAP --> CAI --> DB2
    CAP --> CAH -->|GET /propostas/:id| PA
    CAP --> CAK -->|Publish| KAFKA

    KAFKA -->|Consume| PWK --> PW --> PWP --> PWD
    PWP --> PWI --> DB3
    PWP --> PWF
```

---

## Diagrama de Sequência — Contratar Proposta + Kafka

```mermaid
sequenceDiagram
    participant C as Cliente
    participant CS as ContratacaoService
    participant PS as PropostaService
    participant DBC as DB Contratacoes
    participant K as Kafka
    participant W as ProcessadorWorker
    participant DBP as DB Processador

    C->>CS: POST /contratacoes {propostaId}
    CS->>PS: GET /propostas/{propostaId}
    PS-->>CS: 200 {status: "Aprovada"}

    CS->>DBC: SELECT FROM Contratacoes WHERE PropostaId = ?
    DBC-->>CS: null (não existe)

    CS->>DBC: INSERT INTO Contratacoes
    DBC-->>CS: OK

    CS->>K: Publish "contratacoes-efetivadas" {id, propostaId, dataContratacao}
    CS-->>C: 201 {id, propostaId, dataContratacao}

    Note over K,W: Processamento assíncrono
    K-->>W: Consume mensagem
    W->>DBP: INSERT INTO RegistroContratacao
    W->>W: [FAKE] EmitirApolice
    W->>W: [FAKE] NotificarSegurado
    W->>K: Commit offset
```

---

## Estrutura do Projeto

```
Seguro.Propostas/
├── docker-compose.yml
├── global.json                              # SDK fixado em .NET 8
├── Seguro.Propostas.sln
├── docs/
│   ├── prd.md                               # Product Requirements Document
│   ├── sdd.md                               # System Design Document
│   └── tasks.md                             # Backlog de implementação
└── src/
    ├── PropostaService/
    │   ├── PropostaService.Domain/          # Entidades, Enums, Ports, Result
    │   ├── PropostaService.Application/     # Use Cases, DTOs, Commands
    │   ├── PropostaService.Infrastructure/  # EF Core, Repository, Migrations
    │   ├── PropostaService.Api/             # Controllers, Program.cs, Dockerfile
    │   └── PropostaService.Tests/           # 15 testes unitários
    ├── ContratacaoService/
    │   ├── ContratacaoService.Domain/       # + Events/, IEventoContratacaoPublisher
    │   ├── ContratacaoService.Application/  # + ContratarPropostaUseCase publica evento
    │   ├── ContratacaoService.Infrastructure/ # + Messaging/KafkaEventoContratacaoPublisher
    │   ├── ContratacaoService.Api/
    │   └── ContratacaoService.Tests/        # 8 testes unitários
    └── ProcessadorContratacao/
        ├── ProcessadorContratacao.Domain/   # RegistroContratacao, IApoliceService, INotificacaoSeguradoService
        ├── ProcessadorContratacao.Application/ # ProcessarContratacaoUseCase, IContratacaoMensagemConsumer
        ├── ProcessadorContratacao.Infrastructure/ # KafkaConsumer, Repository, Fakes (com TODO)
        └── ProcessadorContratacao.Worker/   # BackgroundService, Program.cs, Dockerfile
```

---

## Decisões Técnicas

| Decisão | Motivo |
|---------|--------|
| **Result pattern** nos use cases | Fluxo de erro explícito sem exceções; controllers finos |
| **Banco separado por serviço** | Isolamento real de microserviços; sem acoplamento de schema |
| **HTTP síncrono** entre serviços | Validação de elegibilidade em tempo real antes de contratar |
| **Kafka para eventos de contratação** | Desacopla o processamento pós-contratação; worker pode falhar e reprocessar |
| **Port `IEventoContratacaoPublisher`** | Domain não conhece Kafka; adapter substituível por outro broker |
| **Port `IContratacaoMensagemConsumer`** | Worker não acopla com Kafka; adapter testável de forma isolada |
| **Fakes com TODO** no processador | Demonstra pontos de extensão reais sem dependências externas (e-mail, apólice) |
| **Kafka KRaft** (sem Zookeeper) | Menos containers, configuração mais simples para ambiente de teste |
| **Migrations automáticas** no startup | Zero configuração manual em `docker compose up` |
| **`UNIQUE` em `PropostaId`** (Contratacoes) | Proteção contra dupla contratação em requisições concorrentes |
| **`UNIQUE` em `ContratacaoId`** (Registros) | Idempotência no worker — reprocessamento seguro de mensagens duplicadas |
| **Transições de status no Domínio** | Invariantes ficam junto da entidade, não na API |
| **Swagger habilitado em todos os ambientes** | Inspeção interativa da API sem rebuild ao mudar `ASPNETCORE_ENVIRONMENT` |
| **Kafka UI (Provectus)** | Interface visual para inspecionar tópicos, mensagens e consumer groups sem CLI |
