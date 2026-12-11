# Banco operacional Gestão Vital

Os arquivos SQL antigos desta pasta representam o modelo legado (`hospital`, com tabelas como `pessoa` e `solicitacao`). O backend atual usa o schema `gestaovital_v2`, com nomes e relacionamentos diferentes. Para preparar o banco usado pela API, execute somente os quatro scripts numerados abaixo, em ordem.

## Execução manual no MySQL 8

Na raiz do repositório, em um terminal com o cliente MySQL instalado:

```bash
mysql -u root -p < Database/00_schema_operacional.sql
mysql -u root -p < Database/01_seed_operacional.sql
mysql --protocol=tcp -h 127.0.0.1 -P 3306 -u app -p gestaovital_v2 < Database/02_historico_treinamento_sintetico.sql
mysql -u root -p < Database/03_validar_historico_treinamento.sql
```

O primeiro script cria `gestaovital_v2`, as seis tabelas operacionais, os registros de migrations do EF Core e a conta `app` (`local-app-change-me`). O segundo inclui 12 medicamentos, lotes e a conta de demonstração `admin@gestaovital.local` / `Admin123!`. Altere as credenciais antes de uso fora do desenvolvimento.

O terceiro registra, nos seis meses anteriores, sete saídas por dia em média para treinar e validar a previsão. As entradas sintéticas pareiam as quantidades por medicamento e os saldos atuais dos lotes permanecem intactos. Cada registro tem o motivo `SINTETICO_TREINAMENTO_FORECAST_7_SAIDAS_DIA`; esses dados não são consumo hospitalar real. O quarto script confere volume, datas e cobertura semanal.

Depois de importar os scripts, inicie o front e a API apontando para o MySQL padrão:

```bash
MYSQL_PORT=3306 ./run-local.sh
```

Use `MYSQL_PORT` em vez de `3306` no comando do terceiro script se o servidor local estiver em outra porta. Os dados históricos sintéticos foram gerados para desenvolvimento; não os misture com registros reais.

## Evolução do schema

O schema operacional corresponde às migrations em `Persistence/Migrations/`. Ao criar uma migration nova, atualize `00_schema_operacional.sql` e este guia para que a instalação manual acompanhe o backend. Os arquivos sem prefixo numérico ficam preservados como referência do modelo legado e não devem ser executados para inicializar a API atual.
