-- Confere o historico sintetico criado por 02_historico_treinamento.sql.
USE `gestaovital_v2`;

SELECT `Type` AS tipo,
       COUNT(*) AS movimentacoes,
       SUM(`Quantity`) AS unidades,
       MIN(DATE(`CreatedAt`)) AS primeira_data,
       MAX(DATE(`CreatedAt`)) AS ultima_data
FROM `movimentacao`
WHERE `Reason` LIKE 'SINTETICO_TREINAMENTO_FORECAST_7_SAIDAS_DIA%'
GROUP BY `Type`
ORDER BY `Type`;

SELECT m.`Id` AS medicamento_id,
       m.`Name` AS medicamento,
       COUNT(DISTINCT YEARWEEK(mv.`CreatedAt`, 3)) AS semanas,
       DATEDIFF(
         MAX(DATE_SUB(DATE(mv.`CreatedAt`), INTERVAL WEEKDAY(mv.`CreatedAt`) DAY)),
         MIN(DATE_SUB(DATE(mv.`CreatedAt`), INTERVAL WEEKDAY(mv.`CreatedAt`) DAY))
       ) AS intervalo_dias,
       COUNT(*) AS saidas
FROM `medicamento` m
JOIN `estoque` e ON e.`MedicineId` = m.`Id`
JOIN `movimentacao` mv ON mv.`LotId` = e.`Id`
WHERE mv.`Type` = 'SAIDA'
  AND mv.`Reason` LIKE 'SINTETICO_TREINAMENTO_FORECAST_7_SAIDAS_DIA%'
GROUP BY m.`Id`, m.`Name`
ORDER BY m.`Id`;
