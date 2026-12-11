-- 6. estoque
INSERT INTO estoque
(id_medicamento, lote, data_validade, quantidade_atual, quantidade_minima, localizacao, status_estoque)
VALUES
(1, 'L2501A', '2027-08-31', 320, 100, 'Prateleira A1', 'Normal'),
(3, 'L2502B', '2027-05-31', 210, 100, 'Prateleira A2', 'Normal'),
(4, 'L2503C', '2027-03-31', 90, 60, 'Prateleira B1', 'Normal'),
(5, 'L2504D', '2027-01-31', 80, 50, 'Prateleira A3', 'Normal'),
(6, 'L2505E', '2027-09-30', 400, 150, 'Prateleira A4', 'Normal'),
(7, 'L2506F', '2027-11-30', 150, 100, 'Prateleira B2', 'Normal'),
(8, 'L2507G', '2026-12-20', 60, 40, 'Armário C1', 'Próximo ao vencimento'),
(9, 'L2508H', '2027-04-30', 15, 20, 'Cofre controlados', 'Estoque baixo'),
(10, 'L2509I', '2027-06-30', 45, 30, 'Cofre controlados', 'Normal'),
(11, 'L2510J', '2028-02-29', 500, 200, 'Almoxarifado 1', 'Normal'),
(12, 'L2511K', '2027-02-28', 12, 15, 'Geladeira 1', 'Estoque baixo'),
(13, 'L2512L', '2027-01-31', 25, 20, 'Armário C2', 'Normal'),
(6, 'L2401X', '2026-09-30', 25, 0, 'Prateleira A4', 'Vencido');

SELECT * FROM estoque;
DESCRIBE estoque;
SELECT id_medicamento, nome
FROM medicamento;