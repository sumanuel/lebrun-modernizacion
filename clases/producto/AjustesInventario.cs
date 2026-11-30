using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using MySql.Data.MySqlClient;
using lebrun.clasesData;

namespace lebrun.clases.producto
{
    // Datos de un producto para registrarle un ajuste.
    class ProductoAjuste
    {
        public string Codigo, Descripcion, Estado, TipoIva, Unidad;
        public bool TieneExistencias;     // tiene su registro en adminv2
        public int Unidades;
        public decimal Factor, Existencia, CostoPromedio;
    }

    class LineaAjuste
    {
        public string Codigo, Descripcion, Transaccion, TransaccionDescripcion, Unidad;
        public decimal Cantidad, Costo;

        public decimal Total
        {
            get { return Math.Round(Cantidad * Costo, 2, MidpointRounding.AwayFromZero); }
        }
    }

    class DocumentoAjuste
    {
        public string Numero, Comentario1 = "", Comentario2 = "", CentroCosto, Trabajador, Sucursal = "";
        public DateTime Fecha = DateTime.Today;
        public readonly List<LineaAjuste> Lineas = new List<LineaAjuste>();
    }

    // El mensaje esta escrito para el usuario: el ajuste no se puede registrar.
    class AjusteNoPermitido : Exception
    {
        public AjusteNoPermitido(string mensaje) : base(mensaje) { }
    }

    // Entradas y Salidas de Inventario, igual que en ModelSoft: la cabecera va en admdocmov, las lineas en adminvmov (tipo de documento DINV) y la
    // cantidad se suma (E001) o se resta (S001) en adminv2.existencia. No usa ni cambia adminv2.pedido ni los costos del producto.
    // Un ajuste se graba completo en una sola transaccion, o no se graba nada. No se modifica ni se anula: para corregir se registra otro.
    // El numero sale del correlativo DINV de admtipdocpro (ver scripts_bd/entradas_salidas).
    class AjustesInventario
    {
        public const string TipoDocumento = "DINV";
        public const int MaximoLineas = 999;          // adminvmov.mov_item es de tres digitos
        public const int MaximoLista = 200;
        private const string ModuloTraza = "Documentos de Inventario";

        private readonly ConexionBD baseDatos = new ConexionBD();

        // Transacciones que ya se pueden registrar. E000, E002, E003, S000, S002 y S003 quedan para despues.
        private const string TransaccionesDisponibles = "'E001','S001'";

        public static bool EsEntrada(string transaccion)
        {
            return transaccion != null && transaccion.StartsWith("E", StringComparison.Ordinal);
        }

        // ---------------------------------------------------------------- reglas

        // Costo con el que se graba la linea: el costo promedio del producto (pautas del cliente).
        public static decimal CostoDe(decimal costoPromedio)
        {
            return costoPromedio;
        }

        // Motivo por el que no se le puede registrar un ajuste al producto; null si se puede.
        public static string Impedimento(ProductoAjuste producto)
        {
            if (!string.Equals(producto.Estado, "Activo", StringComparison.OrdinalIgnoreCase))
            {
                return "El producto no está activo.";
            }
            if (!producto.TieneExistencias)
            {
                return "El producto no tiene registro de existencias.";
            }
            if (producto.Unidades == 0)
            {
                return "El producto no tiene unidad de medida.";
            }
            if (producto.Unidades > 1 || producto.Factor != 1m)
            {
                return "El producto tiene una unidad de medida con factor distinto de 1: esta pantalla todavía no lo maneja.";
            }
            if (CostoDe(producto.CostoPromedio) <= 0m)
            {
                return "El producto no tiene costo promedio.";
            }
            return null;
        }

        // Existencia que quedaria despues de las lineas ya anotadas de ese producto.
        public static decimal Disponible(ProductoAjuste producto, IEnumerable<LineaAjuste> lineas)
        {
            decimal disponible = producto.Existencia;
            foreach (LineaAjuste linea in lineas)
            {
                if (linea.Codigo == producto.Codigo)
                {
                    disponible += EsEntrada(linea.Transaccion) ? linea.Cantidad : -linea.Cantidad;
                }
            }
            return disponible;
        }

        // ---------------------------------------------------------------- consultas

