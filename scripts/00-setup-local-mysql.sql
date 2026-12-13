-- Bootstrap não destrutivo usado somente pelo launcher Linux run-local.sh.
-- Cria o banco/usuário se ainda não existirem; não cria tabelas nem remove dados.
-- Execute uma vez como administrador no MySQL local.
CREATE DATABASE IF NOT EXISTS gestaovital_v2
  CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;

CREATE USER IF NOT EXISTS 'app'@'localhost' IDENTIFIED BY 'local-app-change-me';
ALTER USER 'app'@'localhost' IDENTIFIED BY 'local-app-change-me';
GRANT ALL PRIVILEGES ON gestaovital_v2.* TO 'app'@'localhost';

CREATE USER IF NOT EXISTS 'app'@'127.0.0.1' IDENTIFIED BY 'local-app-change-me';
ALTER USER 'app'@'127.0.0.1' IDENTIFIED BY 'local-app-change-me';
GRANT ALL PRIVILEGES ON gestaovital_v2.* TO 'app'@'127.0.0.1';

FLUSH PRIVILEGES;
