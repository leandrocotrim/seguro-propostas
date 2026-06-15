# PRD — Plataforma de Seguros: Gestão de Propostas e Contratações

**Versão:** 1.0  
**Data:** 2026-06-15  
**Projeto:** Teste Técnico INDT Innovation  

---

## 1. Visão Geral

### Problema que o produto resolve
Corretoras e seguradoras precisam de um processo estruturado para avaliar, aprovar e contratar apólices de seguro. Sem um sistema centralizado, o rastreamento de propostas e a verificação de elegibilidade para contratação são feitos manualmente, gerando erros e retrabalho.

### Objetivo de negócio
Fornecer uma plataforma de back-end que automatize o ciclo de vida de uma proposta de seguro — da criação até a contratação — com controle de status e regras de negócio bem definidas.

### Público-alvo
- **Usuários primários:** Sistemas front-end e integradores (consumidores das APIs REST)
- **Stakeholders:** Corretoras de seguro, equipes de análise de risco e operações

---

## 2. Escopo

### Dentro do escopo
- Criação de proposta de seguro com dados básicos
- Consulta e listagem de propostas existentes
- Transição manual de status da proposta (Em Análise → Aprovada ou Rejeitada)
- Contratação de proposta aprovada, com registro da data de contratação
- Validação de elegibilidade para contratação via consulta ao PropostaService
- Publicação de evento de contratação em tópico Kafka
- Worker para consumo e processamento assíncrono de eventos de contratação
- APIs REST para os serviços de proposta e contratação
- Persistência em banco de dados relacional (PostgreSQL)
- Containerização com Docker

### Fora do escopo
- Autenticação e autorização de usuários (sem JWT/OAuth nesta versão)
- Geração de apólice em PDF ou documento formal (substituído por fake com TODO)
- Cálculo automático de prêmio ou scoring de risco
- Envio real de e-mail/SMS ao segurado (substituído por fake com TODO)
- Portal web ou aplicativo mobile
- Integração real com sistemas externos de seguradoras

---

## 3. Requisitos Funcionais

### 3.1 PropostaService

**RF-001 — Criar proposta de seguro**
> Como integrador, quero submeter uma proposta de seguro para que ela entre no fluxo de análise.

Critérios de aceitação:
- [ ] A proposta é criada com status inicial `EmAnalise`
- [ ] O sistema retorna o ID gerado e os dados da proposta criada
- [ ] Nome do segurado, tipo de seguro e valor são obrigatórios
- [ ] A proposta recebe um `Id` único (UUID)
- [ ] A data de criação é registrada automaticamente

Prioridade: **Must**

---

**RF-002 — Listar propostas**
> Como integrador, quero consultar todas as propostas cadastradas para ter visibilidade do pipeline.

Critérios de aceitação:
- [ ] O endpoint retorna lista de todas as propostas com seus status atuais
- [ ] A resposta inclui: Id, NomeSegurado, TipoSeguro, ValorProposto, Status, DataCriacao
- [ ] Lista vazia retorna array vazio com status 200

Prioridade: **Must**

---

**RF-003 — Consultar proposta por ID**
> Como integrador, quero buscar uma proposta específica para verificar seu estado atual.

Critérios de aceitação:
- [ ] Retorna os dados completos da proposta pelo Id
- [ ] Retorna 404 se a proposta não existir

Prioridade: **Must**

---

**RF-004 — Alterar status da proposta**
> Como analista de risco, quero aprovar ou rejeitar uma proposta para que ela avance no fluxo.

Critérios de aceitação:
- [ ] Aceita transições: `EmAnalise → Aprovada` e `EmAnalise → Rejeitada`
- [ ] Rejeita transições inválidas (ex: `Aprovada → Rejeitada`) com erro 422
- [ ] Retorna a proposta atualizada com o novo status
- [ ] Retorna 404 se a proposta não existir

Prioridade: **Must**

---

### 3.2 ContratacaoService

**RF-005 — Contratar proposta aprovada**
> Como integrador, quero efetivar a contratação de uma proposta aprovada para que o seguro seja ativado.

Critérios de aceitação:
- [ ] Antes de criar a contratação, o serviço consulta o PropostaService para verificar o status
- [ ] A contratação só é criada se o status da proposta for `Aprovada`
- [ ] Retorna 422 se a proposta estiver `EmAnalise` ou `Rejeitada`
- [ ] Retorna 404 se a proposta não existir no PropostaService
- [ ] Armazena: `Id`, `PropostaId`, `DataContratacao`
- [ ] `DataContratacao` é gerada automaticamente no momento da contratação
- [ ] Retorna os dados da contratação criada com status 201
- [ ] Após persistir, publica evento `ContratacaoEfetivadaEvento` no tópico Kafka `contratacoes-efetivadas`

Prioridade: **Must**

---

