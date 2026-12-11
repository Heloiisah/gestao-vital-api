-- Synthetic training history for the local development database only.
-- Run from the repository root after setting up local MySQL:
-- MYSQL_PWD=local-app-change-me mysql --protocol=tcp -h127.0.0.1 -P3306 -uapp -D gestaovital_v2 < 'gestal api/GestaoVital/scripts/seed-synthetic-forecast-history.sql'
-- Adds exactly 7 SAIDA movements per calendar day for the prior six months,
-- with weekly ENTRADA movements balancing each medicine's synthetic usage.
-- It never changes estoque.Quantity. All inserted rows carry the marker below.

DELIMITER $$

DROP PROCEDURE IF EXISTS SeedSyntheticForecastHistory$$

CREATE PROCEDURE SeedSyntheticForecastHistory()
BEGIN
    DECLARE v_start DATE;
    DECLARE v_end DATE;
    DECLARE v_medicine_count INT DEFAULT 0;
    DECLARE v_missing_medicines INT DEFAULT 0;
    DECLARE v_existing_rows INT DEFAULT 0;
    DECLARE v_user_id BIGINT DEFAULT NULL;
    DECLARE v_marker VARCHAR(100) DEFAULT 'SINTETICO_TREINAMENTO_FORECAST_7_SAIDAS_DIA';

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        DROP TEMPORARY TABLE IF EXISTS tmp_forecast_outputs;
        DROP TEMPORARY TABLE IF EXISTS tmp_forecast_medicine_lots;
        RESIGNAL;
    END;

    IF DATABASE() <> 'gestaovital_v2' THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Use este script somente no banco local gestaovital_v2.';
    END IF;

    SET v_start = DATE_SUB(CURRENT_DATE(), INTERVAL 6 MONTH);
    SET v_end = DATE_SUB(CURRENT_DATE(), INTERVAL 1 DAY);

    SELECT COUNT(*) INTO v_existing_rows
    FROM movimentacao
    WHERE LEFT(Reason, CHAR_LENGTH(v_marker)) = v_marker;

    IF v_existing_rows > 0 THEN
        SELECT 'Lote sintetico ja existe; nenhuma linha foi inserida.' AS resultado,
               v_existing_rows AS linhas_existentes;
    ELSE
        SELECT Id INTO v_user_id
        FROM usuario
        WHERE Unit = 'Unidade central' AND Status = 'ATIVO'
        ORDER BY Id
        LIMIT 1;

        IF v_user_id IS NULL THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'Nao existe usuario ativo para registrar o historico sintetico.';
        END IF;

        CREATE TEMPORARY TABLE tmp_forecast_medicine_lots (
            MedicineId BIGINT NOT NULL PRIMARY KEY,
            LotId BIGINT NOT NULL,
            MedicineOrdinal INT NOT NULL
        ) ENGINE=InnoDB;

        INSERT INTO tmp_forecast_medicine_lots (MedicineId, LotId, MedicineOrdinal)
        SELECT ranked.MedicineId, ranked.LotId,
               ROW_NUMBER() OVER (ORDER BY ranked.MedicineId)
        FROM (
            SELECT e.MedicineId, e.Id AS LotId,
                   ROW_NUMBER() OVER (
                       PARTITION BY e.MedicineId
                       ORDER BY e.Expiry DESC, e.Id
                   ) AS LotRank
            FROM estoque e
            WHERE e.Unit = 'Unidade central'
        ) AS ranked
        WHERE ranked.LotRank = 1;

        SELECT COUNT(*) INTO v_medicine_count FROM tmp_forecast_medicine_lots;
        SELECT COUNT(*) INTO v_missing_medicines
        FROM medicamento m
        LEFT JOIN tmp_forecast_medicine_lots ml ON ml.MedicineId = m.Id
        WHERE ml.MedicineId IS NULL;

        IF v_medicine_count = 0 OR v_missing_medicines > 0 THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'Cada medicamento precisa ter um lote na Unidade central.';
        END IF;

        CREATE TEMPORARY TABLE tmp_forecast_outputs (
            CreatedAt DATETIME(6) NOT NULL,
            MedicineId BIGINT NOT NULL,
            LotId BIGINT NOT NULL,
            Quantity INT NOT NULL,
            INDEX IX_tmp_forecast_outputs_week (LotId, CreatedAt)
        ) ENGINE=InnoDB;

        INSERT INTO tmp_forecast_outputs (CreatedAt, MedicineId, LotId, Quantity)
        WITH RECURSIVE calendar AS (
            SELECT v_start AS EventDate
            UNION ALL
            SELECT DATE_ADD(EventDate, INTERVAL 1 DAY)
            FROM calendar
            WHERE EventDate < v_end
        ), numbered_days AS (
            SELECT EventDate,
                   ROW_NUMBER() OVER (ORDER BY EventDate) - 1 AS DayIndex
            FROM calendar
        ), daily_slots AS (
            SELECT d.EventDate,
                   d.DayIndex * 7 + s.SlotIndex AS MovementIndex,
                   s.SlotIndex
            FROM numbered_days d
            CROSS JOIN (
                SELECT 0 AS SlotIndex UNION ALL SELECT 1 UNION ALL SELECT 2
                UNION ALL SELECT 3 UNION ALL SELECT 4 UNION ALL SELECT 5
                UNION ALL SELECT 6
            ) s
        )
        SELECT TIMESTAMP(d.EventDate, MAKETIME(8 + d.SlotIndex, 0, 0)),
               ml.MedicineId,
               ml.LotId,
               1 + MOD(d.MovementIndex, 3)
        FROM daily_slots d
        JOIN tmp_forecast_medicine_lots ml
          ON ml.MedicineOrdinal = MOD(d.MovementIndex, v_medicine_count) + 1;

        START TRANSACTION;

        INSERT INTO movimentacao (LotId, UserId, Type, Quantity, CreatedAt, Reason)
        SELECT o.LotId, v_user_id, 'ENTRADA', SUM(o.Quantity),
               DATE_SUB(MIN(o.CreatedAt), INTERVAL 1 SECOND),
               CONCAT(v_marker, '|ENTRADA')
        FROM tmp_forecast_outputs o
        GROUP BY o.LotId, YEARWEEK(o.CreatedAt, 3);

        INSERT INTO movimentacao (LotId, UserId, Type, Quantity, CreatedAt, Reason)
        SELECT o.LotId, v_user_id, 'SAIDA', o.Quantity, o.CreatedAt,
               CONCAT(v_marker, '|SAIDA')
        FROM tmp_forecast_outputs o
        ORDER BY o.CreatedAt, o.MedicineId;

        COMMIT;

        SELECT 'Historico sintetico inserido.' AS resultado,
               COUNT(*) AS saidas,
               COUNT(DISTINCT DATE(CreatedAt)) AS dias,
               ROUND(COUNT(*) / COUNT(DISTINCT DATE(CreatedAt)), 2) AS mediaSaidasPorDia,
               MIN(DATE(CreatedAt)) AS primeiraData,
               MAX(DATE(CreatedAt)) AS ultimaData
        FROM movimentacao
        WHERE LEFT(Reason, CHAR_LENGTH(v_marker)) = v_marker
          AND Type = 'SAIDA';
    END IF;

    DROP TEMPORARY TABLE IF EXISTS tmp_forecast_outputs;
    DROP TEMPORARY TABLE IF EXISTS tmp_forecast_medicine_lots;
END$$

CALL SeedSyntheticForecastHistory()$$
DROP PROCEDURE SeedSyntheticForecastHistory$$

DELIMITER ;
