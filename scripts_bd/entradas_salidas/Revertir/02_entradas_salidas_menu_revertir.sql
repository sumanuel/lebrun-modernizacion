-- Revierte 02_entradas_salidas_menu.sql: la opcion Inventario > Transacciones > Entradas y Salidas vuelve a quedar sin pantalla.
USE sysconf;

UPDATE conf_menu SET menu_ruta = NULL
 WHERE menu_padre = 'Inventario' AND menu_subpadre = 'Transacciones' AND menu_hijo = 'Entradas y Salidas'
   AND menu_ruta = 'lebrun.formularios.productos.lbxEntradasSalidas';

SELECT idMenu, menu_hijo, menu_ruta FROM conf_menu
 WHERE menu_padre = 'Inventario' AND menu_subpadre = 'Transacciones' AND menu_hijo = 'Entradas y Salidas';
