-- Schema operacional do backend Gestao Vital (.NET / EF Core).
-- Requer MySQL 8.0 ou superior. Execute como administrador do MySQL.
-- Para recriar historico/treino, nao apague o banco existente sem backup.

CREATE DATABASE IF NOT EXISTS `gestaovital_v2`
  CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
USE `gestaovital_v2`;

CREATE TABLE IF NOT EXISTS `medicamento` (
  `Id` bigint NOT NULL AUTO_INCREMENT,
  `Name` longtext NOT NULL,
  `Ingredient` longtext NOT NULL,
  `Presentation` longtext NOT NULL,
  `Minimum` int NOT NULL,
  `Unit` longtext NOT NULL,
  PRIMARY KEY (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `usuario` (
  `Id` bigint NOT NULL AUTO_INCREMENT,
  `Name` longtext NOT NULL,
  `Email` varchar(255) NOT NULL,
  `PasswordHash` longtext NOT NULL,
  `Role` longtext NOT NULL,
  `Unit` longtext NOT NULL,
  `Status` longtext NOT NULL,
  `InviteExpiresAt` datetime(6) DEFAULT NULL,
  `InviteTokenHash` varchar(64) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_usuario_Email` (`Email`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `estoque` (
  `Id` bigint NOT NULL AUTO_INCREMENT,
  `MedicineId` bigint NOT NULL,
  `Code` longtext NOT NULL,
  `Expiry` date NOT NULL,
  `Quantity` int NOT NULL,
  `Location` longtext NOT NULL,
  `Unit` varchar(100) NOT NULL DEFAULT 'Unidade central',
  PRIMARY KEY (`Id`),
  KEY `IX_estoque_MedicineId` (`MedicineId`),
  KEY `IX_estoque_Unit_MedicineId` (`Unit`,`MedicineId`),
  CONSTRAINT `FK_estoque_medicamento_MedicineId`
    FOREIGN KEY (`MedicineId`) REFERENCES `medicamento` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `idempotencia` (
  `Key` varchar(128) NOT NULL,
  `RequestHash` varchar(64) NOT NULL,
  PRIMARY KEY (`Key`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `refresh_session` (
  `Id` bigint NOT NULL AUTO_INCREMENT,
  `UserId` bigint NOT NULL,
  `TokenHash` varchar(255) NOT NULL,
  `ExpiresAt` datetime(6) NOT NULL,
  `RevokedAt` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_refresh_session_TokenHash` (`TokenHash`),
  KEY `IX_refresh_session_UserId` (`UserId`),
  CONSTRAINT `FK_refresh_session_usuario_UserId`
    FOREIGN KEY (`UserId`) REFERENCES `usuario` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `movimentacao` (
  `Id` bigint NOT NULL AUTO_INCREMENT,
  `LotId` bigint NOT NULL,
  `UserId` bigint NOT NULL,
  `Type` longtext NOT NULL,
  `Quantity` int NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  `Reason` longtext NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_movimentacao_LotId` (`LotId`),
  KEY `IX_movimentacao_UserId` (`UserId`),
  CONSTRAINT `FK_movimentacao_estoque_LotId`
    FOREIGN KEY (`LotId`) REFERENCES `estoque` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_movimentacao_usuario_UserId`
    FOREIGN KEY (`UserId`) REFERENCES `usuario` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `__EFMigrationsHistory` (
  `MigrationId` varchar(150) NOT NULL,
  `ProductVersion` varchar(32) NOT NULL,
  PRIMARY KEY (`MigrationId`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- Marca as quatro migrations atuais como aplicadas para que EF Core nao
-- tente criar novamente tabelas que este script ja criou.
INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES
  ('20261210213921_InitialOperationalSchema', '8.0.11'),
  ('20261210214650_LotQuantityConcurrency', '8.0.2'),
  ('20261210215620_UserInviteActivation', '8.0.2'),
  ('20261210220423_UnitInventoryScope', '8.0.2')
ON DUPLICATE KEY UPDATE `ProductVersion` = VALUES(`ProductVersion`);

-- Conta usada pela API local. Troque a senha antes de usar fora de desenvolvimento.
CREATE USER IF NOT EXISTS 'app'@'localhost' IDENTIFIED BY 'local-app-change-me';
CREATE USER IF NOT EXISTS 'app'@'127.0.0.1' IDENTIFIED BY 'local-app-change-me';
GRANT ALL PRIVILEGES ON `gestaovital_v2`.* TO 'app'@'localhost';
GRANT ALL PRIVILEGES ON `gestaovital_v2`.* TO 'app'@'127.0.0.1';
FLUSH PRIVILEGES;
