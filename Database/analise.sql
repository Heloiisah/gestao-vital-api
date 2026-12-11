-- 8. analise_ia (id_medicamento NULL = análise geral)
INSERT INTO analise_ia (id_analise, id_medicamento, periodo_analise, data_inicio, data_fim, quantidade_consumida, resultado_analise, nivel_alerta, data_geracao) VALUES
(1, 1, 'Mensal', '2026-10-01', '2026-10-31', 280, 'Consumo estável em relação ao mês anterior. O estoque atual cobre cerca de 34 dias.', 'Baixo', '2026-11-01 08:00:00'),
(2, 8, 'Mensal', '2026-10-01', '2026-10-31', 38, 'Consumo de morfina cerca de 25% acima da média dos últimos 3 meses. O estoque atual está abaixo do mínimo e cobre cerca de 12 dias. Recomenda-se reposição urgente.', 'Crítico', '2026-11-01 08:05:00'),
(3, 11, 'Quinzenal', '2026-11-01', '2026-11-15', 14, 'Estoque abaixo do mínimo e consumo constante. A cobertura estimada é de aproximadamente 13 dias. Sugere-se nova compra.', 'Alto', '2026-11-16 08:00:00'),
(4, 5, 'Mensal', '2026-10-01', '2026-10-31', 120, 'O lote L2401X venceu em 30/09/2026 e ainda há 25 unidades em estoque. Recomenda-se descarte e uso do lote L2505E.', 'Alto', '2026-11-01 08:10:00'),
(5, 1, 'Mensal', '2026-10-01', '2026-10-31', 1250, 'Consumo geral dentro do esperado. Atenção para medicamentos controlados e itens próximos ao vencimento.', 'Informativo', '2026-11-01 08:15:00');

 SELECT * FROM analise_ia;