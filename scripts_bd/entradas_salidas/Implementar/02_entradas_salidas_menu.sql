-- Entradas y Salidas de Inventario: pantalla nueva en el menu.
-- Asigna la pantalla a la opcion Inventario > Transacciones > Entradas y Salidas, que estaba sin pantalla.
-- Los perfiles que la ven son los que ya la tenian activa en el mapa de menu (sysconf.confmapamenu); a los demas se les da acceso desde la pantalla de perfiles.
-- Se puede repetir: solo completa la ruta si esta vacia. Revertir con Revertir/02_entradas_salidas_menu_revertir.sql.
USE sysconf;

UPDATE conf_menu SET menu_ruta = 'lebrun.formularios.productos.lbxEntradasSalidas'
 WHERE menu_padre = 'Inventario' AND menu_subpadre = 'Transacciones' AND menu_hijo = 'Entradas y Salidas'
   AND (menu_ruta IS NULL OR menu_ruta IN ('', 'NULL', '(NULL)'));

-- Resultado: la opcion debe mostrar su ruta
SELECT idMenu, menu_padre, menu_subpadre, menu_hijo, menu_ruta FROM conf_menu
 WHERE menu_padre = 'Inventario' AND menu_subpadre = 'Transacciones' AND menu_hijo = 'Entradas y Salidas';