        // Las consultas no usan ConexionBD.fDataTable porque esa devuelve una tabla vacia cuando falla: aqui el error tiene que llegar a la pantalla.
        private DataTable Leer(string sql, params object[] pares)
        {
            DataTable tabla = new DataTable();
            baseDatos.ejecutarTransaccion((conexion, transaccion) =>
            {
                using (MySqlCommand comando = Comando(conexion, transaccion, sql, pares))
                using (MySqlDataAdapter adaptador = new MySqlDataAdapter(comando))
                {
                    adaptador.Fill(tabla);
                }
            });
            return tabla;
        }

        public DataTable Transacciones()
        {
            return Leer("SELECT tab_codigo, tab_descri, CONCAT(tab_codigo, ' ', tab_descri) AS texto FROM adminvtran WHERE tab_codigo IN (" +
                        TransaccionesDisponibles + ") ORDER BY tab_codigo");
        }

        private const string SqlProducto =
            "SELECT i.inv_codigo, i.inv_descri, i.inv_estado, i.inv_iva, i2.inv2_codigo, i2.existencia, i2.cost_prom " +
            "FROM adminv i LEFT JOIN adminv2 i2 ON i2.inv2_codigo = i.inv_codigo WHERE i.inv_codigo = @codigo";

        private const string SqlUnidades = "SELECT ime_undmed, ime_cantid FROM adminvmed WHERE ime_codigo = @codigo";

        private static ProductoAjuste ArmarProducto(DataTable datos, DataTable unidades)
        {
            if (datos.Rows.Count == 0)
            {
                return null;
            }
            DataRow r = datos.Rows[0];
            ProductoAjuste producto = new ProductoAjuste();
            producto.Codigo = Convert.ToString(r["inv_codigo"]).Trim();
            producto.Descripcion = Convert.ToString(r["inv_descri"]).Trim();
            producto.Estado = Convert.ToString(r["inv_estado"]).Trim();
            producto.TipoIva = Convert.ToString(r["inv_iva"]).Trim();
            producto.TieneExistencias = r["inv2_codigo"] != DBNull.Value;
            producto.Existencia = Numero(r["existencia"]);
            producto.CostoPromedio = Numero(r["cost_prom"]);
            producto.Unidades = unidades.Rows.Count;
            if (unidades.Rows.Count > 0)
            {
                producto.Unidad = Convert.ToString(unidades.Rows[0]["ime_undmed"]).Trim();
                producto.Factor = Numero(unidades.Rows[0]["ime_cantid"]);
            }
            return producto;
        }

        // null si el codigo no existe.
        public ProductoAjuste Producto(string codigo)
        {
            return ArmarProducto(Leer(SqlProducto, "@codigo", codigo), Leer(SqlUnidades, "@codigo", codigo));
        }

        public DataTable CentrosDeCosto()
        {
            return Leer("SELECT cc_codigo AS codigo, cc_descri AS nombre FROM admcentrocostos ORDER BY cc_codigo");
        }

        // Los activos primero.
        public DataTable Trabajadores()
        {
            return Leer("SELECT tra_codigo AS codigo, tra_nombre AS nombre, tra_estatus AS estado FROM admtrabajador " +
                        "ORDER BY (tra_estatus = 'Activo') DESC, tra_nombre");
        }

        // null si el codigo no existe.
        public string NombreCentroDeCosto(string codigo)
        {
            DataTable t = Leer("SELECT cc_descri FROM admcentrocostos WHERE cc_codigo = @codigo", "@codigo", codigo);
            return t.Rows.Count > 0 ? Convert.ToString(t.Rows[0][0]).Trim() : null;
        }

        public string NombreTrabajador(string codigo)
        {
            DataTable t = Leer("SELECT tra_nombre FROM admtrabajador WHERE tra_codigo = @codigo", "@codigo", codigo);
            return t.Rows.Count > 0 ? Convert.ToString(t.Rows[0][0]).Trim() : null;
        }

        // El centro de costo y el trabajador del ultimo ajuste, para proponerlos en el siguiente ("" si no hay ninguno).
        public void UltimoCentroYTrabajador(out string centro, out string trabajador)
        {
            DataTable t = Leer("SELECT doc_cencos, doc_personal FROM admdocmov ORDER BY doc_numero DESC LIMIT 1");
            centro = t.Rows.Count > 0 ? Convert.ToString(t.Rows[0]["doc_cencos"]).Trim() : "";
            trabajador = t.Rows.Count > 0 ? Convert.ToString(t.Rows[0]["doc_personal"]).Trim() : "";
        }

