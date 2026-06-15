# Feature — Planejamento de Nova Funcionalidade

Planeje a implementação da seguinte feature seguindo Arquitetura Hexagonal: $ARGUMENTS

Leia o CLAUDE.md e os arquivos existentes antes de responder.

Produza:

## 1. Descrição da Feature
O que faz e por que é necessária.

## 2. Impacto por Camada
Para cada camada afetada, liste o que criar ou modificar:

### Domain
- [ ] Novas entidades / value objects
- [ ] Novos ports (interfaces)
- [ ] Regras de negócio / invariantes

### Application
- [ ] Novos Use Cases (Commands/Queries)
- [ ] DTOs necessários

### Infrastructure
- [ ] Novos adapters
- [ ] Migrations necessárias

### Api
- [ ] Novos endpoints
- [ ] Contratos de request/response
- [ ] Swagger anotado (se endpoints novos forem adicionados, verificar que aparecem em `/swagger`)

### Tests
- [ ] O que testar (unitário e/ou integração)

## 3. Tasks de Implementação
Lista ordenada de tasks com esforço estimado (S/M/L/XL).

## 4. Dependências
Esta feature depende de algo que ainda não existe? Liste.

## 5. Riscos
Quais decisões técnicas podem impactar outras partes do sistema?
