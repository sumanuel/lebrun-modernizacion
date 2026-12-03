-- Entradas y Salidas de Inventario: activar o desactivar transacciones.
-- Crea adminvtran_estado, que dice cuales transacciones de adminvtran estan desactivadas en esta base (una base por empresa).
-- Una transaccion que no tiene fila esta ACTIVA: al crear la tabla no cambia nada.
-- No se agrega la columna a adminvtran a proposito: la pantalla "Codigo de Transacciones" de ModelSoft graba esa tabla recorriendo todas sus
-- columnas con tres casillas, y con una columna mas falla.
-- Se puede repetir. Compatible con MySQL 5.5 y MariaDB. Revertir con Revertir/03_transacciones_estado_revertir.sql.
USE sisadm;

CREATE TABLE IF NOT EXISTS adminvtran_estado (
  tab_codigo  CHAR(4) NOT NULL,
  tab_estatus CHAR(1) NOT NULL DEFAULT '1' COMMENT '1 activa, 0 desactivada',
  PRIMARY KEY (tab_codigo)
) ENGINE=InnoDB DEFAULT CHARSET=latin1 COLLATE=latin1_swedish_ci;

-- Resultado: las transacciones y su estado
SELECT t.tab_codigo, t.tab_descri, IF(IFNULL(e.tab_estatus, '1') = '1', 'Activa', 'Desactivada') AS estado
  FROM adminvtran t LEFT JOIN adminvtran_estado e ON e.tab_codigo = t.tab_codigo
 ORDER BY t.tab_codigo;
