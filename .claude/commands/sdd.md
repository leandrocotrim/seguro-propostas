# SDD — System Design Document

Gere um SDD completo em português para: $ARGUMENTS

Use o contexto do CLAUDE.md, arquivos existentes e PRD (se disponível em `docs/prd.md`) para embasar o documento.

Siga esta estrutura:

---

## 1. Objetivo do Documento
Breve descrição do que este SDD cobre.

## 2. Contexto e Motivação
Por que este sistema/componente é necessário? Qual problema técnico resolve?

## 3. Arquitetura Geral
Descreva a arquitetura em alto nível usando texto e diagrama ASCII/Mermaid.

```
[Componente A] → HTTP → [Componente B]
                              ↓
                         [PostgreSQL]
```

## 4. Diagrama de Componentes
Liste todos os serviços/módulos, suas responsabilidades e dependências.

## 5. Modelo de Domínio
Descreva as entidades, value objects, aggregates e enums do domínio.

### Entidades
| Entidade | Atributos | Invariantes |
|----------|-----------|-------------|

### Enums / Value Objects

## 6. Design das APIs

### PropostaService
| Método | Endpoint | Request | Response | Status Codes |
|--------|----------|---------|----------|--------------|

### ContratacaoService
| Método | Endpoint | Request | Response | Status Codes |
|--------|----------|---------|----------|--------------|

## 7. Modelo de Dados (DDL / EF Migrations)
Schema de banco de dados com tipos, constraints e índices.

## 8. Fluxos de Dados
Descreva os fluxos usando sequência numerada. Inclua chamadas HTTP, queries e eventos.

### Fluxo: Criar Proposta
### Fluxo: Contratar Proposta

## 9. Decisões de Design (ADRs simplificados)
| Decisão | Alternativas Consideradas | Motivo da Escolha |
|---------|--------------------------|-------------------|

## 10. Tratamento de Erros
Como cada camada lida com falhas. Result pattern, códigos HTTP, logging.

## 11. Segurança
Autenticação, autorização, validação de inputs.

## 12. Observabilidade
Logs estruturados, health checks, métricas.

## 13. Estratégia de Testes
| Tipo | Ferramentas | O que testar |
|------|-------------|--------------|

## 14. Plano de Deploy
Docker Compose, variáveis de ambiente necessárias, ordem de inicialização.

---

Salve o documento gerado em `docs/sdd.md`.
