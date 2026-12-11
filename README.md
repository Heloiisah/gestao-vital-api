# Backend Gestão Vital

O backend é um projeto único ASP.NET Core .NET 8. Controllers e DTOs ficam em `Controllers/` e `Models/`; entidades, persistência, interfaces e previsão ML.NET ficam em `Entities/`, `Persistence/`, `Abstractions/` e `Forecasting/`. Migrations ficam em `Persistence/Migrations/`.

## Execução no terminal

Na raiz do repositório, rode `./run-local.sh`. O launcher inicia o MySQL 8 na área do usuário, a API (`http://localhost:5080`) e o frontend (`http://localhost:4200`). O Swagger fica em `/swagger`; `Ctrl+C` encerra os processos iniciados. O MySQL local padrão usa a porta `3308` e grava os dados em `~/.local/share/gestaovital/mysql`.

Requisitos: .NET 8 SDK, Node.js/npm e Ubuntu/Debian com `apt-get`/`dpkg-deb`. O usuário local padrão do banco é `app` / `local-app-change-me`. `MYSQL_HOST`, `MYSQL_PORT`, `MYSQL_DATABASE`, `MYSQL_USER` e `MYSQL_PASSWORD` podem apontar para outro servidor MySQL.

## Dados e previsão

O endpoint de consumo ajusta o ML.NET SSA com saídas semanais reais por medicamento e exige ao menos 26 semanas distribuídas em 175 dias. O CSV em `TrainingData/` é sintético e valida a pipeline; o histórico local sintético está marcado como tal e não representa consumo hospitalar real. Previsões apoiam o planejamento de estoque.

O snapshot `Data/gestaovital_v2.sql` é local, ignorado pelo Git e restaurado na primeira execução quando disponível. Para reconstruir manualmente um banco externo, use `scripts/setup-local-mysql.sql`; restaure o snapshot apenas em banco de desenvolvimento.
