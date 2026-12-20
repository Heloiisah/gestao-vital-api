# Implementação e uso de ML

Este documento descreve como o backend usa ML.NET para apoiar o planejamento de estoque. Os cálculos são estimativas operacionais: precisam ser avaliados pela equipe responsável e não orientam decisões clínicas.

## Visão geral

O backend não carrega um modelo treinado previamente nem importa o CSV de treinamento em cada chamada. Ele consulta as movimentações registradas no MySQL, prepara séries semanais e ajusta os modelos durante a execução dos endpoints analíticos.

As entradas vêm principalmente da tabela `movimentacao`. Só movimentações do tipo `SAIDA` entram nas séries de consumo. Os dados são separados por medicamento e unidade hospitalar, conforme a unidade do usuário autenticado.

O arquivo `TrainingData/synthetic-consumption.csv` é um conjunto de exemplo para validação e documentação. Os endpoints atuais não o leem. O histórico sintético usado em demonstrações, quando inserido por SQL, passa a fazer parte das movimentações e é identificado pelo motivo começado por `SINTETICO_TREINAMENTO_FORECAST`.

## Previsão de consumo com SSA

O componente `Forecasting/SsaConsumptionForecaster.cs` usa o método SSA (Singular Spectrum Analysis) do ML.NET.

### Preparação da série

1. O backend agrupa as saídas por medicamento e semana, somando as quantidades.
2. Semanas sem movimentação entre a primeira e a última semana observada recebem valor zero.
3. A série precisa ter ao menos 26 semanas para gerar uma previsão.
4. O horizonte é arredondado para semanas. A API aceita `30`, `90`, `180` ou `365` dias.

O endpoint `GET /api/v1/previsoes/consumo?dias=30` verifica também se existem ao menos 26 semanas com saídas registradas e se a primeira e a última estão separadas por pelo menos 175 dias. Nesse endpoint, o histórico não é limitado aos últimos 365 dias. Já a análise de estoque usa movimentações dos últimos 365 dias e exige uma série semanal com pelo menos 26 posições.

### Ajuste do modelo e limites

O modelo usa nível de confiança de 90%. O tamanho da janela varia com a quantidade de observações, até o máximo de oito semanas. O tamanho da série sazonal fica limitado ao histórico disponível, até 52 semanas. Isso evita pedir ao SSA um ciclo maior do que a série observada.

O backend verifica os valores retornados. Um limite semanal é calculado usando o percentil 95 e a média do histórico: o limite é o maior entre `1`, duas vezes o percentil 95 e quatro vezes a média semanal. Se qualquer previsão for negativa, infinita ou ultrapassar esse limite, o backend considera a saída do SSA instável e usa uma alternativa:

- calcula a média ponderada das últimas oito semanas, dando peso maior às semanas mais recentes;
- repete essa estimativa semanal pelo horizonte solicitado;
- identifica o método na resposta como `Média ponderada das últimas semanas (SSA instável)`;
- estima a confiabilidade usando a cobertura histórica e a variação da série.

Quando o SSA passa pelos limites, a quantidade total prevista é a soma das semanas previstas. A confiabilidade vem da largura dos limites inferior e superior do próprio SSA. Portanto, a confiabilidade é um indicador do modelo, não uma probabilidade validada de acerto. A confiabilidade da alternativa ponderada também é uma estimativa heurística, baseada na quantidade de semanas e no coeficiente de variação.

Se os dados não atingirem os critérios mínimos, a previsão fica indisponível em vez de fabricar uma estimativa sem histórico suficiente.

## Análises adicionais de estoque

O endpoint autenticado `GET /api/v1/analises/estoque` reúne indicadores por medicamento para a unidade da sessão.

### Médias e risco de estoque mínimo

O backend usa a previsão SSA de até 365 dias para calcular:

- médias diárias e semanais observadas;
- médias diárias e semanais previstas, com base nas primeiras quatro semanas da previsão;
- consumo previsto para 30 dias;
- dias estimados até o estoque utilizável atingir o mínimo cadastrado;
- um nível de risco de estoque.

O estoque utilizável desconsidera lotes vencidos. Se não houver previsão suficiente, os valores previstos ficam nulos e o risco indica falta de histórico.

### Detecção de picos de saída

O serviço usa `DetectSpikeBySsa` para encontrar picos positivos nas séries semanais. A análise exige ao menos 26 semanas e apresenta ocorrências das últimas 13 semanas. O p-valor de até `0,01` recebe severidade `ALTO`; os demais picos detectados recebem `MODERADO`. A resposta retorna no máximo 30 ocorrências.

### Perfis de demanda com K-Means

Para agrupar medicamentos, o serviço monta três características por medicamento:

- média semanal observada;
- coeficiente de variação semanal;
- média das últimas oito semanas.

As características são normalizadas antes do K-Means. O número de grupos é até três, limitado pela quantidade de medicamentos elegíveis. Se menos de três medicamentos tiverem histórico suficiente, nenhum perfil é retornado. Os rótulos `Perfil 1`, `Perfil 2` etc. são ordenados pela média de consumo do grupo; não representam categorias clínicas.

### Risco de saldo na validade

Para lotes ativos, o serviço projeta o consumo até a validade e calcula o saldo que poderia restar. Os lotes são considerados por ordem de vencimento. O resultado inclui lotes com saldo projetado positivo e usa severidade `ALTO` se a validade estiver a até 30 dias ou se pelo menos metade do saldo inicial puder restar; nos outros casos, usa `MODERADO`.

## Como a interface usa os resultados

O frontend chama os dois endpoints por meio de `HttpInventoryRepository`:

- `/api/v1/previsoes/consumo` fornece a estimativa principal para o horizonte selecionado;
- `/api/v1/analises/estoque` fornece as tabelas de médias, riscos, anomalias, validade e perfis.

A página **Consumo e previsões** mostra a estimativa total, método e confiabilidade. Na tabela de análise, valores ausentes aparecem como `—`; dias até o estoque mínimo aparecem como número quando o limite é alcançado no período previsto.

## Avaliação e limitações

Existe um método auxiliar `EvaluateMae` em `SsaConsumptionForecaster` para calcular erro absoluto médio com semanas separadas para validação. Ele não é chamado pelos endpoints atuais e, portanto, não é a métrica apresentada na interface.

Os resultados dependem da qualidade e da duração do histórico, podem mudar quando novas saídas são registradas e incluem movimentações sintéticas caso elas existam na base. Antes de usar as estimativas em decisões de reposição, compare-as com saídas reais e revise os resultados com a equipe de farmácia.

## Arquivos principais

- `Forecasting/SsaConsumptionForecaster.cs`: previsão SSA, limites e alternativa ponderada.
- `Forecasting/InventoryAnalyticsService.cs`: preparação das séries, métricas de estoque, detecção de picos, K-Means e risco de validade.
- `Controllers/WorkspaceController.cs`: endpoint da previsão por horizonte.
- `Controllers/AnalyticsController.cs`: endpoint de análise da unidade autenticada.
- `Models/InventoryAnalyticsModels.cs`: formato dos resultados da análise.
- `TrainingData/README.md`: origem e limitações do CSV sintético.
