# Visão geral de tecnologias e implementação

Este documento descreve a implementação encontrada no frontend, na API e nos arquivos de banco de dados do Gestão Vital. Os nomes e versões abaixo foram conferidos nos arquivos do projeto. O frontend e a API estão em repositórios Git separados; a pasta `Database/` fica na raiz da cópia de trabalho, fora desses dois repositórios.

## Resumo da arquitetura

```mermaid
flowchart LR
  U[Usuário no navegador] --> FE[Angular 22]
  FE -->|HTTP JSON /api/v1| API[ASP.NET Core .NET 8]
  API --> AUTH[JWT e cookie de refresh]
  API --> EF[Entity Framework Core]
  EF --> DB[(MySQL)]
  API --> ML[ML.NET: SSA, detecção de picos e K-Means]
  SQL[Scripts SQL 00–10] --> DB
```

O Angular apresenta as telas e consome a API REST. A API valida identidade e permissões, aplica regras de estoque e acessa o MySQL pelo Entity Framework Core. Os cálculos de previsão usam os movimentos salvos no banco. Os scripts SQL podem preparar o banco separadamente; em outra opção, as migrations são aplicadas pela API durante a inicialização, depois que o MySQL já está acessível.

## Tecnologias

| Camada | Tecnologias e bibliotecas | Uso no projeto |
| --- | --- | --- |
| Interface | Angular 22, TypeScript 6, RxJS 7 | Aplicação web, componentes, rotas, injeção de dependências e comunicação assíncrona. |
| Interface e estilos | HTML, SCSS, CSS responsivo | Templates Angular, temas, layout, formulários e adaptação a telas menores. |
| Ícones | `@lucide/angular` | Ícones integrados aos componentes da interface. |
| API | ASP.NET Core / .NET 8, C# | API HTTP com controllers, JSON, autenticação, autorização e injeção de dependências. |
| Persistência | Entity Framework Core 8, Pomelo.EntityFrameworkCore.MySql 8 | Mapeamento objeto-relacional, consultas e migrations para MySQL. |
| Banco | MySQL | Catálogo de medicamentos, lotes, movimentações, contas, sessões e chaves de idempotência. |
| Identidade | JWT Bearer, BCrypt.Net-Next | Tokens de acesso e hash de senhas. Refresh tokens aleatórios são armazenados como hash. |
| Análise | ML.NET 3 e ML.NET TimeSeries | Previsão SSA, detecção de picos em séries temporais e agrupamento K-Means. |
| Documentação HTTP | Swagger / OpenAPI (Swashbuckle) | Exploração dos endpoints e do contrato HTTP em desenvolvimento. |
| Ferramentas do frontend | npm, Angular CLI, Prettier, Vitest/jsdom | Dependências, execução, formatação e infraestrutura configurada para testes de interface. |

## Frontend

### Organização

O código Angular fica em `frontend/src/app/`:

- `core/` reúne autenticação, interceptor HTTP, layout, preferências de acessibilidade e contexto de unidade de trabalho.
- `features/inventory/` concentra o domínio e as telas de medicamentos, estoque, movimentações, relatórios e previsões.
- `shared/` contém componentes e utilitários reutilizáveis, como diálogos, skeletons, datas e acessibilidade de modais.
- `app.routes.ts` define as rotas; telas de funcionalidades são carregadas sob demanda (*lazy loading*).

A aplicação usa componentes standalone do Angular e configuração central em `app.config.ts`. Não há uma biblioteca externa de estado global: serviços Angular e signals/computed mantêm e derivam o estado usado pelas telas. RxJS é usado nas integrações assíncronas, inclusive com `HttpClient`.

### Integração HTTP e separação de responsabilidades

O endereço da API é `/api/v1`. O proxy de desenvolvimento do Angular encaminha `/api` para `http://localhost:5000`; fora desse proxy, a API tem seu próprio endereço e origem configurável. Um interceptor acrescenta credenciais de acesso às chamadas que precisam de autenticação e participa do fluxo de renovação da sessão.

Na funcionalidade de estoque, a interface separa modelos de domínio, contratos abstratos de repositório e adaptadores HTTP. `HttpInventoryRepository` traduz os endpoints e DTOs da API para os modelos usados pelas telas. Os formulários enviam uma chave `Idempotency-Key` gerada com `crypto.randomUUID()` nas operações em que a repetição da requisição precisa ser segura.

### Telas e experiência de uso

As rotas cobrem login e ativação de convite, painel, medicamentos, estoque e movimentações, consumo e previsões, relatórios e acesso de usuários. A interface usa formulários Angular, componentes compartilhados e gráficos SVG construídos no próprio projeto. A internacionalização de números e datas registra a localidade `pt-BR`.

As preferências de acessibilidade incluem escala de fonte, contraste, temas, redução de movimento e sublinhado de links. Preferências visuais podem ficar no `localStorage`; o token de acesso é mantido em memória no serviço de autenticação, e o refresh token é transportado por cookie `HttpOnly`.

## API e regras de negócio

### Estrutura

O backend está em `gestaoApi/GestaoVital/` e usa ASP.NET Core com controllers REST. Os principais grupos são:

- `AuthController`: login, sessão, renovação, logout, convite e ativação de conta.
- `MedicinesController`: catálogo de medicamentos.
- `StockController`: lotes, saldo e movimentações de estoque.
- `WorkspaceController`: endpoints de contexto administrativo, usuários e previsão por horizonte.
- `AnalyticsController`: análises de consumo e estoque.
- `HealthController`: verificação de disponibilidade.

