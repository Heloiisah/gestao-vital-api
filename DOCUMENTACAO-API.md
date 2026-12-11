# Documentação técnica da API Gestão Vital

Este documento descreve a estrutura e o comportamento implementados no backend. A API usa JSON e tem prefixo `/api/v1`, exceto pelo health check em `/health`. Exemplos usam dados fictícios. Campos JSON seguem os nomes definidos nos DTOs e nas respostas atuais.

## 1. Estrutura do projeto

```text
GestaoVital.csproj
Program.cs                         Inicialização, DI, middleware, banco e seed local
Abstractions/IInventoryService.cs  Contrato da aplicação para catálogo
Controllers/
  AnalyticsController.cs           Análises de consumo e risco do estoque
  AuthController.cs                Login, renovação, logout e ativação de convite
  HealthController.cs              Verificação de disponibilidade
  MedicinesController.cs           Consulta e cadastro de medicamentos
  StockController.cs               Lotes, recebimentos e movimentações
  WorkspaceController.cs           Dashboard, alertas, usuários e previsão
Entities/Entities.cs               Entidades persistidas pelo EF Core
Models/Requests.cs                 DTOs das requisições HTTP
Persistence/
  HospitalDbContext.cs             Mapeamento EF Core para MySQL
  EfInventoryService.cs            Implementação de IInventoryService
  DesignTimeFactory.cs             Criação do contexto para ferramentas EF
  Migrations/                      Histórico versionado do esquema
Forecasting/SsaConsumptionForecaster.cs  Previsão de consumo com ML.NET SSA
Forecasting/InventoryAnalyticsService.cs Médias, anomalias, vencimento e perfis ML
TrainingData/                      Série semanal sintética para avaliação
Database/                          Scripts, diagramas e snapshot local do banco
scripts/                           SQL auxiliar para desenvolvimento local
Properties/launchSettings.json     Perfis locais de execução do .NET
appsettings*.json                  Configuração padrão e de desenvolvimento
```

O fluxo comum é Controller → serviço/DbContext → MySQL. `IInventoryService` abstrai operações do catálogo. O restante dos controllers consulta ou altera `HospitalDbContext` diretamente.

## 2. Tecnologias e ferramentas

- C# e .NET 8, com ASP.NET Core Web API.
- Entity Framework Core 8 para persistência e migrations.
- MySQL 8, com o provedor `Pomelo.EntityFrameworkCore.MySql`.
- JWT Bearer para tokens de acesso e cookies HttpOnly para renovação de sessão.
- BCrypt.Net-Next para hash e verificação de senhas.
- ML.NET TimeSeries, método SSA (Singular Spectrum Analysis), para previsão semanal de consumo.
- Swashbuckle/Swagger para explorar a API no ambiente `Development`.
- `Microsoft.ML.TimeSeries` depende de `Microsoft.ML.Mkl.Redist` para SSA. No Windows x64, o pacote redistributable fornece as DLLs nativas. No Linux x64, `MKL.NET.linux-x64` é referenciado condicionalmente para fornecer o runtime `libiomp5.so` exigido pelo SSA; o launcher usa `dotnet run --runtime linux-x64`.
- Migrations EF Core e scripts SQL em `scripts/` para evolução e preparação de banco.
- `CancellationToken` nas consultas do catálogo para permitir cancelamento de operações HTTP.

Pacotes e versões estão declarados em `GestaoVital.csproj`.

## 3. Convenções HTTP e respostas

- Base: `http://localhost:5080/api/v1` no ambiente local. Em implantação, use HTTPS.
- Corpo e respostas de domínio: JSON. Datas de validade são `YYYY-MM-DD`; timestamps são UTC/ISO 8601.
- Requisições protegidas enviam `Authorization: Bearer <accessToken>`.
- Escritas idempotentes de estoque enviam `Idempotency-Key: <chave única>`.
- Sucesso usa códigos HTTP convencionais: `200`, `201` ou `204`, dependendo da operação.
- Falhas de validação simples podem responder `400` vazio; autenticação inválida responde `401`; recurso inexistente responde `404`; conflitos de negócio/idempotência respondem `409`.
- Exceções não tratadas passam pelo middleware global e respondem `500` neste formato:

