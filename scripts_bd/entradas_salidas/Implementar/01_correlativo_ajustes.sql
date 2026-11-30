-- Entradas y Salidas de Inventario: correlativo de los ajustes.
-- Crea en admtipdocpro la fila DINV con el correlativo igual al ultimo numero de ajuste registrado (admdocmov): la pantalla nueva numera a partir de ahi.
-- La fila queda sin codigo e inactiva para que no aparezca en las listas de tipos de documento de proveedor. Las demas columnas llevan los mismos
-- valores que otra fila inactiva (NREC), para que ningun programa encuentre columnas vacias (NULL).
-- Se puede repetir: no duplica la fila y solo adelanta el correlativo si hay ajustes con un numero mayor. Revertir con Revertir/01_correlativo_ajustes_revertir.sql.
USE sisadm;

INSERT INTO admtipdocpro (tdc_codigo, tdc_tipo, tdc_descri, tdc_correlativo, tdc_estatus, tdc_cxp, tdc_codcta, tdc_reporte, tdc_tralib, tdc_tippre,
       tdc_fechaact, tdc_horaact, tdc_almacen, tdc_autonum, tdc_conaut, tdc_contab, tdc_edtdoc, tdc_fisici, tdc_logico, tdc_contable, tdc_iva,
       tdc_libcom, tdc_itemcta, tdc_mnuotr, tdc_moneda, tdc_numedt, tdc_pagos, tdc_presup, tdc_produc, tdc_reqapr, tdc_regfis, tdc_ret, tdc_rti,
       tdc_revlor, tdc_invact, tdc_usu1, tdc_usu2, tdc_usu3, tdc_numeroini, tdc_reqgasto, tdc_auxiliar)
SELECT '', 'DINV', 'Entradas y Salidas de Inventario', '000000000000', '0', '0', '', '', '', '',
       CURDATE(), '', '1', '1', '0', '0', '1', '1', '1', '0', '0',
       '0', '0', '0', '0', '1', '1', '0', '1', '0', '0', '0', '0',
       '0', '1', '', '', '', '000000000000000', '0', ''
  FROM DUAL
 WHERE NOT EXISTS (SELECT 1 FROM admtipdocpro WHERE tdc_tipo = 'DINV');

UPDATE admtipdocpro t, (SELECT IFNULL(MAX(doc_numero), '000000000000') AS ultimo FROM admdocmov) u
   SET t.tdc_correlativo = u.ultimo
 WHERE t.tdc_tipo = 'DINV' AND CAST(t.tdc_correlativo AS UNSIGNED) < CAST(u.ultimo AS UNSIGNED);

-- Resultado: la fila DINV, y el ultimo numero de ajuste registrado (deben coincidir)
SELECT t.tdc_tipo, t.tdc_descri, t.tdc_correlativo, t.tdc_estatus, (SELECT MAX(doc_numero) FROM admdocmov) AS ultimo_ajuste
  FROM admtipdocpro t WHERE t.tdc_tipo = 'DINV';
