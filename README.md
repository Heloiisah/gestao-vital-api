# Backend Gestão Vital

O backend é um projeto único ASP.NET Core .NET 8. Controllers e DTOs ficam em `Controllers/` e `Models/`; entidades, persistência, interfaces e previsão ML.NET ficam em `Entities/`, `Persistence/`, `Abstractions/` e `Forecasting/`. Migrations ficam em `Persistence/Migrations/`.

## Execução no terminal

No Linux, na raiz do repositório, rode `./run-local.sh`. O launcher inicia o MySQL 8 na área do usuário, a API (`http://localhost:5080`) e o frontend (`http://localhost:4200`). O Swagger fica em `/swagger`; `Ctrl+C` encerra os processos iniciados. O MySQL local padrão usa a porta `3308` e grava os dados em `~/.local/share/gestaovital/mysql`.

Para iniciar somente o MySQL e a API, use `./run-backend.sh` na raiz. Para iniciar apenas a API quando o MySQL já está ativo, use `dotnet run --runtime linux-x64 --project gestaoApi/GestaoVital/GestaoVital.csproj --no-launch-profile`.

Requisitos do launcher Linux: .NET 8 SDK, Node.js/npm e Ubuntu/Debian com `apt-get`/`dpkg-deb`. O usuário local padrão do banco é `app` / `local-app-change-me`. `MYSQL_HOST`, `MYSQL_PORT`, `MYSQL_DATABASE`, `MYSQL_USER` e `MYSQL_PASSWORD` podem apontar para outro servidor MySQL.

### Windows 10/11 x64 com MySQL instalado

Instale o .NET 8 SDK, Node.js LTS e MySQL 8. Em PowerShell na raiz do repositório, crie e povoe o banco com os scripts numerados:

```powershell
Get-Content -Raw .\Database\00_schema_operacional.sql | mysql.exe -u root -p
Get-Content -Raw .\Database\01_seed_operacional.sql | mysql.exe -u root -p
Get-Content -Raw .\Database\02_historico_treinamento_sintetico.sql | mysql.exe -h 127.0.0.1 -P 3306 -u app -p gestaovital_v2
```

Em um PowerShell, configure a conexão e inicie a API:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ConnectionStrings__MySql = 'Server=127.0.0.1;Port=3306;Database=gestaovital_v2;User=app;Password=local-app-change-me'
$env:Jwt__Key = 'local-development-signing-key-change-before-deploy-12345'
dotnet run --runtime win-x64 --project .\GestaoVital.csproj
```

Em outro PowerShell, inicie o Angular: `npm --prefix frontend install` e depois `npm --prefix frontend start`. Abra `http://localhost:4200`; a API fica em `http://localhost:5080`. `run-local.sh` é um launcher Bash para Linux, não é necessário no Windows.

## Dados e previsão

Os endpoints analíticos ajustam o ML.NET SSA com saídas semanais por medicamento e exigem ao menos 26 semanas distribuídas em 175 dias. O CSV em `TrainingData/` é sintético e valida a pipeline; o histórico SQL sintético é sinalizado pela API e não representa consumo hospitalar real. Previsões apoiam o planejamento de estoque.

Os scripts, modelos e snapshots do banco ficam em `Database/`. O snapshot `Database/gestaovital_v2.sql` contém dados locais de demonstração e testes; use-o apenas em desenvolvimento. Para criar o schema operacional, siga `Database/README.md` e execute os scripts numerados na ordem indicada.
