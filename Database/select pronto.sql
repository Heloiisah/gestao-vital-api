-- =====================================================
-- SELECTs de conferência - Sistema de Medicamentos
-- Rode cada consulta separadamente (Ctrl+Enter)
-- =====================================================
USE hospital;


-- 1. Contagem de registros por tabela
-- Esperado: pessoa 10, funcionario 6, medicamento 12, solicitacao 6,
-- item_solicitacao 11, estoque 13, movimentacao 10, analise_ia 5
SELECT 'pessoa' AS tabela, COUNT(*) AS total FROM pessoa
UNION ALL SELECT 'funcionario', COUNT(*) FROM funcionario
UNION ALL SELECT 'medicamento', COUNT(*) FROM medicamento
UNION ALL SELECT 'solicitacao', COUNT(*) FROM solicitacao
UNION ALL SELECT 'item_solicitacao', COUNT(*) FROM item_solicitacao
UNION ALL SELECT 'estoque', COUNT(*) FROM estoque
UNION ALL SELECT 'movimentacao', COUNT(*) FROM movimentacao
UNION ALL SELECT 'analise_ia', COUNT(*) FROM analise_ia;


-- 2. Funcionários com os dados pessoais (pessoa <-> funcionario)
-- Esperado: 6 linhas
SELECT f.id_funcionario, p.nome, p.cpf, f.cargo,
f.conselho_profissional, f.numero_registro, f.uf_registro,
f.especialidade, f.data_admissao
FROM funcionario f
JOIN pessoa p ON p.id_pessoa = f.id_pessoa
ORDER BY f.id_funcionario;



-- 3. Pessoas que não são funcionários (pacientes)
-- Esperado: 4 linhas (ids 7 a 10)
SELECT p.id_pessoa, p.nome, p.data_nascimento
FROM pessoa p
LEFT JOIN funcionario f ON f.id_pessoa = p.id_pessoa
WHERE f.id_funcionario IS NULL;


-- 4. Solicitações com o nome de quem solicitou
-- Esperado: 6 linhas
SELECT s.id_solicitacao, p.nome AS solicitante, f.cargo,
s.data_solicitacao, s.data_aprovacao, s.status_solicitacao
FROM solicitacao s
JOIN funcionario f ON f.id_funcionario = s.id_funcionario
JOIN pessoa p ON p.id_pessoa = f.id_pessoa
ORDER BY s.id_solicitacao;

-- 5. Itens de cada solicitação com o medicamento
-- Esperado: 11 linhas
SELECT s.id_solicitacao, s.status_solicitacao,
i.id_item, m.nome AS medicamento,
i.quantidade_solicitada, i.quantidade_atendida, i.status_item
FROM item_solicitacao i
JOIN solicitacao s ON s.id_solicitacao = i.id_solicitacao
JOIN medicamento m ON m.id_medicamento = i.id_medicamento
ORDER BY s.id_solicitacao, i.id_item;


-- 6. Estoque com o nome do medicamento
-- Esperado: 13 linhas
SELECT e.id_estoque, m.nome AS medicamento, e.lote, e.data_validade,
e.quantidade_atual, e.quantidade_minima, e.localizacao, e.status_estoque
FROM estoque e
JOIN medicamento m ON m.id_medicamento = e.id_medicamento
ORDER BY e.id_estoque;


-- 7. Movimentações completas (LEFT JOIN no item, pois id_item pode ser NULL)
-- Esperado: 10 linhas; as 4 primeiras (entradas e ajuste) sem solicitação
SELECT mv.id_movimentacao, mv.tipo_movimentacao, mv.quantidade,
m.nome AS medicamento, e.lote,
p.nome AS responsavel,
i.id_solicitacao, mv.data_movimentacao, mv.motivo
FROM movimentacao mv
JOIN estoque e ON e.id_estoque = mv.id_estoque
JOIN medicamento m ON m.id_medicamento = e.id_medicamento
JOIN funcionario f ON f.id_funcionario = mv.id_funcionario
JOIN pessoa p ON p.id_pessoa = f.id_pessoa
LEFT JOIN item_solicitacao i ON i.id_item = mv.id_item
ORDER BY mv.id_movimentacao;


