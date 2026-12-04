-- Entradas y Salidas de Inventario: transacciones para corregir costos.
-- E004 corrige el ultimo costo (adminv2.ult_costo) y E005 el costo promedio (adminv2.cost_prom). No llevan cantidad y piden clave de supervisor.
-- ModelSoft lista todos los codigos de adminvtran: alli tambien apareceran, pero no deben usarse (las trataria como una entrada de cantidades).
-- Se puede repetir: si el codigo ya existe no se toca. Compatible con MySQL 5.5 y MariaDB.
-- Revertir con Revertir/05_transacciones_correccion_costo_revertir.sql.
USE sisadm;

INSERT IGNORE INTO adminvtran (tab_codigo, tab_descri, tab_cuenta) VALUES
  ('E004', 'Correccion de Ultimo Costo', '99.99.99.99'),
  ('E005', 'Correccion de Costo Promedio', '99.99.99.99');

-- Resultado
SELECT tab_codigo, tab_descri FROM adminvtran WHERE tab_codigo IN ('E004', 'E005') ORDER BY tab_codigo;
