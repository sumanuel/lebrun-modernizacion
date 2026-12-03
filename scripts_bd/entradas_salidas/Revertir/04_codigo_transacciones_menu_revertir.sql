-- Revierte 04_codigo_transacciones_menu.sql: la opcion Inventario > Fichero > Codigo de Transacciones vuelve a quedar sin pantalla.
USE sysconf;

UPDATE conf_menu SET menu_ruta = NULL
 WHERE menu_padre = 'Inventario' AND menu_subpadre = 'Fichero' AND menu_hijo = 'Codigo de Transacciones'
   AND menu_ruta = 'lebrun.formularios.productos.lbxCodigosTransaccion';

SELECT idMenu, menu_hijo, menu_ruta FROM conf_menu
 WHERE menu_padre = 'Inventario' AND menu_subpadre = 'Fichero' AND menu_hijo = 'Codigo de Transacciones';
