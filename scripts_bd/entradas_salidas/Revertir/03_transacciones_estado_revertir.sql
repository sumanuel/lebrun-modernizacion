-- Revierte 03_transacciones_estado.sql: borra la tabla de estados; todas las transacciones vuelven a estar disponibles.
-- La version nueva del programa necesita esta tabla: revertir solo si tambien se vuelve a la version anterior.
USE sisadm;

DROP TABLE IF EXISTS adminvtran_estado;

SELECT COUNT(*) AS tablas FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = 'adminvtran_estado';
