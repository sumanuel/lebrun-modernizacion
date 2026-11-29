using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace lebrun.clases.producto
{
    // Datos de la ficha tal como se graban en adminv (los decimales llegan escritos con punto).
    class FichaProducto
    {
        public string Codigo, Descripcion, Categoria, SubCategoria, Editable, Estado, Iva, Procedencia, Arancel, CodigoFabricante;
        public string Observacion1, Observacion2, Observacion3;
        public string Contenido, Capacidad, PorcentajeDescuento, ComisionVenta, ComisionCobranza;
        public string ExistenciaMaxima, ExistenciaMinima, Garantia, Volumen, Alto, Ancho;
    }

    // Escrituras de la ficha de producto. Cada una va en una sola transaccion (se graba completa o no se graba nada) y los datos van
    // como parametros. Si algo falla, el error llega a la pantalla para que avise y no de la operacion por hecha.
    partial class Productos
    {
        private static MySqlCommand Comando(MySqlConnection conexion, MySqlTransaction transaccion, string sql, object[] pares)
        {
            MySqlCommand comando = new MySqlCommand(sql, conexion, transaccion);

            for (int i = 0; i < pares.Length; i += 2)
            {
                comando.Parameters.AddWithValue((string)pares[i], pares[i + 1] ?? "");
            }

            return comando;
        }

        private static int Ejecutar(MySqlConnection conexion, MySqlTransaction transaccion, string sql, params object[] pares)
        {
            using (MySqlCommand comando = Comando(conexion, transaccion, sql, pares))
            {
                return comando.ExecuteNonQuery();
            }
        }

        private static object[] DatosFicha(FichaProducto ficha)
        {
            return new object[]
            {
                "@codigo", ficha.Codigo, "@descripcion", ficha.Descripcion, "@grupo", ficha.Categoria, "@subgrupo", ficha.SubCategoria,
                "@editar", ficha.Editable, "@estado", ficha.Estado, "@iva", ficha.Iva, "@procedencia", ficha.Procedencia,
                "@arancel", ficha.Arancel, "@fabricante", ficha.CodigoFabricante, "@obs1", ficha.Observacion1, "@obs2", ficha.Observacion2,
                "@obs3", ficha.Observacion3, "@contenido", ficha.Contenido, "@capacidad", ficha.Capacidad,
                "@descuento", ficha.PorcentajeDescuento, "@comVenta", ficha.ComisionVenta, "@comCobranza", ficha.ComisionCobranza,
                "@exMax", ficha.ExistenciaMaxima, "@exMin", ficha.ExistenciaMinima, "@garantia", ficha.Garantia,
                "@volumen", ficha.Volumen, "@alto", ficha.Alto, "@ancho", ficha.Ancho, "@creado", DateTime.Today
            };
        }

        private static void RegistrarTraza(MySqlConnection conexion, MySqlTransaction transaccion, string usuario, string ip,
            string modulo, string accion, string codigo)
        {
            Ejecutar(conexion, transaccion,
                "INSERT INTO admtrazausuario(trz_codusu,trz_ip,trz_modulo,trz_accion,trz_fchreg,trz_hora,trz_codigo) " +
                "VALUES(@usuario,@ip,@modulo,@accion,@fecha,@hora,@codigo)",
                "@usuario", usuario, "@ip", ip, "@modulo", modulo, "@accion", accion, "@fecha", DateTime.Today,
                "@hora", DateTime.Now.ToString("hh:mm:ss tt"), "@codigo", codigo);
        }

        // Alta completa: ficha, existencias en cero, proveedor principal y traza del usuario.
        // Si el codigo ya existe, la clave de adminv rechaza la primera sentencia y no se toca el producto que ya estaba.
        public void CrearProducto(FichaProducto ficha, string proveedor, string pais, string moneda, string usuario, string ip, string modulo)
        {
            dataBaseConection.ejecutarTransaccion((conexion, transaccion) =>
            {
                Ejecutar(conexion, transaccion,
                    "INSERT INTO adminv(inv_codigo,inv_descri,inv_codmarca,inv_grupo,inv_subgru,inv_divisi,inv_editar,inv_estado,inv_imag," +
                    "inv_imppat,inv_iva,inv_metcos,inv_observ,inv_obse,inv_obser,inv_proced,inv_promo,inv_reqmed,inv_peso,inv_utiliz," +
                    "inv_fechacre,inv_capaci,inv_comision,inv_cosfob,inv_cosmer,inv_exismax,inv_exismin,inv_grados,inv_imppvp,inv_garantia," +
                    "inv_memo,inv_porarancel,inv_pordesc,inv_impexp,inv_impfab,inv_volumen,inv_alto,inv_ancho,inv_comcob,inv_arancel," +
                    "inv_codfab,inv_pordesc2,inv_pordesc3) VALUES(@codigo,@descripcion,'000001',@grupo,@subgrupo,'000001',@editar,@estado,''," +
                    "'0001',@iva,'Promedio',@obs1,@obs2,@obs3,@procedencia,'No','Si','0','Venta'," +
                    "@creado,@capacidad,@comVenta,'0.00000','0.00',@exMax,@exMin,@contenido,'No',@garantia," +
                    "'','0.00',@descuento,'0.00','0.00',@volumen,@alto,@ancho,@comCobranza,@arancel," +
                    "@fabricante,'0.00','0.00')", DatosFicha(ficha));

                Ejecutar(conexion, transaccion,
                    "INSERT INTO adminv2(inv2_codigo,cod_moneda,cod_pais,ult_costo,cost_prom,pre_lista2,pre_ext,dcto_prov1,dcto_prov2," +
                    "dcto_prov3,existencia,fec_ult_compra,ult_provee,ult_refer_compra,ult_cant_compra,fec_ult_vent,ult_cliente_vent," +
                    "ult_refer_vent,ult_cant_vent,fec_ult_aju,ult_refer_aju,ult_cant_aju,prefac,pedido,fecha_infreso,inv_ex," +
                    "codigo_Barra,precio_pmvp) VALUES(@codigo,'','','0.00','0.00','0.00','0.00','0.00','0.00','0.00','0.00','1800-01-01'," +
                    "'','','0.00','1800-01-01','','','0.00','1800-01-01','','0.00','0.00','0.00','1800-01-01','1','0','0.00')",
                    "@codigo", ficha.Codigo);

                Ejecutar(conexion, transaccion,
                    "INSERT INTO adminvparam(pin_codigo,pin_proveedor,pin_pais,pin_moneda) VALUES(@codigo,@proveedor,@pais,@moneda)",
                    "@codigo", ficha.Codigo, "@proveedor", proveedor, "@pais", pais, "@moneda", moneda);

                RegistrarTraza(conexion, transaccion, usuario, ip, modulo, "Agre", ficha.Codigo);
            });
        }

        public void GuardarCambios(FichaProducto ficha, string usuario, string ip, string modulo)
        {
            dataBaseConection.ejecutarTransaccion((conexion, transaccion) =>
            {
                int filas = Ejecutar(conexion, transaccion,
                    "UPDATE adminv SET inv_descri=@descripcion,inv_grupo=@grupo,inv_subgru=@subgrupo,inv_editar=@editar," +
                    "inv_pordesc=@descuento,inv_estado=@estado,inv_iva=@iva,inv_observ=@obs1,inv_obse=@obs2,inv_obser=@obs3," +
                    "inv_proced=@procedencia,inv_capaci=@capacidad,inv_comision=@comVenta,inv_exismax=@exMax,inv_exismin=@exMin," +
                    "inv_grados=@contenido,inv_volumen=@volumen,inv_alto=@alto,inv_ancho=@ancho,inv_comcob=@comCobranza," +
                    "inv_arancel=@arancel,inv_codfab=@fabricante,inv_garantia=@garantia WHERE inv_codigo=@codigo", DatosFicha(ficha));

                // El conector cuenta las filas encontradas, aunque no cambien: cero significa que el producto no esta.
                if (filas == 0)
                {
                    throw new InvalidOperationException("No se encontró el producto " + ficha.Codigo + " en la base de datos.");
                }

                RegistrarTraza(conexion, transaccion, usuario, ip, modulo, "Modi", ficha.Codigo);
            });
        }

        // Termina una promocion igual que la pantalla Off: le pone como fin el dia de ayer, asi deja de aplicar y queda en el historial.
        public void TerminarPromocion(string codigo, DataRow promocion, string usuario, string ip, string modulo)
        {
            dataBaseConection.ejecutarTransaccion((conexion, transaccion) =>
            {
                int filas = Ejecutar(conexion, transaccion,
                    "UPDATE admpromociones SET prom_fchfin=DATE_SUB(CURDATE(),INTERVAL 1 DAY) WHERE prom_codigo=@codigo " +
                    "AND prom_lista=@lista AND prom_fchedes=@desde AND prom_fchfin=@hasta AND prom_canreq=@requerida " +
                    "AND prom_cantpro=@otorgada",
                    "@codigo", codigo, "@lista", promocion["prom_lista"], "@desde", promocion["clave_desde"],
                    "@hasta", promocion["clave_hasta"], "@requerida", promocion["prom_canreq"],
                    "@otorgada", promocion["prom_cantpro"]);

                if (filas == 0)
                {
                    throw new InvalidOperationException("No se encontró la promoción en la base de datos.");
                }

                RegistrarTraza(conexion, transaccion, usuario, ip, modulo, "Elim", codigo);
            });
        }

        // Codigo del pais a partir de su nombre; "" si no esta registrado.
        public string CodigoDePais(string nombre)
        {
            DataTable dt = dataBaseConection.fDataTable("SELECT pais_codigo FROM admpais WHERE pais_descri='" +
                MySqlHelper.EscapeString(nombre) + "'");
            dataBaseConection.cerrarConexion();
            return dt.Rows.Count > 0 ? dt.Rows[0]["pais_codigo"].ToString() : "";
        }

        // Nombre del pais y moneda registrados en la ficha del proveedor ("" en lo que no tenga).
        public void PaisYMonedaDeProveedor(string codigo, out string pais, out string moneda)
        {
            DataTable dt = dataBaseConection.fDataTable("SELECT p.pro_divisa,x.pais_descri FROM admproveedor p " +
                "LEFT JOIN admpais x ON x.pais_codigo=p.pro_pais WHERE p.pro_codigo='" + MySqlHelper.EscapeString(codigo) + "'");
            dataBaseConection.cerrarConexion();
            pais = dt.Rows.Count > 0 ? dt.Rows[0]["pais_descri"].ToString() : "";
            moneda = dt.Rows.Count > 0 ? dt.Rows[0]["pro_divisa"].ToString() : "";
        }
    }
}
