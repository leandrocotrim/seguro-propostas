# PRD — Product Requirements Document

Gere um PRD completo em português para: $ARGUMENTS

Use o contexto do CLAUDE.md e os arquivos existentes no projeto para embasar o documento.

Siga esta estrutura:

---

## 1. Visão Geral
- Problema que o produto resolve
- Objetivo de negócio
- Público-alvo

## 2. Escopo
- O que está **dentro** do escopo
- O que está **fora** do escopo

## 3. Requisitos Funcionais
Liste como histórias de usuário no formato:
> Como [ator], quero [ação] para que [benefício].

Para cada história, inclua:
- Critérios de aceitação (lista de condições verificáveis)
- Prioridade: Must / Should / Could

## 4. Requisitos Não-Funcionais
- Performance (SLAs, tempo de resposta esperado)
- Disponibilidade
- Segurança
- Escalabilidade

## 5. Fluxos Principais
Descreva os fluxos críticos em forma de passos numerados. Inclua fluxos alternativos e de erro.

## 6. Modelo de Dados (alto nível)
Liste entidades, atributos principais e relacionamentos sem detalhar SQL.

## 7. Integrações
Serviços externos ou internos com os quais este módulo se comunica.

## 8. Métricas de Sucesso
Como saberemos que o produto está funcionando bem?

## 9. Riscos e Mitigações
| Risco | Probabilidade | Impacto | Mitigação |
|-------|--------------|---------|-----------|

## 10. Cronograma Sugerido
Milestones de alto nível com estimativas em dias.

---

Salve o documento gerado em `docs/prd.md`.
