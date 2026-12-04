-- Revierte 05_transacciones_correccion_costo.sql: quita E004 y E005, salvo que ya tengan movimientos registrados (se perderia su descripcion).
USE sisadm;

DELETE FROM adminvtran
 WHERE tab_codigo IN ('E004', 'E005')
   AND NOT EXISTS (SELECT 1 FROM adminvmov WHERE adminvmov.mov_tipdoc = 'DINV' AND adminvmov.mov_codtra = adminvtran.tab_codigo);

SELECT tab_codigo, tab_descri AS quedan_por_tener_movimientos FROM adminvtran WHERE tab_codigo IN ('E004', 'E005');