        private const string SqlCorrelativo = "SELECT tdc_correlativo FROM admtipdocpro WHERE tdc_tipo = 'DINV'";
        private const string SqlUltimoDocumento = "SELECT doc_numero FROM admdocmov ORDER BY doc_numero DESC LIMIT 1";

        // El siguiente al mayor entre el correlativo y el ultimo ajuste registrado: ModelSoft numera con el ultimo mas uno y no mueve el correlativo,
        // asi que mientras se usen los dos programas el correlativo solo puede quedar atras.
        private static string Siguiente(object correlativo, object ultimoDocumento)
        {
            long numero = Math.Max(Entero(correlativo, "El correlativo DINV"), Entero(ultimoDocumento, "El último número de ajuste")) + 1;
            return numero.ToString("D12", CultureInfo.InvariantCulture);
        }

        private static long Entero(object valor, string nombre)
        {
            string texto = valor == null || valor == DBNull.Value ? "" : Convert.ToString(valor).Trim();
            if (texto.Length == 0)
            {
                return 0;
            }
            long numero;
            if (!long.TryParse(texto, NumberStyles.None, CultureInfo.InvariantCulture, out numero))
            {
                throw new AjusteNoPermitido(nombre + " no es un número válido: " + texto);
            }
            return numero;
        }

        private static AjusteNoPermitido SinCorrelativo()
        {
            return new AjusteNoPermitido("Falta el correlativo DINV de los ajustes en la base de datos.\n\n" +
                "Hay que ejecutar el script scripts_bd\\entradas_salidas\\Implementar\\01_correlativo_ajustes.sql.");
        }

        // Numero que le tocaria a un ajuste nuevo. El definitivo se asigna al grabar.
        public string NumeroProbable()
        {
            DataTable correlativo = Leer(SqlCorrelativo);
            if (correlativo.Rows.Count == 0)
            {
                throw SinCorrelativo();
            }
            DataTable ultimo = Leer(SqlUltimoDocumento);
            return Siguiente(correlativo.Rows[0][0], ultimo.Rows.Count > 0 ? ultimo.Rows[0][0] : null);
        }

        // Los ajustes mas recientes. numero: ese ajuste. comentario: los que contienen ese texto en cualquiera de los dos comentarios.
        public DataTable Listar(string numero, string comentario)
        {
            string filtro = "";
            if (!string.IsNullOrEmpty(numero))
            {
                filtro = " WHERE doc_numero = @numero";
            }
            else if (!string.IsNullOrEmpty(comentario))
            {
                filtro = " WHERE CONCAT(IFNULL(doc_coment1, ''), ' ', IFNULL(doc_coment2, '')) LIKE @comentario";
            }
            string parecido = "%" + (comentario ?? "").Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            return Leer("SELECT doc_numero AS numero, doc_fecha AS fecha, IFNULL(doc_coment1, '') AS comentario1, IFNULL(doc_coment2, '') AS comentario2, " +
                        "IF(doc_estado = '1', 'Activo', 'Anulado') AS estado FROM admdocmov" + filtro +
                        " ORDER BY doc_numero DESC LIMIT " + (MaximoLista + 1),
                        "@numero", (numero ?? "").PadLeft(12, '0'), "@comentario", parecido);
        }

        // Lineas de un ajuste en el orden en que se anotaron, para el comprobante.
        public DataTable Lineas(string numero)
        {
            return Leer("SELECT v.mov_codalm AS almacen, v.mov_codtra AS transaccion, v.mov_codigo AS codigo, IFNULL(i.inv_descri, '') AS descripcion, " +
                        "v.mov_cant AS cantidad, v.mov_costo AS costo, v.mov_total AS total, v.mov_codsuc AS sucursal " +
                        "FROM adminvmov v LEFT JOIN adminv i ON i.inv_codigo = v.mov_codigo " +
                        "WHERE v.mov_docume = @numero AND v.mov_tipdoc = 'DINV' ORDER BY v.mov_item", "@numero", numero);
        }

        public string NombreSucursal(string codigo)
        {
            DataTable t = Leer("SELECT suc_descri FROM admsucursal WHERE suc_codigo = @codigo", "@codigo", codigo ?? "");
            return t.Rows.Count > 0 ? Convert.ToString(t.Rows[0][0]).Trim() : "";
        }

        // ---------------------------------------------------------------- grabacion

