# Seguro.Propostas — CLAUDE.md

## Contexto do Projeto

Teste técnico INDT Innovation — plataforma de seguros com dois microserviços em C# .NET 8, seguindo Arquitetura Hexagonal (Ports & Adapters), DDD e Clean Architecture.

## Serviços

### PropostaService
- Criar proposta de seguro
- Listar propostas
- Alterar status da proposta: `EmAnalise` → `Aprovada` | `Rejeitada`
- API REST

### ContratacaoService
- Contratar proposta (somente se status = `Aprovada`)
- Armazenar: ID da proposta + data de contratação
- Comunicar com PropostaService via HTTP REST para verificar status
- API REST

## Stack Técnica

| Item | Escolha |
|------|---------|
| Linguagem | C# .NET 8 |
| Banco de dados | PostgreSQL |
| ORM | Entity Framework Core |
| Comunicação entre serviços | HTTP REST (HttpClient tipado) |
| Containerização | Docker + Docker Compose |
| Testes | xUnit + Moq |
| Migrations | EF Core Migrations |

## Arquitetura Hexagonal por Serviço

```
src/
  PropostaService/
    PropostaService.Domain/          # Entidades, Value Objects, Enums, Ports (interfaces)
    PropostaService.Application/     # Use Cases, Commands, Queries, DTOs
    PropostaService.Infrastructure/  # Adapters: EF Core, PostgreSQL
    PropostaService.Api/             # Adapter primário: Controllers REST
    PropostaService.Tests/           # Testes unitários

  ContratacaoService/
    ContratacaoService.Domain/
    ContratacaoService.Application/
    ContratacaoService.Infrastructure/
    ContratacaoService.Api/
    ContratacaoService.Tests/
```

### Camadas e Responsabilidades

- **Domain**: Entidades puras, regras de negócio, interfaces de repositório (ports de saída), interfaces de serviço externo (ports de saída)
- **Application**: Orquestra casos de uso, não conhece infraestrutura
- **Infrastructure**: Implementa os ports — repositórios EF Core, clientes HTTP
- **Api**: Controllers, middlewares, DI, startup

## Regras de Negócio Críticas

1. `Proposta` nasce com status `EmAnalise`
2. Transição de status: apenas `EmAnalise → Aprovada` ou `EmAnalise → Rejeitada`
3. `Contratacao` só é criada se `Proposta.Status == Aprovada`
4. `ContratacaoService` consulta `PropostaService` antes de contratar (HTTP GET)

## Convenções de Código

- Sem comentários óbvios; apenas comentários para invariantes não-óbvias
- Nomes em português para domínio (Proposta, Contratacao, StatusProposta)
- Nomes em inglês para infraestrutura e padrões técnicos
- Records para DTOs imutáveis
- Result pattern para casos de uso (evitar exceções para fluxo de negócio)
- Respostas em português no código e na API

## Comandos Úteis

```bash
# Subir toda a infraestrutura
docker-compose up -d

# Rodar testes
dotnet test

# Adicionar migration (PropostaService)
dotnet ef migrations add <Nome> --project src/PropostaService/PropostaService.Infrastructure --startup-project src/PropostaService/PropostaService.Api

# Adicionar migration (ContratacaoService)
dotnet ef migrations add <Nome> --project src/ContratacaoService/ContratacaoService.Infrastructure --startup-project src/ContratacaoService/ContratacaoService.Api
```

## Entregáveis (checklist)

- [ ] Repositório GitHub com README
- [ ] Dockerfile por serviço
- [ ] docker-compose.yml
- [ ] Migrations versionadas
- [ ] Testes unitários (xUnit + Moq)
- [ ] Diagrama de arquitetura (bonus)
- [ ] Mensageria (bonus)

## Skills Customizados Disponíveis

| Comando | Descrição |
|---------|-----------|
| `/project:prd` | Gera Product Requirements Document |
| `/project:sdd` | Gera System Design Document |
| `/project:tasks` | Gera lista de tasks de implementação |
| `/project:feature` | Planeja uma nova feature seguindo a arquitetura hexagonal |
