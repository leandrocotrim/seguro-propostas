# Tasks — Gerador de Backlog de Implementação

Gere um backlog detalhado de tasks de implementação em português para: $ARGUMENTS

Use o CLAUDE.md, PRD (`docs/prd.md`) e SDD (`docs/sdd.md`) como base. Leia os arquivos existentes para evitar gerar tasks já implementadas.

Siga este formato para cada task:

---

## Backlog de Implementação

### Legenda de Prioridade
- 🔴 **P0** — Bloqueante (outros dependem disso)
- 🟠 **P1** — Crítico (core do produto)
- 🟡 **P2** — Importante (completa a entrega)
- 🟢 **P3** — Bonus / melhorias

### Legenda de Esforço
- **S** — < 1h
- **M** — 1–3h
- **L** — 3–6h
- **XL** — > 6h

---

## Fase 1: Setup e Infraestrutura

| # | Task | Prioridade | Esforço | Descrição |
|---|------|-----------|---------|-----------|
| T01 | Criar estrutura de solução .NET | 🔴 P0 | M | `dotnet new sln`, projetos de domínio, aplicação, infra e API para ambos os serviços |
| T02 | Configurar Docker Compose | 🔴 P0 | M | PostgreSQL + dois serviços .NET com redes e volumes |
| T03 | Configurar EF Core + Connection strings | 🔴 P0 | S | DbContext, configurações via appsettings |

## Fase 2: PropostaService — Domínio

| # | Task | Prioridade | Esforço | Descrição |
|---|------|-----------|---------|-----------|
| T04 | Entidade Proposta + enum StatusProposta | 🔴 P0 | S | Invariantes no construtor, transições de status |
| T05 | Port: IPropostaRepository | 🔴 P0 | S | Interface de repositório no domínio |

## Fase 3: PropostaService — Application

| # | Task | Prioridade | Esforço | Descrição |
|---|------|-----------|---------|-----------|
| T06 | Use Case: CriarProposta | 🟠 P1 | M | Command + Handler, retorna Result<> |
| T07 | Use Case: ListarPropostas | 🟠 P1 | S | Query + Handler |
| T08 | Use Case: AlterarStatusProposta | 🟠 P1 | M | Validação de transição de estado |

## Fase 4: PropostaService — Infraestrutura e API

| # | Task | Prioridade | Esforço | Descrição |
|---|------|-----------|---------|-----------|
| T09 | Adapter: PropostaRepository (EF Core) | 🟠 P1 | M | Implementa IPropostaRepository |
| T10 | Migration inicial | 🟠 P1 | S | Tabela Propostas |
| T11 | PropostasController | 🟠 P1 | M | POST /propostas, GET /propostas, PATCH /propostas/{id}/status |
| T11a | Swagger/OpenAPI — PropostaService | 🟡 P2 | S | `AddSwaggerGen` + `UseSwagger` + `UseSwaggerUI` habilitado em todos os ambientes |

## Fase 5: ContratacaoService — Domínio e Application

| # | Task | Prioridade | Esforço | Descrição |
|---|------|-----------|---------|-----------|
| T12 | Entidade Contratacao | 🟠 P1 | S | PropostaId, DataContratacao, invariantes |
| T13 | Port: IContratacaoRepository | 🟠 P1 | S | Interface de repositório |
| T14 | Port: IPropostaServiceClient | 🟠 P1 | S | Interface para consultar PropostaService via HTTP |
| T15 | Use Case: ContratarProposta | 🟠 P1 | L | Consulta status via port HTTP, valida Aprovada, persiste |

## Fase 6: ContratacaoService — Infraestrutura e API

| # | Task | Prioridade | Esforço | Descrição |
|---|------|-----------|---------|-----------|
| T16 | Adapter: PropostaServiceHttpClient | 🟠 P1 | M | Implementa IPropostaServiceClient com HttpClient tipado |
| T17 | Adapter: ContratacaoRepository (EF Core) | 🟠 P1 | M | Implementa IContratacaoRepository |
| T18 | Migration inicial ContratacaoService | 🟠 P1 | S | Tabela Contratacoes |
| T19 | ContratoesController | 🟠 P1 | M | POST /contratacoes |
| T19a | Swagger/OpenAPI — ContratacaoService | 🟡 P2 | S | `AddSwaggerGen` + `UseSwagger` + `UseSwaggerUI` habilitado em todos os ambientes |

## Fase 7: Testes

| # | Task | Prioridade | Esforço | Descrição |
|---|------|-----------|---------|-----------|
| T20 | Testes: Entidade Proposta | 🟡 P2 | M | Transições de status, invariantes |
| T21 | Testes: CriarProposta Use Case | 🟡 P2 | M | Mockar repositório com Moq |
| T22 | Testes: AlterarStatusProposta | 🟡 P2 | M | Casos de sucesso e erro |
| T23 | Testes: ContratarProposta | 🟡 P2 | L | Mockar IPropostaServiceClient |

## Fase 8: Bonus

| # | Task | Prioridade | Esforço | Descrição |
|---|------|-----------|---------|-----------|
| T24 | Diagrama de arquitetura (Mermaid no README) | 🟢 P3 | S | Fluxo entre serviços e banco |
| T25 | Mensageria com RabbitMQ (bonus) | 🟢 P3 | XL | Evento PropostaAprovada via fila |
| T26 | Health checks | 🟢 P3 | S | /health em ambos os serviços |

---

Salve o backlog gerado em `docs/tasks.md`.
