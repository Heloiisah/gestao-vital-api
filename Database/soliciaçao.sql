-- 4. solicitacao
INSERT INTO solicitacao
(id_solicitacao, id_funcionario, data_solicitacao, data_aprovacao, status_solicitacao)
VALUES
(1, 3, '2026-11-10 08:30:00', '2026-11-10 09:15:00', 'Atendida'),
(2, 4, '2026-11-12 14:00:00', '2026-11-12 15:00:00', 'Atendida'),
(3, 3, '2026-11-18 07:45:00', '2026-11-18 08:20:00', 'Parcialmente atendida'),
(4, 5, '2026-11-24 10:10:00', '2026-11-24 10:10:00', 'Pendente'),
(5, 1, '2026-11-25 16:30:00', '2026-11-25 17:00:00', 'Aprovada'),
(6, 4, '2026-11-20 11:00:00', '2026-11-20 11:00:00', 'Cancelada');



SELECT * FROM solicitacao;
DESCRIBE solicitacao;