```json
{
  "erro": {
    "codigo": "ERRO_INTERNO",
    "mensagem": "Falha ao processar solicitação.",
    "correlacaoId": "0H..."
  }
}
```

O formato de erro ainda não é uniforme em todas as ações: algumas respostas incluem objeto `erro`, outras são `BadRequest()`, `NotFound()` ou `Conflict()` sem corpo. Os exemplos abaixo documentam a implementação atual.

## 4. Autenticação e permissões

Rotas de medicamentos, estoque, dashboard, alertas, usuários, previsões exigem autenticação, exceto as operações de sessão descritas como públicas.

O token de acesso é JWT assinado com `Jwt:Key`, expira em 15 minutos e contém identificador, e-mail, papel e unidade do usuário. A resposta de login devolve `accessToken`; o token de renovação é armazenado em cookie `gestaovital_refresh`, HttpOnly, com prazo de 14 dias. O cookie é `Secure` fora do ambiente Development e tem `SameSite=Lax`.

Papéis:

- `farmacia`: pode consultar dados e executar cadastro/recebimento/movimentação.
- `gestao`: também satisfaz a política de farmácia e pode administrar usuários.

As políticas são aplicadas pelo backend. O escopo de unidade das consultas de lotes e movimentos vem da claim `unit` do JWT. A unidade demonstrativa padrão é `Unidade central`.

## 5. Endpoints

### Health check

`GET /health` — público.

Resposta `200`:

```json
{ "status": "ok" }
```

### Sessão

#### Entrar

`POST /api/v1/auth/login` — público.

Requisição:

```json
{ "email": "farmacia@hospital.test", "senha": "senha-informada-pelo-usuario" }
```

Resposta `200` (também define o cookie de renovação):

```json
{
  "accessToken": "<jwt>",
  "usuario": {
    "id": "12",
    "name": "Maria Silva",
    "email": "farmacia@hospital.test",
    "role": "farmacia",
    "hospital": "Hospital Gestão Vital",
    "unit": "Unidade central"
  }
}
```

Credenciais inválidas: `401`.

#### Renovar sessão

`POST /api/v1/auth/renovar` — público, usa o cookie HttpOnly enviado pelo navegador.

Resposta `200`: mesmo formato de login e cookie rotacionado. Cookie ausente, sessão revogada/expirada ou usuário inativo: `401`; cookie inválido é removido.

#### Sair

`POST /api/v1/auth/sair` — público, revoga a sessão indicada pelo cookie e o remove.

Resposta `204 No Content`.

#### Ativar convite

`POST /api/v1/auth/ativar-convite` — público.

Requisição:

```json
{ "token": "<token-do-convite>", "nome": "Maria Silva", "senha": "senha-com-pelo-menos-12" }
```

Resposta `204 No Content`. Senha curta ou campos vazios: `400` com `CONVITE_INVALIDO`. Token inexistente/expirado: `401` com `CONVITE_EXPIRADO`. Convites são de uso único e expiram em 48 horas.

### Medicamentos

#### Listar catálogo

`GET /api/v1/medicamentos` — autenticado.

Resposta `200`:

```json
[
  {
    "id": "4",
    "nome": "Dipirona 500 mg",
    "principioAtivo": "Dipirona sódica",
    "apresentacao": "Comprimido",
    "estoqueAtual": 320,
    "estoqueMinimo": 100,
    "unidade": "comprimidos"
  }
]
```

`estoqueAtual` soma os lotes daquela unidade.

#### Cadastrar medicamento

`POST /api/v1/medicamentos` — papel `farmacia` ou `gestao`.

Requisição:

```json
{
  "nome": "Dipirona 500 mg",
  "principioAtivo": "Dipirona sódica",
  "apresentacao": "Comprimido",
  "estoqueMinimo": 100
}
```

