# Backend Gestão Vital

O backend é um projeto ASP.NET Core .NET 8. Controllers e DTOs ficam em `Controllers/` e `Models/`; entidades, persistência, interfaces e previsão ML.NET ficam em `Entities/`, `Persistence/`, `Abstractions/` e `Forecasting/`. As migrations ficam em `Persistence/Migrations/`.

## Execução no terminal

Os scripts SQL em `../../Database/` criam banco, tabelas e dados de demonstração sem iniciar a API. Execute-os conforme `../../Database/README.md`; o arquivo `00-recriar-banco-operacional.sql` apaga o banco existente.

No Linux, `./run-backend.sh` inicia somente a API e pressupõe que o MySQL já esteja ativo e acessível. Por padrão, ela usa `127.0.0.1:3308`; configure `MYSQL_HOST`, `MYSQL_PORT`, `MYSQL_DATABASE`, `MYSQL_USER` e `MYSQL_PASSWORD` para apontar a conexão correta. Para iniciar MySQL, API e frontend juntos, use `./run-local.sh` na raiz. O launcher prepara MySQL 8 na área do usuário, na porta 3308, e salva os dados em `~/.local/share/gestaovital/mysql`.

Requisitos Linux: .NET 8 SDK; `run-local.sh` também requer Node.js/npm e Ubuntu/Debian com `apt-get`/`dpkg-deb` para preparar MySQL local.

### Windows 10/11 x64 com MySQL instalado

Instale o .NET 8 SDK, Node.js LTS e MySQL 8. Para criar o banco inteiramente pelos scripts SQL, siga `../../Database/README.md`. No Visual Studio, abra `GestaoVital.csproj`, configure o perfil `http` em `Properties/launchSettings.json` e clique em **Play**. A conexão pode vir das variáveis de ambiente, de `appsettings.Development.json` ou do arquivo local opcional `appsettings.Local.json`. Esse arquivo fica fora do Git para manter senhas locais fora do repositório. A API não inicia o servidor MySQL; ele precisa estar ativo separadamente.

No PowerShell, o comando equivalente para iniciar apenas a API é:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://localhost:5080'
$env:ConnectionStrings__MySql = 'Server=127.0.0.1;Port=3306;Database=gestaovital_v2;User=app;Password=local-app-change-me'
$env:Jwt__Key = 'local-development-signing-key-change-before-deploy-12345'
dotnet run --runtime win-x64 --project .\gestaoApi\GestaoVital\GestaoVital.csproj --no-launch-profile
```

O Swagger abre em `http://localhost:5080/`; o documento OpenAPI fica em `/swagger/v1/swagger.json`. Em outro terminal, inicie o Angular com `npm --prefix frontend install` e `npm --prefix frontend start`; acesse `http://localhost:4200`.

## Dados e previsão

Os endpoints analíticos ajustam o ML.NET SSA com saídas semanais por medicamento e exigem ao menos 26 semanas distribuídas em 175 dias. O CSV em `TrainingData/` e o histórico SQL opcional são sintéticos e validam a pipeline; não representam consumo hospitalar real. Previsões apoiam o planejamento de estoque.

Veja [Implementação e uso de ML](docs/implementacao-ml.md) para detalhes sobre SSA, detecção de picos, perfis K-Means, limites das estimativas e endpoints consumidos pela interface.

Veja também [Visão geral de tecnologias e implementação](docs/visao-geral-tecnologias-e-implementacao.md) para a arquitetura completa do frontend, API e banco de dados.
Versão em PDF: [gestaovital-visao-geral.pdf](docs/gestaovital-visao-geral.pdf).
