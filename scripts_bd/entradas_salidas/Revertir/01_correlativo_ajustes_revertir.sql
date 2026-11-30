-- Revierte 01_correlativo_ajustes.sql: quita la fila DINV de admtipdocpro. Los ajustes ya registrados no se tocan.
USE sisadm;

DELETE FROM admtipdocpro WHERE tdc_tipo = 'DINV' AND tdc_descri = 'Entradas y Salidas de Inventario';

SELECT COUNT(*) AS filas_dinv FROM admtipdocpro WHERE tdc_tipo = 'DINV';
