using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using lebrun.clases.producto;
using lebrun.clasesData;
using lebrun.formularios.compras;
using lebrun.formularios.complementos;
using static lebrun.formularios.gerencial.EstiloGerencial;

namespace lebrun.formularios.productos
{
    // Incluir un ajuste de inventario (E000, E001, E003, E004, E005, S000, S001 y S003): centro de costo, trabajador, comentarios y las lineas.
    // Con la E000 (entrada de una compra) se escribe ademas el costo de cada producto y, para el documento, el proveedor, la factura y su fecha.
    // La E004 (ultimo costo) y la E005 (costo promedio) piden solo el costo nuevo, y al grabar la clave de un supervisor.
    // Se abre desde el listado de Entradas y Salidas. Los codigos se manejan como el del producto en la Consulta Gerencial: se escribe, al dar
    // Enter se completa con ceros y aparece el nombre en verde; la lupa abre la lista para elegir.
    internal sealed class frmAjusteInventario : Form
    {
        private const string TituloVentana = "Incluir ajuste de inventario";
        private const int MaximoProveedores = 100;
        private const int AltoDocumento = 132;
        private const int AltoDocumentoConCompra = 164;

        private readonly AjustesInventario ajustes;
        private readonly string usuario;
        private readonly string ip;

        private readonly TextBox txtCentro = new TextBox();
        private readonly TextBox txtTrabajador = new TextBox();
        private readonly TextBox txtComentario1 = new TextBox();
        private readonly TextBox txtComentario2 = new TextBox();
        private readonly TextBox txtNumero = new TextBox();
        private readonly DateTimePicker dtpFecha = new DateTimePicker();
        private readonly Label lblCentro = new Label();
        private readonly Label lblTrabajador = new Label();

        private readonly TextBox txtProducto = new TextBox();
        private readonly Label lblProducto = new Label();
        private readonly ComboBox cboTransaccion = new ComboBox();
        private readonly TextBox txtUnidad = new TextBox();
        private readonly TextBox txtCantidad = new TextBox();
        private readonly TextBox txtCosto = new TextBox();
        private readonly Label lblExistencia = new Label();
        private readonly Button cmdAgregar = new Button();

        private readonly DataGridView grilla = new DataGridView();
        private readonly Button cmdQuitar = new Button();
        private readonly Button cmdGrabar = new Button();
        private readonly Button cmdCancelar = new Button();
        private readonly Label lblResumen = new Label();

        // datos de la compra (E000)
        private readonly Label rotuloProveedor = new Label();
        private readonly TextBox txtProveedor = new TextBox();
        private readonly Button cmdProveedor = new Button();
        private readonly Label lblProveedor = new Label();
        private readonly Label rotuloFactura = new Label();
        private readonly TextBox txtFactura = new TextBox();
        private readonly Label rotuloFechaFactura = new Label();
        private readonly DateTimePicker dtpFechaFactura = new DateTimePicker();
        private TableLayoutPanel raiz;
        private string proveedor;                 // codigo comprobado; null = sin elegir
        private bool resolviendoProveedor;
        private string textoDescartado;           // texto cuya lista de proveedores se cerro sin elegir
        // ultima lectura de cada producto anotado, para recalcular los costos al quitar una linea
        private readonly Dictionary<string, ProductoAjuste> leidos = new Dictionary<string, ProductoAjuste>();

        private readonly DocumentoAjuste documento = new DocumentoAjuste();
        private ProductoAjuste producto;          // el producto escrito, si existe y admite ajustes
        private string centro;                    // codigos comprobados; null = sin elegir
        private string trabajador;
        private bool grabado;

        public DocumentoAjuste Documento
        {
            get { return documento; }
        }

        public frmAjusteInventario(AjustesInventario ajustes, string usuario, string ip)
        {
            this.ajustes = ajustes;
            this.usuario = usuario ?? "";
            this.ip = ip ?? "";
            Armar();
            Load += delegate { Iniciar(); };
            FormClosing += ConfirmarCierre;
        }

        // ---------------------------------------------------------------- diseno