Resposta `201 Created`, com o objeto de medicamento no mesmo formato do item listado e `Location: /api/v1/medicamentos/{id}`. Nome vazio ou mínimo negativo: `400`.

### Lotes e estoque

#### Listar lotes

`GET /api/v1/estoque/lotes` — autenticado; resultados limitados à unidade da sessão.

Resposta `200`:

```json
[
  {
    "id": "18",
    "medicamentoId": "4",
    "medicamento": "Dipirona 500 mg",
    "codigo": "DIP-2027-01",
    "validade": "2027-12-31",
    "quantidade": 320,
    "localizacao": "Prateleira A1"
  }
]
```

#### Registrar recebimento de lote

`POST /api/v1/estoque/lotes/recebimentos` — papel `farmacia` ou `gestao`; requer `Idempotency-Key`.

Requisição:

```json
{
  "medicamentoId": 4,
  "codigo": "DIP-2027-01",
  "validade": "2027-12-31",
  "localizacao": "Prateleira A1",
  "quantidade": 50,
  "motivo": "Reposição"
}
```

Resposta `201 Created`:

```json
{ "id": "18" }
```

Cria o lote, movimento `ENTRADA` e registro de idempotência na mesma transação. Quantidade positiva, validade não vencida e medicamento existente são requisitos. Mesmo identificador de idempotência e mesmo conteúdo não repetem a operação (`200`); reutilizar a chave com corpo diferente retorna `409 CHAVE_IDEMPOTENCIA_REUTILIZADA`. Concorrência na gravação pode retornar `409 CONFLITO_IDEMPOTENCIA`.

### Movimentações

#### Registrar entrada ou saída

`POST /api/v1/movimentacoes` — papel `farmacia` ou `gestao`; requer `Idempotency-Key`.

Requisição de saída:

```json
{
  "medicamentoId": 4,
  "loteId": 18,
  "tipo": "SAIDA",
  "quantidade": 5,
  "motivo": "Dispensação"
}
```

Tipos aceitos: `ENTRADA` e `SAIDA`. Resposta `201 Created` com corpo vazio e `Location: /api/v1/movimentacoes`.

Valida lote, medicamento, unidade, quantidade e, para saídas, vencimento e saldo. A atualização do saldo, o movimento e a chave idempotente são gravados em transação. Saldo insuficiente ou lote vencido: `409 SALDO_INSUFICIENTE`; concorrência de quantidade: `409 SALDO_CONCORRENTE`; conflito de idempotência: `409 CONFLITO_IDEMPOTENCIA`. Repetição da mesma chave e conteúdo retorna `200`; chave reutilizada com conteúdo diferente retorna `409 CHAVE_IDEMPOTENCIA_REUTILIZADA`.

#### Consultar histórico

`GET /api/v1/movimentacoes` — autenticado.

Parâmetros opcionais: `pagina` (padrão 1), `tamanho` (padrão 20, limitado a 1–100), `busca` (nome de medicamento ou motivo), `tipo`, `de` e `ate` (`YYYY-MM-DD`). Datas são inclusivas no calendário: `ate` considera o dia inteiro.

Exemplo: `GET /api/v1/movimentacoes?pagina=1&tamanho=20&tipo=SAIDA&de=2026-12-01&ate=2026-12-10`

Resposta `200`:

```json
{
  "itens": [
    {
      "medicamento": "Dipirona 500 mg",
      "tipo": "SAIDA",
      "quantidade": 5,
      "registradoEm": "2026-12-10T15:30:00Z",
      "registradoPor": { "nome": "Maria Silva" },
      "lote": "DIP-2027-01",
      "motivo": "Dispensação"
    }
  ],
  "pagina": 1,
  "tamanho": 20,
  "totalItens": 1,
  "totalPaginas": 1
}
```

### Painel, alertas e previsão

#### Resumo do dashboard

`GET /api/v1/dashboard/resumo?dias=30` — autenticado. `dias` aceita `30`, `90`, `180` ou `365`; outros valores usam 30.