**RF-006 — Consultar contratação por ID de proposta**
> Como integrador, quero verificar se uma proposta já foi contratada para evitar duplicidade.

Critérios de aceitação:
- [ ] Retorna os dados da contratação vinculada ao PropostaId
- [ ] Retorna 404 se não houver contratação para aquele PropostaId
- [ ] Impede a criação de segunda contratação para a mesma proposta

Prioridade: **Should**

---

### 3.3 ProcessadorContratacao (Worker)

**RF-007 — Processar evento de contratação**
> Como sistema, quero processar assincronamente cada contratação efetivada para disparar as integrações pós-venda.

Critérios de aceitação:
- [ ] O worker consome mensagens do tópico Kafka `contratacoes-efetivadas`
- [ ] Para cada mensagem, grava um `RegistroContratacao` no banco próprio (idempotente: ignora se já existir)
- [ ] Aciona a emissão de apólice (`IApoliceService`) após gravar o registro
- [ ] Aciona a notificação ao segurado (`INotificacaoSeguradoService`) após gravar o registro
- [ ] Faz commit do offset Kafka somente após processamento bem-sucedido
- [ ] Em caso de erro transitório, aguarda antes de tentar novamente (backoff simples)

Prioridade: **Should**

**RF-008 — Integrações pós-venda (fake)**
> Como sistema, quero ter pontos de extensão claros para as integrações reais de emissão de apólice e notificação.

Critérios de aceitação:
- [ ] `IApoliceService.EmitirAsync` — port definido no domínio; adapter fake registra log e lista TODOs de integração real
- [ ] `INotificacaoSeguradoService.NotificarAsync` — port definido no domínio; adapter fake registra log e lista TODOs de integração real
- [ ] Ambos os adapters são substituíveis sem alterar o use case ou o worker

Prioridade: **Could**

---

## 4. Requisitos Não-Funcionais

### Performance
- Endpoints devem responder em até **500ms** em condições normais de carga
- Consultas ao banco devem usar índices nas colunas de busca frequente (`Id`, `Status`)

### Disponibilidade
- Serviços devem expor endpoint `/health` para verificação de saúde
- Banco de dados com volume persistente no Docker Compose

### Segurança
- Validação de entrada em todos os endpoints (campos obrigatórios, tipos, tamanhos)
- Sem exposição de stack trace em respostas de erro em produção
- Variáveis sensíveis (connection strings) via variáveis de ambiente, nunca hard-coded

### Escalabilidade
- Arquitetura stateless — cada instância pode ser escalada horizontalmente sem estado compartilhado em memória
- Comunicação síncrona entre serviços via HTTP REST; comunicação assíncrona via Kafka
- Worker de processamento escalável horizontalmente via consumer groups do Kafka

### Manutenibilidade
- Cobertura de testes unitários para regras de negócio do domínio e use cases
- Migrations versionadas com EF Core (sem DDL manual)

### Documentação de API
- Ambos os serviços expõem Swagger/OpenAPI em `/swagger`, habilitado em todos os ambientes (inclusive Docker/produção)
- Documentação interativa acessível via `http://localhost:8080/swagger` e `http://localhost:8081/swagger` sem configuração adicional

---

## 5. Fluxos Principais

### Fluxo 1: Ciclo de vida completo

```
1. Integrador POST /propostas
   → Proposta criada com status "EmAnalise"
   
2. Analista PATCH /propostas/{id}/status  (body: { "status": "Aprovada" })
   → Proposta atualizada para "Aprovada"
   
3. Integrador POST /contratacoes  (body: { "propostaId": "..." })
   → ContratacaoService consulta GET PropostaService/propostas/{id}
   → Recebe status "Aprovada"
   → Cria Contratacao com DataContratacao = agora
   → Publica ContratacaoEfetivadaEvento no Kafka
   → Retorna contratação criada (201)
   
4. [Assíncrono] ProcessadorWorker consome evento do Kafka
   → Grava RegistroContratacao no banco
   → [FAKE] Emite apólice
   → [FAKE] Notifica segurado
   → Confirma offset no Kafka
```

### Fluxo 2: Tentativa de contratar proposta não aprovada

```
1. Integrador POST /contratacoes  (propostaId com status "EmAnalise")
   → ContratacaoService consulta PropostaService
   → Recebe status "EmAnalise"
   → Retorna 422 Unprocessable Entity
     { "erro": "Proposta não está aprovada. Status atual: EmAnalise" }
```

### Fluxo 3: Tentativa de transição de status inválida

```
1. PATCH /propostas/{id}/status  (proposta já "Aprovada", body: { "status": "Rejeitada" })
   → PropostaService valida transição no domínio
   → Retorna 422 Unprocessable Entity
     { "erro": "Transição de status inválida: Aprovada → Rejeitada" }
```

---

## 6. Modelo de Dados (alto nível)