        private void Armar()
        {
            SuspendLayout();
            Text = TituloVentana;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            EstiloCompras.PrepararVentana(this, new Size(1000, 660));

            Panel datos = EstiloCompras.Lienzo(980, AltoDocumento, true);
            EstiloCompras.TituloDeLienzo(datos, "Documento");
            // este panel cambia de alto con la fila de la compra: el titulo se ancla arriba para que no se corra
            Control titulo = datos.Controls[datos.Controls.Count - 1];
            titulo.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            titulo.Top = 4;
            CampoCodigo(datos, "Centro de costo", txtCentro, lblCentro, 34, 110, 10, ElegirCentro, ResolverCentro, 0);
            CampoCodigo(datos, "Trabajador", txtTrabajador, lblTrabajador, 64, 110, 10, ElegirTrabajador, ResolverTrabajador, 2);
            EstiloCompras.Rotulo(datos, new Label(), "Comentarios", 14, 100);
            EstiloCompras.Campo(datos, txtComentario1, 124, 96, 300);
            EstiloCompras.Campo(datos, txtComentario2, 432, 96, 300);
            txtComentario1.MaxLength = 35;        // lo que admite admdocmov
            txtComentario2.MaxLength = 35;
            txtComentario1.TabIndex = 4;
            txtComentario2.TabIndex = 5;
            EstiloCompras.Rotulo(datos, new Label(), "Número", 760, 38);
            EstiloCompras.Campo(datos, txtNumero, 820, 34, 140);
            txtNumero.ReadOnly = true;
            txtNumero.TabStop = false;
            EstiloCompras.Rotulo(datos, new Label(), "Fecha", 760, 68);
            dtpFecha.Format = DateTimePickerFormat.Short;
            EstiloCompras.Poner(datos, dtpFecha, 820, 64, 140);
            dtpFecha.TabIndex = 6;
            ArmarDatosDeCompra(datos);

            Panel linea = EstiloCompras.Lienzo(980, 128, true);
            EstiloCompras.TituloDeLienzo(linea, "Producto");
            CampoCodigo(linea, "Código", txtProducto, lblProducto, 34, 150, 15, ElegirProducto, ResolverProducto, 0);
            lblProducto.Width = 640;
            EstiloCompras.Rotulo(linea, new Label(), "Transacción", 14, 70);
            cboTransaccion.DropDownStyle = ComboBoxStyle.DropDownList;
            EstiloCompras.Lista(linea, cboTransaccion, 124, 66, 220);
            cboTransaccion.TabIndex = 2;
            cboTransaccion.SelectedIndexChanged += delegate
            {
                MostrarDatosDeCompra();
                MostrarDatosDelProducto();
            };
            EstiloCompras.Rotulo(linea, new Label(), "Unidad", 362, 70);
            SoloLectura(linea, txtUnidad, 412, 66, 70);
            EstiloCompras.Rotulo(linea, new Label(), "Cantidad", 500, 70);
            EstiloCompras.Campo(linea, txtCantidad, 562, 66, 100);
            txtCantidad.MaxLength = 10;
            txtCantidad.TextAlign = HorizontalAlignment.Right;
            txtCantidad.TabIndex = 3;
            txtCantidad.KeyPress += SoloNumero;
            txtCantidad.KeyDown += delegate (object s, KeyEventArgs ev)
            {
                if (ev.KeyCode == Keys.Enter)
                {
                    ev.SuppressKeyPress = true;
                    // en la E000 falta el costo
                    if (EsCompra())
                    {
                        txtCosto.Focus();
                    }
                    else
                    {
                        Agregar();
                    }
                }
            };
            EstiloCompras.Rotulo(linea, new Label(), "Costo", 680, 70);
            SoloLectura(linea, txtCosto, 722, 66, 120);
            txtCosto.TextAlign = HorizontalAlignment.Right;
            txtCosto.MaxLength = 14;
            txtCosto.TabIndex = 4;
            txtCosto.KeyPress += SoloNumero;
            txtCosto.KeyDown += delegate (object s, KeyEventArgs ev)
            {
                if (ev.KeyCode == Keys.Enter && !txtCosto.ReadOnly)
                {
                    ev.SuppressKeyPress = true;
                    Agregar();
                }
            };
            EstiloCompras.Poner(linea, cmdAgregar, 860, 64, 100, 28);
            EstiloCompras.Boton(cmdAgregar, "Agregar", true);
            cmdAgregar.TabIndex = 5;
            cmdAgregar.Click += delegate { Agregar(); };
            lblExistencia.AutoSize = true;
            lblExistencia.Font = new Font(Fuente, 9.5F, FontStyle.Bold);
            lblExistencia.ForeColor = TextoSecundario;
            EstiloCompras.Poner(linea, lblExistencia, 124, 100);

            EstiloCompras.GrillaDeLista(grilla);
            grilla.Columns.Add("codigo", "");
            grilla.Columns.Add("descripcion", "");
            grilla.Columns.Add("transaccion", "");
            grilla.Columns.Add("unidad", "");
            grilla.Columns.Add("cantidad", "");
            grilla.Columns.Add("costo", "");
            grilla.Columns.Add("total", "");
            EstiloCompras.Columna(grilla.Columns["codigo"], "Producto", 15);
            EstiloCompras.Columna(grilla.Columns["descripcion"], "Descripción", 35);
            EstiloCompras.Columna(grilla.Columns["transaccion"], "Transacción", 20);
            EstiloCompras.Columna(grilla.Columns["unidad"], "Unidad", 7);
            EstiloCompras.Columna(grilla.Columns["cantidad"], "Cantidad", 9, true);
            EstiloCompras.Columna(grilla.Columns["costo"], "Costo", 11, true);
            EstiloCompras.Columna(grilla.Columns["total"], "Total", 13, true);
            foreach (DataGridViewColumn c in grilla.Columns)
            {
                c.SortMode = DataGridViewColumnSortMode.NotSortable;     // el orden es el de las lineas del documento
            }
            Label cabecera;
            Control tarjeta = Tarjeta("Líneas del ajuste", grilla, out cabecera);

            Panel pie = EstiloCompras.Lienzo(980, 40, false);
            pie.BackColor = Fondo;
            EstiloCompras.Poner(pie, cmdQuitar, 0, 6, 120, 30);
            EstiloCompras.Boton(cmdQuitar, "Quitar línea", false);
            cmdQuitar.Click += delegate { Quitar(); };
            lblResumen.AutoSize = false;
            lblResumen.TextAlign = ContentAlignment.MiddleRight;
            lblResumen.Font = new Font(Fuente, 10F, FontStyle.Bold);
            lblResumen.ForeColor = Azul;
            EstiloCompras.Poner(pie, lblResumen, 140, 6, 590, 30);
            EstiloCompras.Poner(pie, cmdGrabar, 744, 6, 120, 30);
            EstiloCompras.Boton(cmdGrabar, "Grabar", true);
            cmdGrabar.Click += delegate { Grabar(); };
            EstiloCompras.Poner(pie, cmdCancelar, 874, 6, 106, 30);
            EstiloCompras.Boton(cmdCancelar, "Cancelar", false);
            cmdCancelar.Click += delegate { Close(); };

            raiz = EstiloCompras.Raiz(62, AltoDocumento, 128, 0, 40);
            EstiloCompras.Fila(raiz, EstiloCompras.Encabezado(TituloVentana,
                "E000 compra, E001 suma, S000 y S001 restan, S003 pasa a pedido, E003 devuelve, E004 y E005 corrigen costos. No se modifica ni se anula."),
                0, 4);
            EstiloCompras.Fila(raiz, datos, 1, 0);
            EstiloCompras.Fila(raiz, linea, 2, 1);
            EstiloCompras.Fila(raiz, tarjeta, 3, 2);
            EstiloCompras.Fila(raiz, pie, 4, 3);
            Controls.Add(raiz);
            ResumeLayout(true);
        }

