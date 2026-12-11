-- 2. funcionario
INSERT INTO funcionario
(id_funcionario, id_pessoa, cargo, conselho_profissional, numero_registro, uf_registro, especialidade, data_admissao)
VALUES
(1, 1, 'Médica', 'CRM', '123456', 'SP', 'Clínica Geral', '2015-03-02'),
(2, 2, 'Farmacêutico', 'CRF', '45678', 'SP', 'Farmácia Hospitalar', '2018-07-16'),
(3, 3, 'Enfermeira', 'COREN', '987654', 'SP', 'Terapia Intensiva', '2019-01-21'),
(4, 4, 'Técnico de Enfermagem', 'COREN', '112233', 'SP', 'Enfermagem Geral', '2021-05-10'),
(5, 5, 'Médico', 'CRM', '654321', 'SP', 'Pediatria', '2012-09-03'),
(6, 6, 'Farmacêutica', 'CRF', '78901', 'SP', 'Farmácia Hospitalar', '2020-11-09');
 SELECT * FROM funcionario;


 UPDATE funcionario SET especialidade = 'Enfermagem Geral' WHERE id_funcionario = 4;

SELECT id_funcionario, id_pessoa, cargo
FROM funcionario
ORDER BY id_funcionario;,

DESCRIBE funcionario;