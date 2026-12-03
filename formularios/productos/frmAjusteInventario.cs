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
    // Incluir un ajuste de inventario (E001, S001, E003 y S003): centro de costo, trabajador, comentarios y las lineas de productos.
    // Se abre desde el listado de Entradas y Salidas. Los codigos se manejan como el del producto en la Consulta Gerencial: se escribe, al dar
    // Enter se completa con ceros y aparece el nombre en verde; la lupa abre la lista para elegir.
    internal sealed class frmAjusteInventario : Form
    {
        private const string TituloVentana = "Incluir ajuste de inventario";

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

            Panel datos = EstiloCompras.Lienzo(980, 132, true);
            EstiloCompras.TituloDeLienzo(datos, "Documento");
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

            Panel linea = EstiloCompras.Lienzo(980, 128, true);
            EstiloCompras.TituloDeLienzo(linea, "Producto");
            CampoCodigo(linea, "Código", txtProducto, lblProducto, 34, 150, 15, ElegirProducto, ResolverProducto, 0);
            lblProducto.Width = 640;
            EstiloCompras.Rotulo(linea, new Label(), "Transacción", 14, 70);
            cboTransaccion.DropDownStyle = ComboBoxStyle.DropDownList;
            EstiloCompras.Lista(linea, cboTransaccion, 124, 66, 220);
            cboTransaccion.TabIndex = 2;
            cboTransaccion.SelectedIndexChanged += delegate { MostrarDatosDelProducto(); };
            EstiloCompras.Rotulo(linea, new Label(), "Unidad", 362, 70);
            SoloLectura(linea, txtUnidad, 412, 66, 70);
            EstiloCompras.Rotulo(linea, new Label(), "Cantidad", 500, 70);
            EstiloCompras.Campo(linea, txtCantidad, 562, 66, 100);
            txtCantidad.MaxLength = 10;
            txtCantidad.TextAlign = HorizontalAlignment.Right;
            txtCantidad.TabIndex = 3;
            txtCantidad.KeyPress += SoloCantidad;
            txtCantidad.KeyDown += delegate (object s, KeyEventArgs ev)
            {
                if (ev.KeyCode == Keys.Enter)
                {
                    ev.SuppressKeyPress = true;
                    Agregar();
                }
            };
            EstiloCompras.Rotulo(linea, new Label(), "Costo", 680, 70);
            SoloLectura(linea, txtCosto, 722, 66, 120);
            txtCosto.TextAlign = HorizontalAlignment.Right;
            EstiloCompras.Poner(linea, cmdAgregar, 860, 64, 100, 28);
            EstiloCompras.Boton(cmdAgregar, "Agregar", true);
            cmdAgregar.TabIndex = 4;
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

            TableLayoutPanel raiz = EstiloCompras.Raiz(62, 132, 128, 0, 40);
            EstiloCompras.Fila(raiz, EstiloCompras.Encabezado(TituloVentana,
                "E001 suma y S001 resta existencia; S003 pasa de existencia a pedido y E003 devuelve. No se modifica ni se anula: para corregir se registra otro."),
                0, 4);
            EstiloCompras.Fila(raiz, datos, 1, 0);
            EstiloCompras.Fila(raiz, linea, 2, 1);
            EstiloCompras.Fila(raiz, tarjeta, 3, 2);
            EstiloCompras.Fila(raiz, pie, 4, 3);
            Controls.Add(raiz);
            ResumeLayout(true);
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
                string impedimento = leido == null ? "El producto no existe." : AjustesInventario.Impedimento(leido);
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
            if (producto == null)
            {
                txtUnidad.Clear();
                txtCosto.Clear();
                lblExistencia.Text = "";
                return;
            }
            txtUnidad.Text = producto.Unidad;
            txtCosto.Text = AjustesInventario.CostoDe(producto.CostoPromedio).ToString("N2");
            decimal existencia, pedido;
            AjustesInventario.Saldos(producto, documento.Lineas, out existencia, out pedido);
            string texto = "Existencia: " + producto.Existencia.ToString("0.##") + "     Pedido: " + producto.Pedido.ToString("0.##");
            if (existencia != producto.Existencia || pedido != producto.Pedido)
            {
                texto += "     Con las líneas anotadas: " + existencia.ToString("0.##") + " y " + pedido.ToString("0.##");
            }
            DataRowView transaccion = cboTransaccion.SelectedItem as DataRowView;
            if (transaccion != null)
            {
                string codigo = Convert.ToString(transaccion["tab_codigo"]).Trim();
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

        // Cantidad sin separador de miles; la parte decimal se escribe con coma o con punto.
        private void SoloCantidad(object sender, KeyPressEventArgs e)
        {
            if (char.IsDigit(e.KeyChar) || char.IsControl(e.KeyChar))
            {
                return;
            }
            bool separador = e.KeyChar == ',' || e.KeyChar == '.';
            string queda = txtCantidad.Text.Remove(txtCantidad.SelectionStart, txtCantidad.SelectionLength);
            e.Handled = !separador || queda.IndexOf(',') >= 0 || queda.IndexOf('.') >= 0;
        }

        private static bool LeerCantidad(string texto, out decimal cantidad)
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
            decimal cantidad;
            if (!LeerCantidad(txtCantidad.Text, out cantidad))
            {
                Aviso("Escriba una cantidad mayor que cero, con un máximo de dos decimales y sin separador de miles.", txtCantidad);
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
                string impedimento = actual == null ? "El producto no existe." : AjustesInventario.Impedimento(actual);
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
            string codigoTransaccion = Convert.ToString(transaccion["tab_codigo"]).Trim();
            decimal existencia, pedido;
            AjustesInventario.Saldos(producto, documento.Lineas, out existencia, out pedido);
            string falta = AjustesInventario.FaltaSaldo(codigoTransaccion, existencia, pedido, cantidad);
            if (falta != null)
            {
                Aviso(falta, txtCantidad);
                return;
            }

            LineaAjuste linea = new LineaAjuste();
            linea.Codigo = producto.Codigo;
            linea.Descripcion = producto.Descripcion;
            linea.Transaccion = codigoTransaccion;
            linea.TransaccionDescripcion = Convert.ToString(transaccion["tab_descri"]).Trim();
            linea.Unidad = producto.Unidad;
            linea.Cantidad = cantidad;
            linea.Costo = AjustesInventario.CostoDe(producto.CostoPromedio);
            documento.Lineas.Add(linea);

            grilla.Rows.Add(linea.Codigo, linea.Descripcion, linea.Transaccion + " " + linea.TransaccionDescripcion, linea.Unidad,
                linea.Cantidad.ToString("0.##"), linea.Costo.ToString("N2"), linea.Total.ToString("N2"));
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
            MostrarDatosDelProducto();
            Resumen();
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
                partes.Add(grupo.Key + ": " + n + (n == 1 ? " línea, " : " líneas, ") + grupo.Sum(l => l.Cantidad).ToString("0.##") +
                    " en total; " + AjustesInventario.Efecto(grupo.First().Transaccion));
            }
            partes.Add("");
            partes.Add("Una vez grabado no se puede modificar ni anular.");
            partes.Add("¿Grabar?");
            return string.Join("\n", partes.ToArray());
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
            if ((txtProducto.Text.Trim().Length > 0 || txtCantidad.Text.Trim().Length > 0) &&
                MessageBox.Show(this, "Hay un producto escrito que no se agregó a las líneas.\n\n¿Seguir sin él?", TituloVentana,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                return;
            }
            if (MessageBox.Show(this, TextoDeConfirmacion(), TituloVentana, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                return;
            }

            documento.CentroCosto = centro;
            documento.Trabajador = trabajador;
            documento.Comentario1 = txtComentario1.Text.Trim();
            documento.Comentario2 = txtComentario2.Text.Trim();
            documento.Fecha = dtpFecha.Value.Date;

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