        // Graba el ajuste completo y devuelve su numero. Si algo falla no queda nada grabado y la excepcion llega a quien llama.
        // Los costos de documento.Lineas quedan con el valor grabado (el costo promedio del producto en ese momento).
        public string Grabar(DocumentoAjuste documento, string usuario, string ip)
        {
            if (documento.Lineas.Count == 0)
            {
                throw new AjusteNoPermitido("El ajuste no tiene productos.");
            }
            if (documento.Lineas.Count > MaximoLineas)
            {
                throw new AjusteNoPermitido("Un ajuste admite como máximo " + MaximoLineas + " líneas.");
            }

            string numero = null;
            string sucursal = "";
            decimal[] costos = new decimal[documento.Lineas.Count];

            baseDatos.ejecutarTransaccion((conexion, transaccion) =>
            {
                // El bloqueo de la fila del correlativo hace que dos equipos no graben a la vez: el segundo espera al primero.
                DataTable correlativo = Consultar(conexion, transaccion, SqlCorrelativo + " FOR UPDATE");
                if (correlativo.Rows.Count == 0)
                {
                    throw SinCorrelativo();
                }
                DataTable ultimo = Consultar(conexion, transaccion, SqlUltimoDocumento + " FOR UPDATE");
                numero = Siguiente(correlativo.Rows[0][0], ultimo.Rows.Count > 0 ? ultimo.Rows[0][0] : null);

                DataTable almacen = Consultar(conexion, transaccion, "SELECT alm_codigo, alm_codsuc FROM admalmacenes ORDER BY alm_codigo LIMIT 1");
                if (almacen.Rows.Count == 0)
                {
                    throw new AjusteNoPermitido("No hay ningún almacén registrado.");
                }
                string codigoAlmacen = Convert.ToString(almacen.Rows[0]["alm_codigo"]).Trim();
                sucursal = Convert.ToString(almacen.Rows[0]["alm_codsuc"]).Trim();

                Ejecutar(conexion, transaccion,
                    "INSERT INTO admdocmov(doc_numero,doc_fecha,doc_coment1,doc_coment2,doc_cencos,doc_personal,doc_sucu,doc_contab,doc_estado) " +
                    "VALUES(@numero,@fecha,@comentario1,@comentario2,@centro,@trabajador,@sucursal,'0','1')",
                    "@numero", numero, "@fecha", documento.Fecha.Date, "@comentario1", documento.Comentario1, "@comentario2", documento.Comentario2,
                    "@centro", documento.CentroCosto, "@trabajador", documento.Trabajador, "@sucursal", sucursal);

                DateTime ahora = DateTime.Now;
                string hora = ahora.ToString("hh:mm:ss", CultureInfo.InvariantCulture) + (ahora.Hour < 12 ? " a.m." : " p.m.");

                for (int i = 0; i < documento.Lineas.Count; i++)
                {
                    LineaAjuste linea = documento.Lineas[i];
                    if (linea.Cantidad <= 0m)
                    {
                        throw new AjusteNoPermitido("La cantidad del producto " + linea.Codigo + " debe ser mayor que cero.");
                    }
                    if (TransaccionesDisponibles.IndexOf("'" + linea.Transaccion + "'", StringComparison.Ordinal) < 0)
                    {
                        throw new AjusteNoPermitido("La transacción " + linea.Transaccion + " todavía no se puede registrar en esta pantalla.");
                    }

                    // se lee otra vez, ya bloqueado: pudo cambiar desde que se anoto la linea (una venta, otro ajuste)
                    ProductoAjuste producto = ArmarProducto(Consultar(conexion, transaccion, SqlProducto + " FOR UPDATE", "@codigo", linea.Codigo),
                                                            Consultar(conexion, transaccion, SqlUnidades, "@codigo", linea.Codigo));
                    string impedimento = producto == null ? "El producto no existe." : Impedimento(producto);
                    if (impedimento != null)
                    {
                        throw new AjusteNoPermitido("Producto " + linea.Codigo + ": " + impedimento);
                    }

                    bool entrada = EsEntrada(linea.Transaccion);
                    // la salida solo se aplica si la existencia alcanza en el momento de restarla
                    int filas = Ejecutar(conexion, transaccion,
                        "UPDATE adminv2 SET existencia = existencia " + (entrada ? "+" : "-") + " @cantidad, fec_ult_aju = @fecha, " +
                        "ult_refer_aju = @numero, ult_cant_aju = @cantidad WHERE inv2_codigo = @codigo" +
                        (entrada ? "" : " AND existencia >= @cantidad"),
                        "@cantidad", linea.Cantidad, "@fecha", documento.Fecha.Date, "@numero", numero, "@codigo", linea.Codigo);
                    if (filas != 1)
                    {
                        throw new AjusteNoPermitido("No hay existencia suficiente del producto " + linea.Codigo + " " + producto.Descripcion +
                            ": hay " + producto.Existencia.ToString("0.##") + " y la salida es de " + linea.Cantidad.ToString("0.##") + ".");
                    }

                    decimal costo = CostoDe(producto.CostoPromedio);
                    costos[i] = costo;
                    decimal total = Math.Round(linea.Cantidad * costo, 2, MidpointRounding.AwayFromZero);
                    string signo = entrada ? "1" : "-1";

                    Ejecutar(conexion, transaccion,
                        "INSERT INTO adminvmov(mov_docaso,mov_tipoaso,mov_cencos,mov_codalm,mov_cdcomp,mov_codcta,mov_codigo,mov_codsuc,mov_codtra," +
                        "mov_vendedor,mov_docume,mov_hora,mov_item,mov_itemaso,mov_itemcomp,mov_lista,mov_lote,mov_tipdoc,mov_desc3,mov_ivatip,mov_tipo," +
                        "mov_undmed,mov_usuario,mov_fechven,mov_fecha,mov_bandas,mov_cant,mov_contab,mov_costo,mov_cxund,mov_desc,mov_expendio,mov_export," +
                        "mov_fisico,mov_import,mov_otimp,mov_impprodu,mov_invact,mov_iva,mov_logico,mov_mtocom,mov_desc2,mov_memo,mov_precio,mov_total," +
                        "mov_talla,mov_color,mov_arancel,mov_kilos,mov_impuesto,mov_cosmon,mov_totalmon,mov_precio_ini,mov_porciva) VALUES(" +
                        "' ','',@centro,@almacen,' ',' ',@codigo,@sucursal,@transaccion," +
                        "' ',@numero,@hora,@item,' ',' ','','','DINV',0,@iva,'I'," +
                        "@unidad,@usuario,@fecha,@fecha,0,@cantidad,@signo,@costo,1,0,0,0," +
                        "@signo,0,0,0,'1',0,@signo,0,0,' ',0,@total," +
                        "'','',0,0,0,@costo,@total,0,0)",
                        "@centro", documento.CentroCosto, "@almacen", codigoAlmacen, "@codigo", linea.Codigo, "@sucursal", sucursal,
                        "@transaccion", linea.Transaccion, "@numero", numero, "@hora", hora,
                        "@item", (i + 1).ToString("000", CultureInfo.InvariantCulture), "@iva", producto.TipoIva, "@unidad", producto.Unidad,
                        "@usuario", usuario, "@fecha", documento.Fecha.Date, "@cantidad", linea.Cantidad, "@signo", signo, "@costo", costo,
                        "@total", total);
                }

                Ejecutar(conexion, transaccion, "UPDATE admtipdocpro SET tdc_correlativo = @numero WHERE tdc_tipo = 'DINV'", "@numero", numero);

                Ejecutar(conexion, transaccion,
                    "INSERT INTO admtrazausuario(trz_codusu,trz_ip,trz_modulo,trz_accion,trz_fchreg,trz_hora,trz_codigo) " +
                    "VALUES(@usuario,@ip,@modulo,'Agre',@fecha,@hora,@numero)",
                    "@usuario", usuario, "@ip", ip, "@modulo", ModuloTraza, "@fecha", DateTime.Today,
                    "@hora", hora, "@numero", numero);
            });

            // solo si todo se grabo
            documento.Numero = numero;
            documento.Sucursal = sucursal;
            for (int i = 0; i < costos.Length; i++)
            {
                documento.Lineas[i].Costo = costos[i];
            }
            return numero;
        }

        // ---------------------------------------------------------------- apoyo

        private static decimal Numero(object valor)
        {
            return valor == null || valor == DBNull.Value ? 0m : Convert.ToDecimal(valor);
        }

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

        private static DataTable Consultar(MySqlConnection conexion, MySqlTransaction transaccion, string sql, params object[] pares)
        {
            DataTable tabla = new DataTable();
            using (MySqlCommand comando = Comando(conexion, transaccion, sql, pares))
            using (MySqlDataAdapter adaptador = new MySqlDataAdapter(comando))
            {
                adaptador.Fill(tabla);
            }
            return tabla;
        }
    }
}