        // Fila del proveedor, la factura y su fecha: solo se ve cuando el documento lleva una E000.
        private void ArmarDatosDeCompra(Panel datos)
        {
            EstiloCompras.Rotulo(datos, rotuloProveedor, "Proveedor", 14, 132);
            EstiloCompras.Campo(datos, txtProveedor, 124, 128, 90);
            txtProveedor.Font = new Font(Fuente, 10F, FontStyle.Bold);
            txtProveedor.MaxLength = 40;
            txtProveedor.TabIndex = 7;
            txtProveedor.KeyDown += delegate (object s, KeyEventArgs ev)
            {
                if (ev.KeyCode == Keys.Enter)
                {
                    ev.SuppressKeyPress = true;
                    ResolverProveedor(true);
                    if (proveedor != null)
                    {
                        txtFactura.Focus();
                    }
                }
            };
            txtProveedor.Leave += delegate
            {
                // la lupa tambien quita el foco
                if (!cmdProveedor.Focused)
                {
                    ResolverProveedor(false);
                }
            };
            EstiloCompras.Lupa(datos, cmdProveedor, 220, 127);
            cmdProveedor.TabStop = false;
            cmdProveedor.Click += delegate { ElegirProveedor(); };
            EstiloCompras.Nombre(datos, lblProveedor, 262, 128, 270);
            EstiloCompras.Rotulo(datos, rotuloFactura, "Factura", 545, 132);
            EstiloCompras.Campo(datos, txtFactura, 600, 128, 145);
            txtFactura.MaxLength = 30;
            txtFactura.TabIndex = 8;
            EstiloCompras.Rotulo(datos, rotuloFechaFactura, "Fecha factura", 760, 132);
            dtpFechaFactura.Format = DateTimePickerFormat.Short;
            EstiloCompras.Poner(datos, dtpFechaFactura, 856, 128, 104);
            dtpFechaFactura.TabIndex = 9;
            VerDatosDeCompra(false);
        }

        private void VerDatosDeCompra(bool ver)
        {
            foreach (Control c in new Control[] { rotuloProveedor, txtProveedor, cmdProveedor, lblProveedor, rotuloFactura, txtFactura,
                rotuloFechaFactura, dtpFechaFactura })
            {
                c.Visible = ver;
            }
        }

        private string TransaccionElegida()
        {
            DataRowView fila = cboTransaccion.SelectedItem as DataRowView;
            return fila == null ? null : Convert.ToString(fila["tab_codigo"]).Trim();
        }

        private bool EsCompra()
        {
            return TransaccionElegida() == AjustesInventario.EntradaPorCompra;
        }

        private bool EsCorreccion()
        {
            return AjustesInventario.EsCorreccionDeCosto(TransaccionElegida());
        }

        private bool TieneCorrecciones()
        {
            return documento.Lineas.Any(l => AjustesInventario.EsCorreccionDeCosto(l.Transaccion));
        }

        private bool TieneCompras()
        {
            return documento.Lineas.Any(l => l.Transaccion == AjustesInventario.EntradaPorCompra);
        }

        private void MostrarDatosDeCompra()
        {
            if (raiz == null)
            {
                return;
            }
            bool ver = EsCompra() || TieneCompras();
            VerDatosDeCompra(ver);
            raiz.RowStyles[1].Height = ver ? AltoDocumentoConCompra : AltoDocumento;
        }

        private static void SoloLectura(Control destino, TextBox campo, int x, int y, int ancho)
        {
            EstiloCompras.Campo(destino, campo, x, y, ancho);
            campo.ReadOnly = true;
            campo.TabStop = false;
            campo.BackColor = CampoFondo;
        }

        // Etiqueta, campo de codigo (solo numeros; Enter completa los ceros y busca), lupa y nombre.
        private void CampoCodigo(Panel destino, string rotulo, TextBox campo, Label nombre, int y, int ancho, int digitos, Action elegir,
            Action resolver, int orden)
        {
            EstiloCompras.Rotulo(destino, new Label(), rotulo, 14, y + 4);
            EstiloCompras.Campo(destino, campo, 124, y, ancho);
            campo.Font = new Font(Fuente, 10F, FontStyle.Bold);
            campo.MaxLength = digitos;
            campo.TabIndex = orden;
            campo.KeyPress += delegate (object s, KeyPressEventArgs ev)
            {
                ev.Handled = !char.IsDigit(ev.KeyChar) && !char.IsControl(ev.KeyChar);
            };
            campo.KeyDown += delegate (object s, KeyEventArgs ev)
            {
                if (ev.KeyCode == Keys.Enter)
                {
                    ev.SuppressKeyPress = true;
                    resolver();
                    if (nombre.ForeColor != Negativo)
                    {
                        SelectNextControl(campo, true, true, true, true);
                    }
                }
            };
            campo.Leave += delegate { resolver(); };
            Button lupa = new Button();
            EstiloCompras.Lupa(destino, lupa, 124 + ancho + 6, y - 1);
            lupa.TabIndex = orden + 1;
            lupa.TabStop = false;
            lupa.Click += delegate { elegir(); };
            EstiloCompras.Nombre(destino, nombre, 124 + ancho + 48, y, 400);
        }

