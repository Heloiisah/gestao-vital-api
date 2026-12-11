-- 7. movimentacao (entradas e ajustes não têm id_item)
INSERT INTO movimentacao
(id_movimentacao, id_estoque, id_funcionario, tipo_movimentacao, quantidade, data_movimentacao, motivo)
VALUES
(1, 2, 2, 'Entrada', 500, '2026-11-02 09:00:00', 'Recebimento de compra - NF 10234'),
(2, 11, 2, 'Entrada', 600, '2026-11-02 09:30:00', 'Recebimento de compra - NF 10234'),
(3, 12, 6, 'Entrada', 20, '2026-11-03 10:00:00', 'Recebimento de compra - NF 10240'),
(4, 5, 2, 'Ajuste', 3, '2026-11-05 16:00:00', 'Ajuste de inventário após contagem física'),
(5, 2, 2, 'Saída', 50, '2026-11-10 09:30:00', 'Atendimento da solicitação 1'),
(6, 11, 2, 'Saída', 20, '2026-11-10 09:35:00', 'Atendimento da solicitação 1'),
(7, 4, 6, 'Saída', 30, '2026-11-12 15:20:00', 'Atendimento da solicitação 2'),
(8, 13, 6, 'Saída', 10, '2026-11-12 15:25:00', 'Atendimento da solicitação 2'),
(9, 9, 2, 'Saída', 5, '2026-11-18 08:40:00', 'Atendimento parcial da solicitação 3 - estoque insuficiente'),
(10, 8, 2, 'Saída', 20, '2026-11-18 08:45:00', 'Atendimento da solicitação 3');



SELECT * FROM movimentacao;
SELECT id_estoque, id_medicamento, lote
FROM estoque
ORDER BY id_estoque;

DESCRIBE movimentacao;