`Models/` contém DTOs de entrada e saída; `Entities/` descreve os registros persistidos; `Abstractions/` declara serviços; `Persistence/` contém `HospitalDbContext`, o serviço EF e migrations; `Forecasting/` contém os cálculos analíticos.

### Persistência e schema

`HospitalDbContext` mapeia as entidades para MySQL através do provedor Pomelo. As migrations versionadas em `Persistence/Migrations/` são a fonte de evolução do modelo EF. No início, `Program.cs` executa `Database.MigrateAsync()`. Isso aplica migrations ao banco configurado, mas não instala nem inicia o servidor MySQL.

O schema operacional contém medicamentos, lotes de estoque, movimentações, usuários, sessões de refresh e registros de idempotência, além de `__EFMigrationsHistory`. Chaves estrangeiras e índices dão suporte às relações e consultas. A quantidade de lote usa controle de concorrência otimista para detectar atualizações simultâneas.

Há também scripts manuais na pasta `Database/` da raiz do workspace. A sequência atual é `00`–`10`: `00` recria o banco e apaga seus dados; `01`–`07` criam as tabelas e registram migrations; `08` carrega demonstração; `09` e `10` são opcionais para inserir e validar histórico sintético. A ordem e o alerta destrutivo estão em `Database/README.md`. Os dados dos arquivos `08` e `09` são demonstrativos/sintéticos.

### Autenticação, autorização e segurança de operações

O backend emite JWT de acesso e usa refresh token aleatório em cookie `HttpOnly`, com rotação durante a renovação e hash SHA-256 persistido para validação. As senhas são processadas com BCrypt. Convites têm token armazenado como hash, expiração e ativação explícita da conta.

As políticas de autorização `farmacia` e `gestao` limitam operações por papel. A unidade associada à sessão é usada para restringir consultas e análises. O CORS permite a origem configurada do frontend e credenciais. O middleware de erro registra uma identificação de correlação e devolve uma resposta JSON genérica, sem expor a exceção ao cliente.

Operações idempotentes recebem `Idempotency-Key`; o backend guarda hash da solicitação e resultado. Repetições compatíveis podem retornar o resultado anterior, enquanto a reutilização da chave com conteúdo diferente resulta em conflito. Transações e concorrência de lote protegem alterações de saldo.

## Machine Learning e análises

Os endpoints analíticos ajustam os modelos com movimentações `SAIDA` do MySQL, separadas por medicamento e unidade. Não carregam um modelo previamente treinado e não leem o CSV de exemplo em cada chamada. O documento [Implementação e uso de ML](implementacao-ml.md) detalha critérios, limites e respostas.

- **SSA (Singular Spectrum Analysis):** agrega saídas semanalmente e prevê consumo para os horizontes aceitos. Exige histórico mínimo; valida previsões instáveis e usa média ponderada das semanas recentes como alternativa.
- **Detecção de picos:** `DetectSpikeBySsa` procura aumentos atípicos nas séries semanais.
- **K-Means:** agrupa medicamentos usando média semanal, variação e consumo recente; os perfis são estatísticos, não clínicos.
- **Indicadores de estoque:** combina histórico, previsão, lotes, validade e mínimo cadastrado para exibir médias, risco e saldo projetado.

O CSV em `TrainingData/` e o histórico SQL opcional são sintéticos. O método `EvaluateMae` existe como apoio de avaliação no código, mas não é chamado pelos endpoints atuais. Portanto, a interface não apresenta uma avaliação de acurácia validada como resultado desse método.

## Configuração e execução

### Execução separada

1. Inicie um servidor MySQL e configure a conexão. Para preparar o schema manualmente, siga a ordem de `Database/README.md`; o arquivo `00` é destrutivo.
2. Inicie a API com `./run-backend.sh` no Linux ou abra `GestaoVital.csproj` no Visual Studio e execute o perfil HTTP. O arquivo local opcional `appsettings.Local.json` e variáveis de ambiente podem fornecer conexão e chave JWT. O arquivo local é ignorado pelo Git.
3. Inicie o frontend a partir de `frontend/` com `npm install` e `npm start`. Acesse `http://localhost:4200`.

O launcher `run-local.sh`, na raiz, é outra opção para desenvolvimento Linux: prepara MySQL local na porta `3308` e coordena banco, API e frontend. Para iniciar somente a API, use `run-backend.sh`; esse script pressupõe MySQL ativo. A configuração efetiva deve manter host, porta, banco e credenciais da API alinhados ao MySQL em uso.

### Documentos relacionados

- `Database/README.md` — ordem SQL, carga demonstrativa e alertas.
- [`docs/contrato-api.md`](../../../docs/contrato-api.md) na raiz do workspace — contrato da API mantido no projeto.
- [Implementação e uso de ML](implementacao-ml.md) — detalhes dos modelos e endpoints analíticos.
- `TrainingData/README.md` — origem e limites do CSV sintético.

## Testes e limites observados

O frontend possui testes unitários colocados junto ao código, cobrindo inicialização, autenticação, interceptor, repositórios, páginas e utilitário de datas. A configuração do pacote usa Angular CLI com Vitest/jsdom. O backend não contém um projeto de testes automatizados (`*.Tests` ou equivalente) nesta cópia; as migrations, Swagger e scripts SQL são recursos de implementação e inspeção, não substituem testes automatizados.

O desenvolvimento usa dados demonstrativos e o código aplica migrations e cargas de catálogo/lotes no arranque em ambiente `Development`. Para ambientes com dados reais, a origem e qualidade do histórico, a configuração dos segredos, a implantação das migrations e a validação operacional das previsões precisam ser tratadas de acordo com o ambiente.
