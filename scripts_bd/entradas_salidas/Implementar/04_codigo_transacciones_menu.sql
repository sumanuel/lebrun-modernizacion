-- Codigo de Transacciones: pantalla para activar o desactivar las transacciones de inventario.
-- Asigna la pantalla a la opcion Inventario > Fichero > Codigo de Transacciones, que estaba sin pantalla.
-- Los perfiles que la ven son los que ya la tenian activa en el mapa de menu (sysconf.confmapamenu); a los demas se les da acceso desde la pantalla de perfiles.
-- Se puede repetir: solo completa la ruta si esta vacia. Revertir con Revertir/04_codigo_transacciones_menu_revertir.sql.
USE sysconf;

UPDATE conf_menu SET menu_ruta = 'lebrun.formularios.productos.lbxCodigosTransaccion'
 WHERE menu_padre = 'Inventario' AND menu_subpadre = 'Fichero' AND menu_hijo = 'Codigo de Transacciones'
   AND (menu_ruta IS NULL OR menu_ruta IN ('', 'NULL', '(NULL)'));

-- Resultado: la opcion debe mostrar su ruta
SELECT idMenu, menu_padre, menu_subpadre, menu_hijo, menu_ruta FROM conf_menu
 WHERE menu_padre = 'Inventario' AND menu_subpadre = 'Fichero' AND menu_hijo = 'Codigo de Transacciones';
