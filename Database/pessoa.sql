-- 1. pessoa (1 a 6 serão funcionários, 7 a 10 são pacientes)
INSERT INTO pessoa (id_pessoa, nome, cpf, data_nascimento, sexo, telefone, email) VALUES
(1, 'Helena Souza Martins', 11122233301, '1982-04-12', 'F', 11987650001, 'helena.martins@hospital.exemplo.com'),
(2, 'Carlos Eduardo Lima', 11122233302, '1988-09-23', 'M', 11987650002, 'carlos.lima@hospital.exemplo.com'),
(3, 'Mariana Alves Pereira', 11122233303, '1991-02-17', 'F', 11987650003, 'mariana.pereira@hospital.exemplo.com'),
(4, 'Rafael Moreira Santos', 11122233304, '1995-07-05', 'M', 11987650004, 'rafael.santos@hospital.exemplo.com'),
(5, 'Paulo Henrique Costa', 11122233305, '1979-11-30', 'M', 11987650005, 'paulo.costa@hospital.exemplo.com'),
(6, 'Juliana Ribeiro Duarte', 11122233306, '1986-06-14', 'F', 11987650006, 'juliana.duarte@hospital.exemplo.com'),
(7, 'Ana Beatriz Ferreira', 11122233307, '1968-03-09', 'F', 11987650007, 'ana.ferreira@email.exemplo.com'),
(8, 'José Antônio Barbosa', 11122233308, '1955-12-21', 'M', 11987650008, 'jose.barbosa@email.exemplo.com'),
(9, 'Lucas Gabriel Oliveira', 11122233309, '1999-08-02', 'M', 11987650009, 'lucas.oliveira@email.exemplo.com'),
(10, 'Fernanda Costa Rocha', 11122233310, '1990-01-28', 'F', 11987650010, 'fernanda.rocha@email.exemplo.com');


 SELECT * FROM pessoa;
DESCRIBE pessoa;
