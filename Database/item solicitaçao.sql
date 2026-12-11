-- 5. item_solicitacao
INSERT INTO item_solicitacao
(id_item, id_solicitacao, id_medicamento, quantidade_solicitada, quantidade_atendida, status_item)
VALUES
(1, 1, 1, 50, 50, 'Atendido'),
(2, 1, 10, 20, 20, 'Atendido'),
(3, 2, 3, 30, 30, 'Atendido'),
(4, 2, 12, 10, 10, 'Atendido'),
(5, 3, 8, 10, 5, 'Parcial'),
(6, 3, 7, 20, 20, 'Atendido'),
(7, 4, 5, 40, 0, 'Pendente'),
(8, 4, 4, 30, 0, 'Pendente'),
(9, 5, 11, 5, 0, 'Aguardando separação'),
(10, 5, 6, 60, 0, 'Aguardando separação'),
(11, 6, 9, 15, 0, 'Cancelado');


SELECT * FROM item_solicitacao;
DESCRIBE item_solicitacao;
SELECT id_medicamento, nome
FROM medicamento
ORDER BY id_medicamento;
DESCRIBE analise_ia;