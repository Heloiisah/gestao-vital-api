-- Catalogo, lotes e conta de demonstracao para o backend atual.
-- Execute depois de 00_schema_operacional.sql. Seguro para execucao repetida.
USE `gestaovital_v2`;

INSERT IGNORE INTO `usuario`
  (`Id`, `Name`, `Email`, `PasswordHash`, `Role`, `Unit`, `Status`)
VALUES
  (1, 'Admin local', 'admin@gestaovital.local',
   '$2a$11$mastjlL/5UzN2ZFqWr6eB.hH4qFNrU9o8WGAuymKaKV0tPHNlRDHq',
   'gestao', 'Unidade central', 'ATIVO');
INSERT IGNORE INTO `medicamento` (`Id`, `Name`, `Ingredient`, `Presentation`, `Minimum`, `Unit`) VALUES
  (1, 'Dipirona 500 mg', 'Dipirona sódica', 'Comprimido', 100, 'comprimidos'),
  (2, 'Paracetamol 750 mg', 'Paracetamol', 'Comprimido', 100, 'comprimidos'),
  (3, 'Amoxicilina 500 mg', 'Amoxicilina', 'Cápsula', 100, 'cápsulas'),
  (4, 'Ibuprofeno 600 mg', 'Ibuprofeno', 'Comprimido', 60, 'comprimidos'),
  (5, 'Omeprazol 20 mg', 'Omeprazol', 'Cápsula', 50, 'cápsulas'),
  (6, 'Losartana 50 mg', 'Losartana potássica', 'Comprimido', 150, 'comprimidos'),
  (7, 'Dexametasona 4 mg/mL', 'Dexametasona', 'Ampola', 100, 'ampolas'),
  (8, 'Morfina 10 mg/mL', 'Sulfato de morfina', 'Ampola', 40, 'ampolas'),
  (9, 'Diazepam 10 mg', 'Diazepam', 'Comprimido', 20, 'comprimidos'),
  (10, 'Soro fisiológico 0,9%', 'Cloreto de sódio', 'Frasco 500 mL', 50, 'frascos'),
  (11, 'Insulina NPH', 'Insulina humana NPH', 'Frasco', 200, 'frascos'),
  (12, 'Ceftriaxona 1 g', 'Ceftriaxona sódica', 'Frasco-ampola', 100, 'frascos-ampola');
INSERT IGNORE INTO `estoque` (`Id`, `MedicineId`, `Code`, `Expiry`, `Quantity`, `Location`, `Unit`) VALUES
  (1, 1, 'DEMO-001', DATE_ADD(CURRENT_DATE, INTERVAL 8 MONTH), 320, 'Prateleira A1', 'Unidade central'),
  (2, 2, 'DEMO-002', DATE_ADD(CURRENT_DATE, INTERVAL 9 MONTH), 0, 'Prateleira A2', 'Unidade central'),
  (3, 3, 'DEMO-003', DATE_ADD(CURRENT_DATE, INTERVAL 10 MONTH), 210, 'Prateleira A3', 'Unidade central'),
  (4, 4, 'DEMO-004', DATE_ADD(CURRENT_DATE, INTERVAL 11 MONTH), 90, 'Prateleira B1', 'Unidade central'),
  (5, 5, 'DEMO-005', DATE_ADD(CURRENT_DATE, INTERVAL 12 MONTH), 80, 'Prateleira B2', 'Unidade central'),
  (6, 6, 'DEMO-006', DATE_ADD(CURRENT_DATE, INTERVAL 13 MONTH), 400, 'Prateleira C1', 'Unidade central'),
  (7, 7, 'DEMO-007', DATE_ADD(CURRENT_DATE, INTERVAL 14 MONTH), 150, 'Armário A1', 'Unidade central'),
  (8, 8, 'DEMO-008', DATE_ADD(CURRENT_DATE, INTERVAL 15 MONTH), 60, 'Armário controlados', 'Unidade central'),
  (9, 9, 'DEMO-009', DATE_ADD(CURRENT_DATE, INTERVAL 16 MONTH), 15, 'Armário controlados', 'Unidade central'),
  (10, 10, 'DEMO-010', DATE_ADD(CURRENT_DATE, INTERVAL 17 MONTH), 45, 'Almoxarifado', 'Unidade central'),
  (11, 11, 'DEMO-011', DATE_ADD(CURRENT_DATE, INTERVAL 18 MONTH), 500, 'Geladeira', 'Unidade central'),
  (12, 12, 'DEMO-012', DATE_ADD(CURRENT_DATE, INTERVAL 19 MONTH), 12, 'Prateleira C2', 'Unidade central');
-- Credenciais da conta de desenvolvimento criada acima:
-- admin@gestaovital.local / Admin123!