Resposta `200`:

```json
{
  "medicamentosCadastrados": 12,
  "unidadesEmEstoque": 1902,
  "estoqueAbaixoDoMinimo": 2,
  "lotesProximosDaValidade": 1,
  "consumoMensal": [ { "mes": "Nov", "unidades": 85 } ]
}
```

O período de consumo agrega movimentos de saída por mês.

#### Consultar alertas

`GET /api/v1/alertas?limite=10` — autenticado. `limite` é limitado a 1–100.

Resposta `200`:

```json
{
  "itens": [
    {
      "id": "18",
      "titulo": "Dipirona 500 mg",
      "descricao": "Saldo 20; mínimo 100",
      "severidade": "ATENCAO",
      "medicamentoId": "4",
      "loteCodigo": "DIP-2027-01"
    }
  ]
}
```

Alertas incluem lotes abaixo do mínimo do medicamento ou com validade próxima/vencida. Severidades possíveis no código: `CRITICO`, `ATENCAO` e `INFO`.

#### Previsão de consumo

`GET /api/v1/previsoes/consumo?dias=30` — autenticado. Horizonte permitido: 30, 90, 180 ou 365 dias; padrão 30.

Resposta `200`:

```json
[
  {
    "medicamentoId": "4",
    "medicamento": "Dipirona 500 mg",
    "geradoEm": "2026-12-10T15:30:00Z",
    "horizonteDias": 30,
    "consumoPrevisto": 42.5,
    "unidade": "comprimidos",
    "confianca": 0.72,
    "dadosSuficientes": true,
    "metodo": "ML.NET SSA",
    "observacao": null
  }
]
```

Exige no mínimo 26 semanas observadas distribuídas por pelo menos 175 dias. Com histórico insuficiente, `consumoPrevisto`, `confianca` e `metodo` são `null`, `dadosSuficientes` é `false` e `observacao` explica a insuficiência. O CSV sintético não é carregado diretamente pelo modelo; scripts de desenvolvimento também podem registrar movimentações sintéticas no banco, que são identificadas pela rota de análise.

#### Análises ampliadas do estoque

`GET /api/v1/analises/estoque` — autenticado; todos os resultados respeitam a unidade da sessão. Retorna médias históricas e estimadas de consumo diário/semanal, dias estimados até o estoque mínimo, anomalias de saída detectadas por SSA, risco de saldo restante na validade e perfis de demanda agrupados por K-Means.

```json
{
  "geradoEm": "2026-12-10T15:30:00Z",
  "diasHistorico": 183,
  "incluiHistoricoSintetico": true,
  "riscosValidadeAvaliaveis": true,
  "consumo": [
    {
      "medicamentoId": "4", "medicamento": "Dipirona 500 mg", "unidade": "comprimidos",
      "estoqueAtual": 80, "estoqueMinimo": 100, "estoqueUtilizavel": 80,
      "diasHistorico": 183, "semanasHistorico": 27,
      "mediaDiariaHistorica": 1.2, "mediaSemanalHistorica": 8.4,
      "mediaDiariaPrevista": 1.1, "mediaSemanalPrevista": 7.7,
      "consumoPrevisto30Dias": 33.0, "diasAteEstoqueMinimo": 0,
      "riscoEstoque": "CRITICO", "dadosSuficientes": true, "perfilDemanda": "Perfil 1"
    }
  ],
  "anomalias": [], "riscosDeValidade": [], "perfisDemanda": []
}
```

Previsões, anomalias e perfis exigem pelo menos 26 semanas de movimentações; sem elas, esses resultados ficam ausentes para o medicamento. A média histórica inclui dias/semanas sem saída no período observado. A previsão futura usa a média das primeiras quatro semanas calculadas pelo SSA. O risco de validade estima o saldo por lote considerando consumo projetado e a ordem de vencimento (FEFO). `riscosValidadeAvaliaveis` informa se todos os lotes próximos da validade puderam ser avaliados. Indicadores podem refletir dados sintéticos quando `incluiHistoricoSintetico` é `true`. Prazo de fornecedor não é registrado, então a API não estima datas de reposição.

