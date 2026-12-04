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
        public decimal Factor, Existencia, Pedido, CostoPromedio, UltimoCosto;

        public ProductoAjuste Copia()
        {
            return (ProductoAjuste)MemberwiseClone();
        }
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
        // datos de la compra: solo cuando el documento tiene lineas E000
        public string Proveedor = "", Factura = "";
        public DateTime FechaFactura = DateTime.Today;
        public string Supervisor = "";      // quien autorizo, cuando el documento corrige costos (E004, E005)
        public readonly List<LineaAjuste> Lineas = new List<LineaAjuste>();
    }

    // El mensaje esta escrito para el usuario: el ajuste no se puede registrar.
    class AjusteNoPermitido : Exception
    {
        public AjusteNoPermitido(string mensaje) : base(mensaje) { }
    }

    // Entradas y Salidas de Inventario, igual que en ModelSoft: la cabecera va en admdocmov y las lineas en adminvmov (tipo de documento DINV).
    //   E000 entra una compra: suma adminv2.existencia con el costo que se escribe, promedia el costo y deja los datos de la ultima compra.
    //   S000 resta existencia (para corregir una entrada mal cargada). No cambia costos.
    //   E001 suma y S001 resta adminv2.existencia (ajustes).
    //   S003 pasa la cantidad de adminv2.existencia a adminv2.pedido y E003 la devuelve de pedido a existencia (pautas del cliente: pedido es lo
    //   que esta en el almacen). Se puede mover todo, nunca mas de lo que hay.
    //   E004 corrige el ultimo costo y E005 el costo promedio: no llevan cantidad, piden la clave de un supervisor y guardan en el movimiento
    //   el costo anterior (mov_precio_ini) y el nuevo (mov_costo).
    // Salvo E000, E004 y E005, las lineas se graban con el costo promedio del producto y no cambian sus costos. Ninguna deja saldos en negativo.
    // Un ajuste se graba completo en una sola transaccion, o no se graba nada. No se modifica ni se anula: para corregir se registra otro.
    // El numero sale del correlativo DINV de admtipdocpro (ver scripts_bd/entradas_salidas).
    class AjustesInventario
    {
        public const string TipoDocumento = "DINV";
        public const int MaximoLineas = 999;          // adminvmov.mov_item es de tres digitos
        public const int MaximoLista = 200;
        private const string ModuloTraza = "Documentos de Inventario";

        private readonly ConexionBD baseDatos = new ConexionBD();

        // Transacciones que ya se pueden registrar. E002 y S002 (transferencia entre almacenes) quedan para despues.
        private const string TransaccionesDisponibles = "'E000','E001','E003','E004','E005','S000','S001','S003'";

        public const string EntradaPorCompra = "E000";
        public const string SalidaInterna = "S000";
        public const string CorreccionUltimoCosto = "E004";
        public const string CorreccionCostoPromedio = "E005";
        // E003 y S003 mueven cantidades entre existencia y pedido.
        public const string BajaDelAlmacen = "E003";      // pedido -> existencia
        public const string SubidaAlAlmacen = "S003";     // existencia -> pedido

        public static bool EsEntrada(string transaccion)
        {
            return transaccion != null && transaccion.StartsWith("E", StringComparison.Ordinal);
        }

        // E004 y E005 cambian un costo y no mueven cantidades.
        public static bool EsCorreccionDeCosto(string transaccion)
        {
            return transaccion == CorreccionUltimoCosto || transaccion == CorreccionCostoPromedio;
        }

        public static bool EsTraslado(string transaccion)
        {
            return transaccion == BajaDelAlmacen || transaccion == SubidaAlAlmacen;
        }

        // Lo que hace la transaccion, en palabras: para la pantalla y la confirmacion.
        public static string Efecto(string transaccion)
        {
            switch (transaccion)
            {
                case EntradaPorCompra: return "suma a existencia y actualiza el costo";
                case CorreccionUltimoCosto: return "corrige el último costo";
                case CorreccionCostoPromedio: return "corrige el costo promedio";
                case BajaDelAlmacen: return "pasa de pedido a existencia";
                case SubidaAlAlmacen: return "pasa de existencia a pedido";
                default: return EsEntrada(transaccion) ? "suma a existencia" : "resta de existencia";
            }
        }

        // Motivo por el que no alcanza el saldo para esa cantidad; null si se puede. existencia y pedido son los saldos antes de la linea.
        public static string FaltaSaldo(string transaccion, decimal existencia, decimal pedido, decimal cantidad)
        {
            if ((transaccion == "S001" || transaccion == SalidaInterna) && cantidad > existencia)
            {
                return "No hay existencia suficiente para la salida: hay " + existencia.ToString("0.##") + " y la salida es de " +
                    cantidad.ToString("0.##") + ".";
            }
            if (!EsTraslado(transaccion))
            {
                return null;
            }
            string origen = transaccion == SubidaAlAlmacen ? "la existencia" : "el pedido";
            decimal hay = transaccion == SubidaAlAlmacen ? existencia : pedido;
            if (hay >= cantidad)
            {
                return null;
            }
            return "No se puede mover " + cantidad.ToString("0.##") + ": " + origen + " es " + hay.ToString("0.##") + ".";
        }

        // ---------------------------------------------------------------- reglas

        // Costo promedio que queda despues de una E000 (formula del cliente):
        // (existencia x costo promedio + cantidad x costo de la compra) / (existencia + cantidad).
        // Con la existencia en negativo no se promedia: queda el costo de la compra.
        public static decimal PromedioConCompra(decimal existencia, decimal costoPromedio, decimal cantidad, decimal costo)
        {
            if (existencia < 0m || existencia + cantidad <= 0m)
            {
                return costo;
            }
            return Math.Round((existencia * costoPromedio + cantidad * costo) / (existencia + cantidad), 2, MidpointRounding.AwayFromZero);
        }

        // Motivo por el que no se le puede registrar un ajuste al producto; null si se puede.
        // transaccion null: todavia no se eligio, asi que no se mira el costo (la E000 no necesita que ya tenga uno).
        public static string Impedimento(ProductoAjuste producto, string transaccion)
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
            if (transaccion != null && transaccion != EntradaPorCompra && !EsCorreccionDeCosto(transaccion) && producto.CostoPromedio <= 0m)
            {
                return "El producto no tiene costo promedio: solo admite una entrada " + EntradaPorCompra + ".";
            }
            return null;
        }

        // Como quedarian la existencia, el pedido y los costos despues de las lineas ya anotadas de ese producto.
        public static ProductoAjuste Proyectado(ProductoAjuste producto, IEnumerable<LineaAjuste> lineas)
        {
            ProductoAjuste queda = producto.Copia();
            foreach (LineaAjuste linea in lineas)
            {
                if (linea.Codigo != producto.Codigo)
                {
                    continue;
                }
                if (linea.Transaccion == CorreccionUltimoCosto)
                {
                    queda.UltimoCosto = linea.Costo;
                    continue;
                }
                if (linea.Transaccion == CorreccionCostoPromedio)
                {
                    queda.CostoPromedio = linea.Costo;
                    continue;
                }
                if (linea.Transaccion == EntradaPorCompra)
                {
                    queda.CostoPromedio = PromedioConCompra(queda.Existencia, queda.CostoPromedio, linea.Cantidad, linea.Costo);
                    queda.UltimoCosto = linea.Costo;
                }
                decimal cambio = EsEntrada(linea.Transaccion) ? linea.Cantidad : -linea.Cantidad;
                queda.Existencia += cambio;
                if (EsTraslado(linea.Transaccion))
                {
                    queda.Pedido -= cambio;
                }
            }
            return queda;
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

        // Transacciones de adminvtran con su estado en esta base (sin fila en adminvtran_estado = activa).
        private const string SqlTransacciones =
            "SELECT t.tab_codigo, t.tab_descri, CONCAT(t.tab_codigo, ' ', t.tab_descri) AS texto, IFNULL(e.tab_estatus, '1') AS estatus " +
            "FROM adminvtran t LEFT JOIN adminvtran_estado e ON e.tab_codigo = t.tab_codigo";

        private static AjusteNoPermitido SinTablaDeEstados()
        {
            return new AjusteNoPermitido("Falta la tabla de estados de las transacciones en la base de datos.\n\n" +
                "Hay que ejecutar el script scripts_bd\\entradas_salidas\\Implementar\\03_transacciones_estado.sql.");
        }

        private DataTable LeerTransacciones(string filtro)
        {
            try
            {
                return Leer(SqlTransacciones + filtro + " ORDER BY t.tab_codigo");
            }
            catch (MySqlException ex)
            {
                if (ex.Number == 1146)      // la tabla no existe
                {
                    throw SinTablaDeEstados();
                }
                throw;
            }
        }

        // Las que se pueden registrar: las que maneja esta pantalla y no estan desactivadas.
        public DataTable Transacciones()
        {
            return LeerTransacciones(" WHERE t.tab_codigo IN (" + TransaccionesDisponibles + ") AND IFNULL(e.tab_estatus, '1') = '1'");
        }

        // Todas, con su estado, para activarlas o desactivarlas.
        public DataTable TransaccionesConEstado()
        {
            return LeerTransacciones("");
        }

        public static bool EstaEnEstaVersion(string transaccion)
        {
            return TransaccionesDisponibles.IndexOf("'" + transaccion + "'", StringComparison.Ordinal) >= 0;
        }

        // cambios: codigo de transaccion -> queda activa. Se graban juntos, con una traza por cada uno.
        public void CambiarEstados(IDictionary<string, bool> cambios, string usuario, string ip)
        {
            baseDatos.ejecutarTransaccion((conexion, transaccion) =>
            {
                DateTime ahora = DateTime.Now;
                string hora = ahora.ToString("hh:mm:ss", CultureInfo.InvariantCulture) + (ahora.Hour < 12 ? " a.m." : " p.m.");
                foreach (KeyValuePair<string, bool> cambio in cambios)
                {
                    Ejecutar(conexion, transaccion,
                        "INSERT INTO adminvtran_estado(tab_codigo,tab_estatus) VALUES(@codigo,@estatus) ON DUPLICATE KEY UPDATE tab_estatus=@estatus",
                        "@codigo", cambio.Key, "@estatus", cambio.Value ? "1" : "0");
                    Ejecutar(conexion, transaccion,
                        "INSERT INTO admtrazausuario(trz_codusu,trz_ip,trz_modulo,trz_accion,trz_fchreg,trz_hora,trz_codigo) " +
                        "VALUES(@usuario,@ip,'Codigo de Transacciones','Modi',@fecha,@hora,@codigo)",
                        "@usuario", usuario, "@ip", ip, "@fecha", DateTime.Today, "@hora", hora,
                        "@codigo", cambio.Key + (cambio.Value ? " activada" : " desactivada"));
                }
            });
        }

        private const string SqlProducto =
            "SELECT i.inv_codigo, i.inv_descri, i.inv_estado, i.inv_iva, i2.inv2_codigo, i2.existencia, i2.pedido, i2.cost_prom, i2.ult_costo " +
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
            producto.Pedido = Numero(r["pedido"]);
            producto.CostoPromedio = Numero(r["cost_prom"]);
            producto.UltimoCosto = Numero(r["ult_costo"]);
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

        // null si el codigo no existe.
        public string NombreProveedor(string codigo)
        {
            DataTable t = Leer("SELECT pro_nombre FROM admproveedor WHERE pro_codigo = @codigo", "@codigo", codigo);
            return t.Rows.Count > 0 ? Convert.ToString(t.Rows[0][0]).Trim() : null;
        }

        // Proveedores que coinciden con lo escrito (codigo, con o sin ceros a la izquierda, RIF o parte del nombre), como en el Informe de Precios.
        // Devuelve hasta maximo + 1 filas, para saber si hay mas. Columnas: pro_codigo, pro_nombre, pro_rif.
        public DataTable BuscarProveedores(string escrito, int maximo)
        {
            string parecido = "%" + escrito.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            const string sinCeros = "TRIM(LEADING '0' FROM pro_codigo) = TRIM(LEADING '0' FROM @texto)";
            return Leer("SELECT pro_codigo, pro_nombre, pro_rif FROM admproveedor WHERE pro_codigo = @texto OR pro_rif = @texto OR " + sinCeros +
                        " OR pro_codigo LIKE @parecido OR pro_rif LIKE @parecido OR pro_nombre LIKE @parecido " +
                        "ORDER BY (pro_codigo = @texto) DESC, (" + sinCeros + ") DESC, pro_nombre LIMIT " + (maximo + 1),
                        "@texto", escrito, "@parecido", parecido);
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
                        "v.mov_cant AS cantidad, v.mov_costo AS costo, v.mov_total AS total, v.mov_codsuc AS sucursal, v.mov_precio_ini AS anterior " +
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
        // Los costos de documento.Lineas quedan con el valor grabado: el escrito en las E000, E004 y E005 y, en las demas, el costo promedio del
        // producto en ese momento.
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

            if (documento.Lineas.Exists(l => l.Transaccion == EntradaPorCompra))
            {
                if (string.IsNullOrWhiteSpace(documento.Proveedor) || NombreProveedor(documento.Proveedor) == null)
                {
                    throw new AjusteNoPermitido("La entrada " + EntradaPorCompra + " necesita un proveedor registrado.");
                }
                if (string.IsNullOrWhiteSpace(documento.Factura))
                {
                    throw new AjusteNoPermitido("La entrada " + EntradaPorCompra + " necesita el número de la factura.");
                }
            }

            bool conCorrecciones = documento.Lineas.Exists(l => EsCorreccionDeCosto(l.Transaccion));
            if (conCorrecciones && string.IsNullOrWhiteSpace(documento.Supervisor))
            {
                throw new AjusteNoPermitido("La corrección de costos necesita la clave de un supervisor.");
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
                    bool correccion = EsCorreccionDeCosto(linea.Transaccion);
                    if (!correccion && linea.Cantidad <= 0m)
                    {
                        throw new AjusteNoPermitido("La cantidad del producto " + linea.Codigo + " debe ser mayor que cero.");
                    }
                    if (!EstaEnEstaVersion(linea.Transaccion))
                    {
                        throw new AjusteNoPermitido("La transacción " + linea.Transaccion + " todavía no se puede registrar en esta pantalla.");
                    }
                    // pudo desactivarse con la ventana ya abierta
                    if (Consultar(conexion, transaccion, "SELECT tab_codigo FROM adminvtran_estado WHERE tab_codigo = @codigo AND tab_estatus = '0'",
                            "@codigo", linea.Transaccion).Rows.Count > 0)
                    {
                        throw new AjusteNoPermitido("La transacción " + linea.Transaccion + " está desactivada.");
                    }

                    // se lee otra vez, ya bloqueado: pudo cambiar desde que se anoto la linea (una venta, otro ajuste)
                    ProductoAjuste producto = ArmarProducto(Consultar(conexion, transaccion, SqlProducto + " FOR UPDATE", "@codigo", linea.Codigo),
                                                            Consultar(conexion, transaccion, SqlUnidades, "@codigo", linea.Codigo));
                    string impedimento = producto == null ? "El producto no existe." : Impedimento(producto, linea.Transaccion);
                    if (impedimento != null)
                    {
                        throw new AjusteNoPermitido("Producto " + linea.Codigo + ": " + impedimento);
                    }

                    bool entrada = EsEntrada(linea.Transaccion);
                    bool compra = linea.Transaccion == EntradaPorCompra;
                    if ((compra || correccion) && linea.Costo <= 0m)
                    {
                        throw new AjusteNoPermitido("El costo del producto " + linea.Codigo + " debe ser mayor que cero.");
                    }
                    decimal cantidad = correccion ? 0m : linea.Cantidad;
                    decimal costo = compra || correccion ? linea.Costo : producto.CostoPromedio;
                    decimal anterior = 0m;          // solo en las correcciones: el costo que se reemplaza

                    if (correccion)
                    {
                        bool ultimo_ = linea.Transaccion == CorreccionUltimoCosto;
                        anterior = ultimo_ ? producto.UltimoCosto : producto.CostoPromedio;
                        Ejecutar(conexion, transaccion,
                            "UPDATE adminv2 SET " + (ultimo_ ? "ult_costo" : "cost_prom") + " = @costo WHERE inv2_codigo = @codigo",
                            "@costo", costo, "@codigo", linea.Codigo);
                    }
                    else
                    {
                        if (compra)
                        {
                            // el promedio se calcula con la existencia de antes de sumar la cantidad (el producto esta bloqueado)
                            Ejecutar(conexion, transaccion,
                                "UPDATE adminv2 SET cost_prom = @promedio, ult_costo = @costo, ult_provee = @proveedor, fec_ult_compra = @fechaFactura, " +
                                "ult_refer_compra = @factura, ult_cant_compra = @cantidad WHERE inv2_codigo = @codigo",
                                "@promedio", PromedioConCompra(producto.Existencia, producto.CostoPromedio, cantidad, costo), "@costo", costo,
                                "@proveedor", documento.Proveedor, "@fechaFactura", documento.FechaFactura.Date, "@factura", documento.Factura,
                                "@cantidad", cantidad, "@codigo", linea.Codigo);
                        }

                        // la cantidad solo se resta si el saldo alcanza en el momento de restarla
                        int filas = Ejecutar(conexion, transaccion,
                            "UPDATE adminv2 SET " + CambioDeSaldos(linea.Transaccion) + ", fec_ult_aju = @fecha, " +
                            "ult_refer_aju = @numero, ult_cant_aju = @cantidad WHERE inv2_codigo = @codigo" + CondicionDeSaldo(linea.Transaccion),
                            "@cantidad", cantidad, "@fecha", documento.Fecha.Date, "@numero", numero, "@codigo", linea.Codigo);
                        if (filas != 1)
                        {
                            throw new AjusteNoPermitido("Producto " + linea.Codigo + " " + producto.Descripcion + ": " +
                                (FaltaSaldo(linea.Transaccion, producto.Existencia, producto.Pedido, cantidad) ??
                                 "no se pudieron actualizar sus cantidades."));
                        }
                    }

                    costos[i] = costo;
                    decimal total = Math.Round(cantidad * costo, 2, MidpointRounding.AwayFromZero);
                    // las correcciones no cuentan como entrada ni salida de cantidades
                    string signo = correccion ? "0" : entrada ? "1" : "-1";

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
                        "'','',0,0,0,@costo,@total,@anterior,0)",
                        "@centro", documento.CentroCosto, "@almacen", codigoAlmacen, "@codigo", linea.Codigo, "@sucursal", sucursal,
                        "@transaccion", linea.Transaccion, "@numero", numero, "@hora", hora,
                        "@item", (i + 1).ToString("000", CultureInfo.InvariantCulture), "@iva", producto.TipoIva, "@unidad", producto.Unidad,
                        "@usuario", usuario, "@fecha", documento.Fecha.Date, "@cantidad", cantidad, "@signo", signo, "@costo", costo,
                        "@total", total, "@anterior", anterior);
                }

                Ejecutar(conexion, transaccion, "UPDATE admtipdocpro SET tdc_correlativo = @numero WHERE tdc_tipo = 'DINV'", "@numero", numero);

                Ejecutar(conexion, transaccion,
                    "INSERT INTO admtrazausuario(trz_codusu,trz_ip,trz_modulo,trz_accion,trz_fchreg,trz_hora,trz_codigo) " +
                    "VALUES(@usuario,@ip,@modulo,'Agre',@fecha,@hora,@numero)",
                    "@usuario", usuario, "@ip", ip, "@modulo", ModuloTraza, "@fecha", DateTime.Today,
                    "@hora", hora, "@numero", numero);

                if (conCorrecciones)
                {
                    // quien autorizo la correccion de costos
                    Ejecutar(conexion, transaccion,
                        "INSERT INTO admtrazausuario(trz_codusu,trz_ip,trz_modulo,trz_accion,trz_fchreg,trz_hora,trz_codigo) " +
                        "VALUES(@usuario,@ip,@modulo,'Auto',@fecha,@hora,@numero)",
                        "@usuario", documento.Supervisor, "@ip", ip, "@modulo", ModuloTraza, "@fecha", DateTime.Today,
                        "@hora", hora, "@numero", numero);
                }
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

        // Parte del UPDATE de adminv2 que cambia las cantidades.
        private static string CambioDeSaldos(string transaccion)
        {
            switch (transaccion)
            {
                case BajaDelAlmacen: return "existencia = existencia + @cantidad, pedido = pedido - @cantidad";
                case SubidaAlAlmacen: return "existencia = existencia - @cantidad, pedido = IFNULL(pedido, 0) + @cantidad";
                default: return "existencia = existencia " + (EsEntrada(transaccion) ? "+" : "-") + " @cantidad";
            }
        }

        // La misma regla de FaltaSaldo, aplicada por la base en el momento de restar.
        private static string CondicionDeSaldo(string transaccion)
        {
            switch (transaccion)
            {
                case BajaDelAlmacen: return " AND pedido >= @cantidad";
                case SubidaAlAlmacen:
                case SalidaInterna:
                case "S001": return " AND existencia >= @cantidad";
                default: return "";
            }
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