        private static void Mostrar(Label etiqueta, string texto, bool error)
        {
            etiqueta.Text = texto;
            etiqueta.ForeColor = error ? Negativo : Color.DarkGreen;
        }

        // ---------------------------------------------------------------- inicio

        private void Iniciar()
        {
            txtCentro.TextChanged += delegate
            {
                if (centro != null && txtCentro.Text != centro)
                {
                    centro = null;
                    Mostrar(lblCentro, "", false);
                }
            };
            txtTrabajador.TextChanged += delegate
            {
                if (trabajador != null && txtTrabajador.Text != trabajador)
                {
                    trabajador = null;
                    Mostrar(lblTrabajador, "", false);
                }
            };
            txtProveedor.TextChanged += delegate
            {
                if (proveedor != null && txtProveedor.Text != proveedor)
                {
                    proveedor = null;
                    Mostrar(lblProveedor, "", false);
                }
            };
            // las que cambian un costo muestran como queda mientras se escribe
            EventHandler verPromedio = delegate
            {
                if (EsCompra() || EsCorreccion())
                {
                    MostrarSaldos();
                }
            };
            txtCantidad.TextChanged += verPromedio;
            txtCosto.TextChanged += verPromedio;
            txtProducto.TextChanged += delegate
            {
                if (producto != null && txtProducto.Text != producto.Codigo)
                {
                    producto = null;
                    Mostrar(lblProducto, "", false);
                    MostrarDatosDelProducto();
                }
            };
            try
            {
                cboTransaccion.DisplayMember = "texto";
                cboTransaccion.ValueMember = "tab_codigo";
                DataTable transacciones = ajustes.Transacciones();
                if (transacciones.Rows.Count == 0)
                {
                    throw new AjusteNoPermitido("No hay ninguna transacción activa.\n\nSe activan en Inventario > Fichero > Codigo de Transacciones.");
                }
                cboTransaccion.DataSource = transacciones;
                SinTransaccion();
                txtNumero.Text = ajustes.NumeroProbable();
                string ultimoCentro, ultimoTrabajador;
                ajustes.UltimoCentroYTrabajador(out ultimoCentro, out ultimoTrabajador);
                txtCentro.Text = ultimoCentro;
                txtTrabajador.Text = ultimoTrabajador;
                ResolverCentro();
                ResolverTrabajador();
            }
            catch (AjusteNoPermitido ex)
            {
                MessageBox.Show(this, ex.Message, TituloVentana, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                BeginInvoke(new MethodInvoker(Close));
                return;
            }
            catch (Exception ex)
            {
                Fallo(ex, "preparar el ajuste", "No se pudo preparar el ajuste.");
                BeginInvoke(new MethodInvoker(Close));
                return;
            }
            Resumen();
            BeginInvoke(new MethodInvoker(delegate { (centro == null ? txtCentro : trabajador == null ? txtTrabajador : txtComentario1).Focus(); }));
        }

        private void Fallo(Exception ex, string accion, string mensaje)
        {
            RegistroErrores.Registrar(ex, "Entradas y Salidas: " + accion);
            MessageBox.Show(this, mensaje + "\n\n" + ex.Message, TituloVentana, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // ---------------------------------------------------------------- codigos

        private void ResolverCentro()
        {
            Resolver(txtCentro, lblCentro, ref centro, ajustes.NombreCentroDeCosto, "El centro de costo no existe");
        }

        private void ResolverTrabajador()
        {
            Resolver(txtTrabajador, lblTrabajador, ref trabajador, ajustes.NombreTrabajador, "El trabajador no existe");
        }

        private void Resolver(TextBox campo, Label nombre, ref string elegido, Func<string, string> buscar, string noExiste)
        {
            string escrito = campo.Text.Trim();
            if (escrito.Length == 0)
            {
                elegido = null;
                Mostrar(nombre, "", false);
                return;
            }
            if (elegido != null && escrito == elegido)
            {
                return;
            }
            try
            {
                string codigo = escrito.PadLeft(campo.MaxLength, '0');
                string descripcion = buscar(codigo);
                if (descripcion == null)
                {
                    elegido = null;
                    Mostrar(nombre, noExiste, true);
                    return;
                }
                elegido = codigo;
                campo.Text = codigo;
                campo.SelectAll();
                Mostrar(nombre, descripcion, false);
            }
            catch (Exception ex)
            {
                Fallo(ex, "buscar un codigo", "No se pudo buscar el código.");
            }
        }

        private void ElegirCentro()
        {
            Elegir(ajustes.CentrosDeCosto, "centro de costo", "centros de costo", null, txtCentro, ResolverCentro);
        }

        private void ElegirTrabajador()
        {
            Elegir(ajustes.Trabajadores, "trabajador", "trabajadores", "estado", txtTrabajador, ResolverTrabajador);
        }

        private void Elegir(Func<DataTable> consultar, string registro, string registros, string tercera, TextBox campo, Action resolver)
        {
            try
            {
                using (SelectorRegistro selector = new SelectorRegistro(consultar(), registro, registros, "codigo", "nombre", tercera ?? "", false, 0,
                    "Estado", "Elija un " + registro + " (doble clic o Enter)."))
                {
                    if (selector.ShowDialog(this) == DialogResult.OK)
                    {
                        campo.Text = (selector.Codigo ?? "").Trim();
                        resolver();
                        campo.Focus();
                    }
                }
            }
            catch (Exception ex)
            {
                Fallo(ex, "lista de " + registros, "No se pudo abrir la lista.");
            }
        }

        // ---------------------------------------------------------------- proveedor

        // Como en el Informe de Precios: el codigo (con o sin ceros a la izquierda), el RIF o parte del nombre; si coinciden varios se elige.
        // pedido: con Enter o al grabar. Al salir del campo no se vuelve a abrir una lista que se cerro sin elegir.
        private void ResolverProveedor(bool pedido)
        {
            string escrito = txtProveedor.Text.Trim();
            if (escrito.Length == 0)
            {
                proveedor = null;
                Mostrar(lblProveedor, "", false);
                return;
            }
            if (resolviendoProveedor || (proveedor != null && escrito == proveedor) || (!pedido && escrito == textoDescartado))
            {
                return;
            }
            resolviendoProveedor = true;      // abrir la lista quita el foco del campo: sin esto se buscaria otra vez
            try
            {
                DataTable dt = ajustes.BuscarProveedores(escrito, MaximoProveedores);
                List<DataRow> filas = dt.Rows.Cast<DataRow>().ToList();
                Func<DataRow, string> codigo = r => Convert.ToString(r["pro_codigo"]).Trim();
                DataRow elegido = filas.FirstOrDefault(r => string.Equals(codigo(r), escrito, StringComparison.OrdinalIgnoreCase));
                if (elegido == null)
                {
                    List<DataRow> mismoNumero = filas.Where(r => codigo(r).TrimStart('0') == escrito.TrimStart('0')).ToList();
                    elegido = mismoNumero.Count == 1 ? mismoNumero[0] : filas.Count == 1 ? filas[0] : null;
                }
                if (elegido != null)
                {
                    PonerProveedor(codigo(elegido));
                    return;
                }
                if (filas.Count == 0)
                {
                    proveedor = null;
                    Mostrar(lblProveedor, "El proveedor no existe", true);
                    return;
                }
                bool recortada = filas.Count > MaximoProveedores;
                if (recortada)
                {
                    dt.Rows.RemoveAt(dt.Rows.Count - 1);
                }
                using (SelectorRegistro selector = new SelectorRegistro(dt, "proveedor", "proveedores", "pro_codigo", "pro_nombre", "pro_rif",
                    recortada, MaximoProveedores))
                {
                    if (selector.ShowDialog(this) == DialogResult.OK)
                    {
                        PonerProveedor((selector.Codigo ?? "").Trim());
                    }
                    else
                    {
                        textoDescartado = escrito;
                        Mostrar(lblProveedor, "Elija un proveedor", true);
                    }
                }
            }
            catch (Exception ex)
            {
                Fallo(ex, "buscar el proveedor", "No se pudo buscar el proveedor.");
            }
            finally
            {
                resolviendoProveedor = false;
            }
        }

        private void PonerProveedor(string codigo)
        {
            string nombre = ajustes.NombreProveedor(codigo);
            txtProveedor.Text = codigo;
            txtProveedor.SelectAll();
            proveedor = nombre == null ? null : codigo;
            Mostrar(lblProveedor, nombre ?? "El proveedor no existe", nombre == null);
        }

        // La lupa abre la lista de proveedores del sistema.
        private void ElegirProveedor()
        {
            string elegido = null;
            try
            {
                using (lbxProveedores lista = new lbxProveedores())
                {
                    lista.frmProduct = "Producto";
                    lista.Eleccion = "1";
                    lista.StartPosition = FormStartPosition.CenterParent;
                    lista.ProveedorElegido += delegate (string codigo) { elegido = codigo; };
                    lista.ShowDialog(this);
                }
                if (!string.IsNullOrEmpty(elegido))
                {
                    PonerProveedor(elegido);
                    (proveedor != null ? (Control)txtFactura : txtProveedor).Focus();
                }
            }
            catch (Exception ex)
            {
                Fallo(ex, "lista de proveedores", "No se pudo abrir la lista.");
            }
        }

        // La misma lista de productos que usa la Consulta Gerencial.
        private void ElegirProducto()
        {
            string elegido = null;
            using (lbxMantProductos lista = new lbxMantProductos())
            {
                lista.frmProduct = "Producto";
                lista.proCual = "Admin";
                lista.productoPasado += delegate (string codigo) { elegido = codigo; };
                lista.ShowDialog(this);
            }
            if (!string.IsNullOrEmpty(elegido))
            {
                txtProducto.Text = elegido.Trim();
                ResolverProducto();
                (producto != null ? (Control)cboTransaccion : txtProducto).Focus();
            }
        }

        private void ResolverProducto()
        {
            string escrito = txtProducto.Text.Trim();
            if (escrito.Length == 0)
            {
                producto = null;
                Mostrar(lblProducto, "", false);
                MostrarDatosDelProducto();
                return;
            }
            if (producto != null && escrito == producto.Codigo)
            {
                return;
            }
            try
            {
                string codigo = escrito.PadLeft(15, '0');
                ProductoAjuste leido = ajustes.Producto(codigo);
                string impedimento = leido == null ? "El producto no existe." : AjustesInventario.Impedimento(leido, null);
                producto = null;
                txtProducto.Text = codigo;
                txtProducto.SelectAll();
                if (impedimento != null)
                {
                    Mostrar(lblProducto, (leido == null ? "" : leido.Descripcion + "  ·  ") + impedimento, true);
                }
                else
                {
                    producto = leido;
                    Mostrar(lblProducto, leido.Descripcion, false);
                }
                MostrarDatosDelProducto();
            }
            catch (Exception ex)
            {
                Fallo(ex, "buscar el producto", "No se pudo buscar el producto.");
            }
        }

        private void MostrarDatosDelProducto()
        {
            // la E004 y la E005 no llevan cantidad
            if (EsCorreccion())
            {
                txtCantidad.Clear();
                txtCantidad.ReadOnly = true;
                txtCantidad.TabStop = false;
                txtCantidad.BackColor = CampoFondo;
            }
            else
            {
                txtCantidad.ReadOnly = false;
                txtCantidad.TabStop = true;
                txtCantidad.BackColor = Color.White;
            }
            bool seEscribeElCosto = EsCompra() || EsCorreccion();
            if (seEscribeElCosto)
            {
                // en la E000, la E004 y la E005 el costo lo escribe el usuario: al pasar a ellas se deja en blanco
                if (txtCosto.ReadOnly)
                {
                    txtCosto.ReadOnly = false;
                    txtCosto.TabStop = true;
                    txtCosto.BackColor = Color.White;
                    txtCosto.Clear();
                }
            }
            else
            {
                txtCosto.ReadOnly = true;
                txtCosto.TabStop = false;
                txtCosto.BackColor = CampoFondo;
            }
            if (producto == null)
            {
                txtUnidad.Clear();
                txtCosto.Clear();
                lblExistencia.Text = "";
                return;
            }
            txtUnidad.Text = producto.Unidad;
            if (!seEscribeElCosto)
            {
                txtCosto.Text = AjustesInventario.Proyectado(producto, documento.Lineas).CostoPromedio.ToString("N2");
            }
            MostrarSaldos();
        }

        // Existencia y pedido del producto escrito, lo que haria la transaccion elegida y, en las que cambian un costo, como queda.
        private void MostrarSaldos()
        {
            if (producto == null)
            {
                lblExistencia.Text = "";
                return;
            }
            ProductoAjuste queda = AjustesInventario.Proyectado(producto, documento.Lineas);
            string texto = "Existencia: " + producto.Existencia.ToString("0.##") + "     Pedido: " + producto.Pedido.ToString("0.##");
            if (queda.Existencia != producto.Existencia || queda.Pedido != producto.Pedido)
            {
                texto += "     Con las líneas anotadas: " + queda.Existencia.ToString("0.##") + " y " + queda.Pedido.ToString("0.##");
            }
            string codigo = TransaccionElegida();
            if (codigo == AjustesInventario.EntradaPorCompra)
            {
                decimal cantidad, costo;
                texto += "     ·     Costo promedio: " + queda.CostoPromedio.ToString("N2");
                if (LeerNumero(txtCantidad.Text, out cantidad) && LeerNumero(txtCosto.Text, out costo))
                {
                    texto += " → " + AjustesInventario.PromedioConCompra(queda.Existencia, queda.CostoPromedio, cantidad, costo).ToString("N2");
                }
                if (queda.Existencia < 0m)
                {
                    texto += "   (en negativo: no se promedia)";
                }
            }
            else if (AjustesInventario.EsCorreccionDeCosto(codigo))
            {
                bool ultimo = codigo == AjustesInventario.CorreccionUltimoCosto;
                decimal costo;
                texto += "     ·     " + (ultimo ? "Último costo: " : "Costo promedio: ") +
                    (ultimo ? queda.UltimoCosto : queda.CostoPromedio).ToString("N2");
                if (LeerNumero(txtCosto.Text, out costo))
                {
                    texto += " → " + costo.ToString("N2");
                }
            }
            else if (codigo != null)
            {
                texto += "     ·     " + codigo + " " + AjustesInventario.Efecto(codigo);
            }
            lblExistencia.Text = texto;
        }

        // ---------------------------------------------------------------- lineas

        // Deja la lista en blanco para obligar a elegir E001 o S001 en cada linea. Con datos enlazados, la primera asignacion de -1 puede dejar
        // elegido el primer elemento (si estaba elegido otro): por eso va dos veces.
        private void SinTransaccion()
        {
            cboTransaccion.SelectedIndex = -1;
            cboTransaccion.SelectedIndex = -1;
        }

        // Cantidad y costo sin separador de miles; la parte decimal se escribe con coma o con punto.
        private void SoloNumero(object sender, KeyPressEventArgs e)
        {
            TextBox campo = (TextBox)sender;
            if (campo.ReadOnly)
            {
                return;
            }
            if (char.IsDigit(e.KeyChar) || char.IsControl(e.KeyChar))
            {
                return;
            }
            bool separador = e.KeyChar == ',' || e.KeyChar == '.';
            string queda = campo.Text.Remove(campo.SelectionStart, campo.SelectionLength);
            e.Handled = !separador || queda.IndexOf(',') >= 0 || queda.IndexOf('.') >= 0;
        }

        // Mayor que cero y con un maximo de dos decimales.
        private static bool LeerNumero(string texto, out decimal cantidad)
        {
            texto = (texto ?? "").Trim().Replace(',', '.');
            if (!decimal.TryParse(texto, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out cantidad))
            {
                return false;
            }
            return cantidad > 0m && decimal.Round(cantidad, 2) == cantidad;
        }

        private void Aviso(string mensaje, Control volverA)
        {
            MessageBox.Show(this, mensaje, TituloVentana, MessageBoxButtons.OK, MessageBoxIcon.Information);
            volverA.Focus();
        }

        private void Agregar()
        {
            ResolverProducto();
            if (producto == null)
            {
                Aviso("Escriba un código de producto válido.", txtProducto);
                return;
            }
            if (cboTransaccion.SelectedIndex < 0)
            {
                Aviso("Elija la transacción.", cboTransaccion);
                return;
            }
            bool correccion = EsCorreccion();
            decimal cantidad = 0m;
            if (!correccion && !LeerNumero(txtCantidad.Text, out cantidad))
            {
                Aviso("Escriba una cantidad mayor que cero, con un máximo de dos decimales y sin separador de miles.", txtCantidad);
                return;
            }
            string codigoTransaccion = TransaccionElegida();
            bool compra = codigoTransaccion == AjustesInventario.EntradaPorCompra;
            decimal costo = 0m;
            if ((compra || correccion) && !LeerNumero(txtCosto.Text, out costo))
            {
                Aviso("Escriba el costo " + (compra ? "de la compra" : "nuevo") +
                    ": mayor que cero, con un máximo de dos decimales y sin separador de miles.", txtCosto);
                return;
            }
            if (documento.Lineas.Count >= AjustesInventario.MaximoLineas)
            {
                Aviso("Un ajuste admite como máximo " + AjustesInventario.MaximoLineas + " líneas.", txtProducto);
                return;
            }

            try
            {
                // la existencia pudo cambiar desde que se escribio el codigo
                ProductoAjuste actual = ajustes.Producto(producto.Codigo);
                // se mira como quedaria con las lineas anotadas: una E000 anterior le pudo dar costo
                string impedimento = actual == null ? "El producto no existe."
                    : AjustesInventario.Impedimento(AjustesInventario.Proyectado(actual, documento.Lineas), codigoTransaccion);
                if (impedimento != null)
                {
                    Aviso(impedimento, txtProducto);
                    return;
                }
                producto = actual;
                MostrarDatosDelProducto();
            }
            catch (Exception ex)
            {
                Fallo(ex, "comprobar el producto", "No se pudo comprobar el producto.");
                return;
            }

            DataRowView transaccion = (DataRowView)cboTransaccion.SelectedItem;
            ProductoAjuste queda = AjustesInventario.Proyectado(producto, documento.Lineas);
            string falta = AjustesInventario.FaltaSaldo(codigoTransaccion, queda.Existencia, queda.Pedido, cantidad);
            if (falta != null)
            {
                Aviso(falta, txtCantidad);
                return;
            }

            if (correccion && costo == (codigoTransaccion == AjustesInventario.CorreccionUltimoCosto ? queda.UltimoCosto : queda.CostoPromedio))
            {
                Aviso("Ese ya es el costo del producto.", txtCosto);
                return;
            }

            LineaAjuste linea = new LineaAjuste();
            linea.Codigo = producto.Codigo;
            linea.Descripcion = producto.Descripcion;
            linea.Transaccion = codigoTransaccion;
            linea.TransaccionDescripcion = Convert.ToString(transaccion["tab_descri"]).Trim();
            linea.Unidad = producto.Unidad;
            linea.Cantidad = cantidad;
            linea.Costo = compra || correccion ? costo : queda.CostoPromedio;
            leidos[linea.Codigo] = producto;
            documento.Lineas.Add(linea);

            grilla.Rows.Add(linea.Codigo, linea.Descripcion, linea.Transaccion + " " + linea.TransaccionDescripcion, linea.Unidad,
                correccion ? "" : linea.Cantidad.ToString("0.##"), linea.Costo.ToString("N2"), linea.Total.ToString("N2"));
            grilla.CurrentCell = grilla.Rows[grilla.Rows.Count - 1].Cells[0];
            Resumen();

            // como en ModelSoft, el producto, la transaccion y la cantidad quedan en blanco para la linea siguiente
            txtProducto.Clear();
            producto = null;
            Mostrar(lblProducto, "", false);
            MostrarDatosDelProducto();
            SinTransaccion();
            txtCantidad.Clear();
            txtProducto.Focus();
        }

        private void Quitar()
        {
            if (grilla.CurrentRow == null)
            {
                return;
            }
            int i = grilla.CurrentRow.Index;
            documento.Lineas.RemoveAt(i);
            grilla.Rows.RemoveAt(i);
            RecalcularCostos();
            MostrarDatosDeCompra();
            MostrarDatosDelProducto();
            Resumen();
        }

        // Al quitar una E000 cambia el costo promedio con el que quedan las lineas siguientes de ese producto.
        private void RecalcularCostos()
        {
            List<LineaAjuste> anteriores = new List<LineaAjuste>();
            for (int i = 0; i < documento.Lineas.Count; i++)
            {
                LineaAjuste linea = documento.Lineas[i];
                // el costo de las E000, E004 y E005 es el escrito: no se recalcula
                if (linea.Transaccion != AjustesInventario.EntradaPorCompra && !AjustesInventario.EsCorreccionDeCosto(linea.Transaccion))
                {
                    linea.Costo = AjustesInventario.Proyectado(leidos[linea.Codigo], anteriores).CostoPromedio;
                    grilla.Rows[i].Cells["costo"].Value = linea.Costo.ToString("N2");
                    grilla.Rows[i].Cells["total"].Value = linea.Total.ToString("N2");
                }
                anteriores.Add(linea);
            }
        }

        private void Resumen()
        {
            int n = documento.Lineas.Count;
            lblResumen.Text = n == 0 ? "Sin líneas" : n + (n == 1 ? " línea     Total " : " líneas     Total ") +
                documento.Lineas.Sum(l => l.Total).ToString("N2");
            cmdQuitar.Enabled = n > 0;
            cmdGrabar.Enabled = n > 0;
        }

        // ---------------------------------------------------------------- grabar

        private string TextoDeConfirmacion()
        {
            List<string> partes = new List<string>();
            partes.Add("Se va a grabar este ajuste:");
            partes.Add("");
            foreach (var grupo in documento.Lineas.GroupBy(l => l.Transaccion + " " + l.TransaccionDescripcion).OrderBy(g => g.Key))
            {
                int n = grupo.Count();
                string transaccion = grupo.First().Transaccion;
                partes.Add(grupo.Key + ": " + n + (n == 1 ? " línea" : " líneas") +
                    (AjustesInventario.EsCorreccionDeCosto(transaccion) ? "" : ", " + grupo.Sum(l => l.Cantidad).ToString("0.##") + " en total") +
                    "; " + AjustesInventario.Efecto(transaccion));
            }
            if (TieneCompras())
            {
                partes.Add("");
                partes.Add("Proveedor: " + documento.Proveedor + " " + lblProveedor.Text);
                partes.Add("Factura " + documento.Factura + " del " + documento.FechaFactura.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
            }
            if (TieneCompras() || TieneCorrecciones())
            {
                partes.Add("");
                partes.AddRange(CambiosDeCosto(10));
            }
            if (TieneCorrecciones())
            {
                partes.Add("");
                partes.Add("Para corregir costos se pedirá la clave de un supervisor.");
            }
            partes.Add("");
            partes.Add("Una vez grabado no se puede modificar ni anular.");
            partes.Add("¿Grabar?");
            return string.Join("\n", partes.ToArray());
        }

        // Como quedan los costos de cada producto con una E000, una E004 o una E005.
        private IEnumerable<string> CambiosDeCosto(int maximo)
        {
            List<string> cambios = new List<string>();
            foreach (var grupo in documento.Lineas.GroupBy(l => l.Codigo))
            {
                ProductoAjuste antes = leidos[grupo.Key];
                ProductoAjuste queda = AjustesInventario.Proyectado(antes, documento.Lineas);
                List<string> partes = new List<string>();
                if (grupo.Any(l => l.Transaccion == AjustesInventario.EntradaPorCompra || l.Transaccion == AjustesInventario.CorreccionCostoPromedio))
                {
                    partes.Add("costo promedio " + antes.CostoPromedio.ToString("N2") + " → " + queda.CostoPromedio.ToString("N2"));
                }
                if (grupo.Any(l => l.Transaccion == AjustesInventario.CorreccionUltimoCosto))
                {
                    partes.Add("último costo " + antes.UltimoCosto.ToString("N2") + " → " + queda.UltimoCosto.ToString("N2"));
                }
                if (partes.Count > 0)
                {
                    cambios.Add(grupo.Key + ": " + string.Join(", ", partes.ToArray()));
                }
            }
            if (cambios.Count > maximo)
            {
                int resto = cambios.Count - maximo;
                cambios = cambios.Take(maximo).ToList();
                cambios.Add("y " + resto + " productos más.");
            }
            return cambios;
        }

        private void Grabar()
        {
            if (documento.Lineas.Count == 0)
            {
                return;
            }
            ResolverCentro();
            if (centro == null)
            {
                Aviso("Indique el centro de costo.", txtCentro);
                return;
            }
            ResolverTrabajador();
            if (trabajador == null)
            {
                Aviso("Indique el trabajador.", txtTrabajador);
                return;
            }
            if (TieneCompras())
            {
                ResolverProveedor(true);
                if (proveedor == null)
                {
                    Aviso("Indique el proveedor de la compra.", txtProveedor);
                    return;
                }
                if (txtFactura.Text.Trim().Length == 0)
                {
                    Aviso("Indique el número de la factura de la compra.", txtFactura);
                    return;
                }
            }
            if ((txtProducto.Text.Trim().Length > 0 || txtCantidad.Text.Trim().Length > 0) &&
                MessageBox.Show(this, "Hay un producto escrito que no se agregó a las líneas.\n\n¿Seguir sin él?", TituloVentana,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                return;
            }
            documento.CentroCosto = centro;
            documento.Trabajador = trabajador;
            documento.Comentario1 = txtComentario1.Text.Trim();
            documento.Comentario2 = txtComentario2.Text.Trim();
            documento.Fecha = dtpFecha.Value.Date;
            documento.Proveedor = TieneCompras() ? proveedor : "";
            documento.Factura = TieneCompras() ? txtFactura.Text.Trim() : "";
            documento.FechaFactura = dtpFechaFactura.Value.Date;

            if (MessageBox.Show(this, TextoDeConfirmacion(), TituloVentana, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                return;
            }
            documento.Supervisor = "";
            if (TieneCorrecciones())
            {
                string supervisor;
                if (!dlgClaveSupervision.Pedir(this, "Corregir los costos de un producto", out supervisor))
                {
                    return;
                }
                documento.Supervisor = supervisor;
            }

            cmdGrabar.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                ajustes.Grabar(documento, usuario, ip);
                grabado = true;
                DialogResult = DialogResult.OK;
            }
            catch (AjusteNoPermitido ex)
            {
                MessageBox.Show(this, ex.Message + "\n\nNo se grabó nada.", TituloVentana, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                // si se corto la conexion justo al confirmar no se sabe si quedo grabado: se pide revisar antes de repetirlo
                Fallo(ex, "grabar el ajuste", "No se pudo grabar el ajuste.\nAntes de registrarlo otra vez, revise en el listado que no haya quedado grabado.");
            }
            finally
            {
                Cursor = Cursors.Default;
                if (!grabado)
                {
                    cmdGrabar.Enabled = documento.Lineas.Count > 0;
                }
            }
        }

        private void ConfirmarCierre(object sender, FormClosingEventArgs e)
        {
            if (!grabado && documento.Lineas.Count > 0 &&
                MessageBox.Show(this, "El ajuste no se ha grabado y se van a perder las líneas anotadas.\n\n¿Cerrar?", TituloVentana,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                e.Cancel = true;
            }
        }
    }
}