### Administração de usuários

Todas as rotas abaixo exigem papel `gestao` e atuam sobre usuários da unidade do gestor.

#### Listar usuários

`GET /api/v1/usuarios?pagina=1&tamanho=100`

Resposta `200`:

```json
{
  "itens": [
    {
      "id": "12",
      "nome": "Maria Silva",
      "email": "farmacia@hospital.test",
      "papel": "farmacia",
      "unidade": "Unidade central",
      "status": "ATIVO"
    }
  ]
}
```

Página é no mínimo 1 e tamanho limitado a 1–100.

#### Convidar usuário

`POST /api/v1/usuarios`

Requisição:

```json
{ "email": "nova.pessoa@hospital.test", "papel": "farmacia", "unidade": "Unidade central" }
```

Papel aceito: `farmacia` ou `gestao`; unidade deve corresponder à do gestor. Resposta `201 Created`:

```json
{ "conviteToken": "<token-de-uso-unico>", "expiraEm": "2026-12-12T15:30:00Z" }
```

E-mail duplicado retorna `409`. O código gera o token, mas ainda não envia e-mail automaticamente.

#### Alterar papel

`PATCH /api/v1/usuarios/{id}`

Requisição: `{ "papel": "gestao" }`. Resposta `204`. Papéis inválidos: `400`; usuário ausente na unidade: `404`; não é permitido remover o próprio papel de gestor nem deixar a unidade sem gestor ativo (`409`).

#### Alterar status

`PATCH /api/v1/usuarios/{id}/status`

Requisição: `{ "status": "INATIVO" }`. Valores aceitos: `ATIVO` ou `INATIVO`. Resposta `204`. Não é permitido desativar a própria conta, ativar convite pendente sem aceite ou deixar a unidade sem gestor ativo (`409`).

## 6. Entidades e armazenamento

O `HospitalDbContext` mapeia:

- `Medicine` → tabela `medicamento`: nome, princípio ativo, apresentação, mínimo e unidade.
- `StockLot` → tabela `estoque`: medicamento, código, validade, quantidade, localização e unidade; quantidade tem controle de concorrência.
- `Movement` → tabela `movimentacao`: lote, usuário, tipo, quantidade, data UTC e motivo.
- `AppUser` → tabela `usuario`: credenciais em hash, papel, unidade, estado e dados de ativação de convite.
- `Idempotency` → tabela `idempotencia`: chave e hash do corpo processado.
- `RefreshSession` → tabela `refresh_session`: hash do token, usuário, validade e revogação.

As migrations atuais criam o esquema operacional e acrescentam controle de concorrência, ativação de convites e escopo por unidade.

## 7. Configuração e execução

Principais configurações lidas pelo backend:

- `ConnectionStrings__MySql` (ou `ConnectionStrings:MySql`): string de conexão. O padrão local aponta para `127.0.0.1:3308`.
- `Jwt__Key` (ou `Jwt:Key`): chave de assinatura JWT.
- `FrontendOrigin`: origem autorizada pelo CORS; padrão `http://localhost:4200`.
- `ASPNETCORE_ENVIRONMENT`: em `Development`, Swagger é habilitado e são carregados usuário, catálogo e lotes demonstrativos.

Ao iniciar, o backend aplica migrations automaticamente. O seed e credenciais demonstrativas existem somente em Development. O README do projeto descreve o launcher local e preparação do MySQL. Não use segredo padrão ou credenciais demonstrativas fora do ambiente de desenvolvimento.

## 8. Limites conhecidos da implementação atual

- Convites retornam token na resposta; não há integração de envio de e-mail.
- Swagger só é registrado em Development.
- Algumas ações ainda retornam erros sem um corpo estruturado comum.
- O dashboard conta medicamentos globalmente, enquanto estoque/lotes e movimentos respeitam a unidade da sessão.
- Os scripts SQL, diagramas e snapshot do banco estão reunidos em `Database/`. O snapshot serve apenas para desenvolvimento.
- A aplicação usa uma chave JWT de fallback para desenvolvimento. Implantações precisam definir `Jwt__Key` por configuração segura.

