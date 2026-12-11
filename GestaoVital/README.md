# Backend Gestão Vital

O backend está em um único projeto ASP.NET Core .NET 8. Controllers e DTOs ficam em `Controllers/` e `Models/`; entidades, persistência, contratos e previsão ML.NET estão em `Entities/`, `Persistence/`, `Abstractions/` e `Forecasting/`. As migrations EF Core ficam em `Persistence/Migrations/`.

## Executar frontend e backend

Requisitos: .NET 8 SDK, Node.js/npm, MySQL 8 local em execução e o serviço MySQL acessível. Para preparar a conta e o banco MySQL uma vez, execute como administrador:

```bash
mysql -u root -p < 'gestal api/GestaoVital/scripts/setup-local-mysql.sql'
```

Para restaurar o banco local preservado neste workspace, importe o dump (ele fica fora do Git por conter dados de desenvolvimento):

```bash
mysql -u root -p < 'gestal api/GestaoVital/Data/gestaovital_v2.sql'
```

O usuário de desenvolvimento padrão é `app`, com senha `local-app-change-me`. Configure `MYSQL_HOST`, `MYSQL_PORT`, `MYSQL_DATABASE`, `MYSQL_USER` e `MYSQL_PASSWORD` para substituir esses padrões. O dump local, se disponível, fica em `Data/gestaovital_v2.sql` e é ignorado pelo Git por conter dados de desenvolvimento.

Na raiz do repositório, inicie tudo com:

```bash
./run-local.sh
```

O comando instala dependências npm caso ainda não existam, inicia a API em `http://localhost:5080`, Swagger em `/swagger` e frontend em `http://localhost:4200`; `Ctrl+C` encerra os dois processos. As migrations são aplicadas na inicialização da API. No MySQL local de desenvolvimento, a conta inicial é `admin@gestaovital.local` / `Admin123!`.

## Previsão e dados sintéticos

O endpoint de previsão ajusta o modelo ML.NET SSA com saídas históricas por medicamento. O CSV em `TrainingData/` serve para validar a pipeline; movimentações sintéticas de banco são marcadas e não devem ser interpretadas como consumo real. A previsão apoia o planejamento de estoque e não decisões clínicas.