-- 8. Análises da IA (LEFT JOIN, pois id_medicamento pode ser NULL)
-- Esperado: 5 linhas; a última com medicamento "Análise geral"
SELECT a.id_analise,
COALESCE(m.nome, 'Análise geral') AS medicamento,
a.periodo_analise, a.data_inicio, a.data_fim,
a.quantidade_consumida, a.nivel_alerta, a.resultado_analise
FROM analise_ia a
LEFT JOIN medicamento m ON m.id_medicamento = a.id_medicamento
ORDER BY a.id_analise;


-- 9. Estoque abaixo do mínimo
-- Esperado: Morfina (15 < 20) e Insulina NPH (12 < 15)
SELECT m.nome, e.lote, e.quantidade_atual, e.quantidade_minima
FROM estoque e
JOIN medicamento m ON m.id_medicamento = e.id_medicamento
WHERE e.quantidade_atual < e.quantidade_minima;

-- 10. Lotes vencidos ou que vencem nos próximos 60 dias
-- Esperado: lote L2401X (vencido) e L2507G (Dexametasona, vence em 20/12/2026)
SELECT m.nome, e.lote, e.data_validade, e.quantidade_atual,
DATEDIFF(e.data_validade, CURDATE()) AS dias_para_vencer
FROM estoque e
JOIN medicamento m ON m.id_medicamento = e.id_medicamento
WHERE e.data_validade <= DATE_ADD(CURDATE(), INTERVAL 60 DAY)
ORDER BY e.data_validade;


-- 11. Total de saídas por medicamento vs. quantidade atendida nos itens
-- Os dois valores devem ser iguais em cada linha
SELECT m.nome,
SUM(i.quantidade_atendida) AS atendido_nos_itens,
COALESCE(SUM(mv.quantidade), 0) AS saida_nas_movimentacoes
FROM item_solicitacao i
JOIN medicamento m ON m.id_medicamento = i.id_medicamento
LEFT JOIN movimentacao mv ON mv.id_item = i.id_item AND mv.tipo_movimentacao =
'Saída'
GROUP BY m.id_medicamento, m.nome
HAVING SUM(i.quantidade_atendida) > 0
ORDER BY m.nome;

-- 12. Verificação de integridade: registros "órfãos"
-- Todas as linhas abaixo devem retornar 0
SELECT 'funcionario sem pessoa' AS verificacao, COUNT(*) AS total
FROM funcionario f LEFT JOIN pessoa p ON p.id_pessoa = f.id_pessoa
WHERE p.id_pessoa IS NULL
UNION ALL
SELECT 'solicitacao sem funcionario', COUNT(*)
FROM solicitacao s LEFT JOIN funcionario f ON f.id_funcionario = s.id_funcionario
WHERE f.id_funcionario IS NULL
UNION ALL
SELECT 'item sem solicitacao', COUNT(*)
FROM item_solicitacao i LEFT JOIN solicitacao s ON s.id_solicitacao =
i.id_solicitacao
WHERE s.id_solicitacao IS NULL
UNION ALL
SELECT 'item sem medicamento', COUNT(*)
FROM item_solicitacao i LEFT JOIN medicamento m ON m.id_medicamento =
i.id_medicamento
WHERE m.id_medicamento IS NULL
UNION ALL

SELECT 'estoque sem medicamento', COUNT(*)
FROM estoque e LEFT JOIN medicamento m ON m.id_medicamento = e.id_medicamento
WHERE m.id_medicamento IS NULL
UNION ALL
SELECT 'movimentacao sem estoque', COUNT(*)
FROM movimentacao mv LEFT JOIN estoque e ON e.id_estoque = mv.id_estoque
WHERE e.id_estoque IS NULL
UNION ALL
SELECT 'movimentacao com item inexistente', COUNT(*)
FROM movimentacao mv LEFT JOIN item_solicitacao i ON i.id_item = mv.id_item
WHERE mv.id_item IS NOT NULL AND i.id_item IS NULL;