# Backend Gestão Vital

O backend está em um único projeto ASP.NET Core .NET 8. Controllers e DTOs ficam em `Controllers/` e `Models/`; entidades, persistência, contratos e previsão ML.NET estão em `Entities/`, `Persistence/`, `Abstractions/` e `Forecasting/`. As migrations EF Core ficam em `Persistence/Migrations/`.

## Executar frontend e backend

Requisitos: .NET 8 SDK, Node.js/npm e Ubuntu/Debian com `apt-get` e `dpkg-deb`. Na primeira execução, o launcher baixa os pacotes oficiais do MySQL 8 para `~/.local/share/gestaovital/mysql`, inicializa um servidor local sem Docker ou privilégios administrativos e mantém os dados nessa pasta. A porta padrão é `3308` para não colidir com outro MySQL instalado.

```bash
mysql -u root -p < 'gestaoApi/GestaoVital/scripts/setup-local-mysql.sql'
```

Para restaurar o banco local preservado neste workspace, importe o dump (ele fica fora do Git por conter dados de desenvolvimento):

```bash
mysql -u root -p < 'gestaoApi/GestaoVital/Data/gestaovital_v2.sql'
```

Para usar um MySQL externo, execute o setup acima e configure `MYSQL_HOST`, `MYSQL_PORT`, `MYSQL_DATABASE`, `MYSQL_USER` e `MYSQL_PASSWORD`. O padrão gerenciado pelo launcher usa a conta `app` / `local-app-change-me`. O dump local é restaurado automaticamente na primeira inicialização e fica em `Data/gestaovital_v2.sql`, ignorado pelo Git por conter dados de desenvolvimento.

Na raiz do repositório, inicie tudo com:

```bash
./run-local.sh
```

O comando prepara MySQL e dependências npm caso ainda não existam, inicia API em `http://localhost:5080`, Swagger em `/swagger` e frontend em `http://localhost:4200`; `Ctrl+C` encerra os processos iniciados. As migrations são aplicadas na inicialização da API. No banco de desenvolvimento incluído, a conta inicial é `admin@gestaovital.local` / `Admin123!`.

## Previsão e dados sintéticos

O endpoint de previsão ajusta o modelo ML.NET SSA com saídas históricas por medicamento. O CSV em `TrainingData/` serve para validar a pipeline; movimentações sintéticas de banco são marcadas e não devem ser interpretadas como consumo real. A previsão apoia o planejamento de estoque e não decisões clínicas.