### Proposta
| Atributo | Tipo | Observação |
|----------|------|------------|
| Id | UUID | Chave primária |
| NomeSegurado | string | Obrigatório, max 200 chars |
| TipoSeguro | string | Ex: Vida, Auto, Residencial |
| ValorProposto | decimal | Valor do prêmio |
| Status | enum | EmAnalise / Aprovada / Rejeitada |
| DataCriacao | datetime | Gerada automaticamente |

### Contratacao
| Atributo | Tipo | Observação |
|----------|------|------------|
| Id | UUID | Chave primária |
| PropostaId | UUID | FK lógica (serviço externo) |
| DataContratacao | datetime | Gerada no momento da contratação |

> `ContratacaoService` não possui FK real para `Proposta` — a consistência é garantida via consulta HTTP em tempo de contratação (eventual consistency aceitável para este escopo).

---

## 7. Integrações

| De | Para | Protocolo | Momento | Tratamento de falha |
|----|------|-----------|---------|---------------------|
| ContratacaoService | PropostaService | HTTP GET `/propostas/{id}` | Antes de criar contratação | 404 se não encontrada; 502 se indisponível |
| ContratacaoService | Kafka | Publish `contratacoes-efetivadas` | Após persistir contratação | Exceção propaga → 500 (contratação já foi gravada) |
| ProcessadorWorker | Kafka | Consume `contratacoes-efetivadas` | Contínuo (BackgroundService) | Backoff + retry; commit após sucesso |
| ProcessadorWorker | IApoliceService (fake) | Interno | Após gravar registro | Log de erro; TODO para integração real |
| ProcessadorWorker | INotificacaoSeguradoService (fake) | Interno | Após gravar registro | Log de erro; TODO para integração real |

---

## 8. Modelo de Dados (alto nível)

### Proposta
| Atributo | Tipo | Observação |
|----------|------|------------|
| Id | UUID | Chave primária |
| NomeSegurado | string | Obrigatório, max 200 chars |
| TipoSeguro | string | Ex: Vida, Auto, Residencial |
| ValorProposto | decimal | Valor do prêmio |
| Status | enum | EmAnalise / Aprovada / Rejeitada |
| DataCriacao | datetime | Gerada automaticamente |

### Contratacao
| Atributo | Tipo | Observação |
|----------|------|------------|
| Id | UUID | Chave primária |
| PropostaId | UUID | FK lógica (serviço externo) — UNIQUE |
| DataContratacao | datetime | Gerada no momento da contratação |

### RegistroContratacao (banco do Worker)
| Atributo | Tipo | Observação |
|----------|------|------------|
| Id | UUID | Chave primária |
| ContratacaoId | UUID | ID da contratação original — UNIQUE (idempotência) |
| PropostaId | UUID | ID da proposta original |
| DataContratacao | datetime | Copiada do evento |
| DataProcessamento | datetime | Momento em que o worker processou |

> `ProcessadorContratacao` tem banco próprio (`db_processador`) — não compartilha schema com os outros serviços.

---

## 9. Métricas de Sucesso

| Métrica | Meta |
|---------|------|
| Todos os endpoints documentados respondem corretamente | 100% |
| Cobertura de testes unitários (domínio + use cases) | ≥ 80% |
| Build e execução via `docker-compose up` sem intervenção manual | Sim |
| Migrations aplicadas automaticamente na inicialização | Sim |
| Transições de status inválidas rejeitadas pelo domínio | 100% |
| Evento publicado no Kafka após cada contratação bem-sucedida | 100% |
| Worker processa mensagens idempotentemente (sem duplicatas no banco) | Sim |

---

## 9. Riscos e Mitigações

| Risco | Probabilidade | Impacto | Mitigação |
|-------|:------------:|:-------:|-----------|
| ContratacaoService não consegue alcançar PropostaService | Média | Alto | Retornar 502 com mensagem clara; configurar retry com Polly (bonus) |
| Proposta contratada duas vezes (duplicate) | Baixa | Alto | Constraint de unicidade em `PropostaId` na tabela Contratacoes |
| Transição de status inválida aceita | Baixa | Alto | Validação na entidade de domínio, nunca na API |
| Migrations não aplicadas na inicialização | Média | Médio | `dbContext.Database.Migrate()` no startup ou entrypoint Docker |
| Variáveis de ambiente não configuradas | Baixa | Alto | Valores padrão para desenvolvimento local no `docker-compose.yml` |

---

## 10. Cronograma Sugerido

| Milestone | Descrição | Estimativa |
|-----------|-----------|:----------:|
| M1 | Setup solução, Docker Compose, CI local | 1 dia |
| M2 | PropostaService completo (domínio + API + testes) | 2 dias |
| M3 | ContratacaoService completo (domínio + API + integração HTTP + testes) | 2 dias |
| M4 | Ajustes finais, README, diagrama de arquitetura | 1 dia |
| **Total** | | **~6 dias** |