## 9. Arquitetura tecnológica

O sistema é dividido em três camadas executáveis: frontend Angular, backend ASP.NET Core e banco MySQL. O navegador conversa com o backend por HTTP/JSON; a API acessa o banco usando Entity Framework Core. O frontend não acessa o MySQL diretamente.

```text
Pessoa usuária
     │ interage com
     ▼
Frontend Angular 22 + TypeScript
     │ HTTP/JSON em /api/v1
     │ Authorization: Bearer <accessToken>
     │ cookie HttpOnly nas operações de sessão
     ▼
Backend ASP.NET Core / .NET 8
     ├── Controllers: rotas, autenticação e autorização
     ├── Application/Abstractions: contratos de serviços
     ├── Persistence + Entity Framework Core: consultas, transações e migrations
     └── Forecasting + ML.NET SSA/K-Means: previsões e perfis de demanda
     │ SQL via Pomelo.EntityFrameworkCore.MySql
     ▼
Banco MySQL 8
```

### Tecnologias por camada

- **Frontend:** Angular 22, TypeScript e RxJS. Repositórios HTTP (`HttpInventoryRepository` e `HttpWorkspaceRepository`) convertem os modelos da interface para os contratos JSON da API. O `AuthService` mantém o token de acesso em memória.
- **Backend:** ASP.NET Core sobre .NET 8. Controllers expõem endpoints REST; JWT Bearer protege chamadas; políticas distinguem operações de farmácia e gestão. O CORS permite a origem do frontend configurada em `FrontendOrigin`.
- **Persistência:** MySQL 8 e Entity Framework Core 8 usando Pomelo. `HospitalDbContext` mapeia entidades; migrations evoluem o esquema e são aplicadas na inicialização.
- **Análises:** ML.NET TimeSeries com SSA prevê consumo e detecta picos de saída; K-Means agrupa medicamentos por volume e variabilidade. Saldos e validade vêm do MySQL. Dados sintéticos gravados na tabela de movimentações são sinalizados para evitar confundi-los com histórico real.
- **Contrato de transporte:** JSON sobre HTTP local e HTTPS em implantação. As respostas incluem códigos HTTP, e os erros inesperados são traduzidos pelo middleware global para uma resposta JSON com identificador de correlação.

### Como os dados percorrem o sistema

1. O Angular envia uma chamada ao caminho relativo `/api/v1`. No desenvolvimento, `frontend/proxy.conf.json` encaminha `/api` para `http://localhost:5080`; assim, o navegador usa a mesma origem do servidor Angular.
2. O interceptor acrescenta `Authorization: Bearer <accessToken>` às chamadas autenticadas. Se o access token expirar, o frontend tenta renová-lo usando o cookie HttpOnly e repete a chamada original após receber um novo token.
3. O ASP.NET Core valida token, papel e escopo de unidade, encaminha a operação ao controller e à lógica de persistência.
4. O Entity Framework Core consulta ou altera MySQL. Recebimento de lotes e movimentações agrupam atualização de saldo, histórico e chave de idempotência em transação.
5. A API serializa o resultado em JSON e o Angular atualiza os estados exibidos na interface.

Em produção, `apiBaseUrl` continua relativo a `/api/v1`; a hospedagem deve encaminhar esse caminho à API e servir o frontend sob a origem esperada, ou configurar `FrontendOrigin` e o proxy reverso para as origens usadas. O CORS da API permite credenciais para o fluxo de cookie de renovação.

### Endereços locais

- Frontend Angular: `http://localhost:4200`.
- API: `http://localhost:5080`; rotas de negócio em `/api/v1`, health check em `/health` e Swagger em `/swagger` durante Development.
- MySQL: endereço e porta são definidos em `ConnectionStrings__MySql`; a configuração de desenvolvimento documentada pelo launcher usa a porta `3308`.
