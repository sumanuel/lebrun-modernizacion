using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using lebrun.clases.producto;
using lebrun.clasesData;
using lebrun.formularios.compras;
using static lebrun.formularios.gerencial.EstiloGerencial;

namespace lebrun.formularios.productos
{
    // Entradas y Salidas de Inventario (Inventario > Transacciones > Entradas y Salidas): los ajustes registrados, del mas reciente al mas
    // antiguo, con busqueda por numero o por palabra del comentario. Desde aqui se incluye un ajuste nuevo (E000 entra una compra; E001 suma;
    // S000 y S001 restan existencia; S003 y E003 la pasan a pedido y la devuelven; E004 y E005 corrigen costos) y se imprime el comprobante de
    // cualquiera. Los ajustes no se modifican ni se anulan.
    public class lbxEntradasSalidas : Form
    {
        private const string TituloVentana = "Entradas y Salidas de Inventario";

        private readonly AjustesInventario ajustes = new AjustesInventario();
        private readonly DataGridView grilla = new DataGridView();
        private readonly RadioButton rbtNumero = new RadioButton();
        private readonly RadioButton rbtComentario = new RadioButton();
        private readonly TextBox txtBusqueda = new TextBox();
        private readonly Button cmdBuscar = new Button();
        private readonly Button cmdRecientes = new Button();
        private readonly Button cmdAgregar = new Button();
        private readonly Button cmdImprimir = new Button();
        private readonly Button cmdCerrar = new Button();
        private readonly Label lblAviso = new Label();
        private Label cabecera;

        protected override void OnLoad(EventArgs e)
        {
            Armar();
            Cargar(null, null);
            base.OnLoad(e);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            txtBusqueda.Focus();
        }

        // ---------------------------------------------------------------- diseno

        private void Armar()
        {
            SuspendLayout();
            Text = TituloVentana;
            EstiloCompras.PrepararVentana(this, new Size(1060, 640));
            MinimumSize = new Size(900, 480);
            StartPosition = FormStartPosition.CenterParent;

            rbtNumero.Text = "Número";
            rbtNumero.AutoSize = true;
            rbtComentario.Text = "Palabra del comentario";
            rbtComentario.AutoSize = true;
            rbtComentario.Checked = true;
            txtBusqueda.Width = 260;
            txtBusqueda.MaxLength = 70;
            txtBusqueda.BorderStyle = BorderStyle.FixedSingle;
            txtBusqueda.Font = new Font(Fuente, 10F);
            txtBusqueda.KeyDown += delegate (object s, KeyEventArgs ev)
            {
                if (ev.KeyCode == Keys.Enter)
                {
                    ev.SuppressKeyPress = true;
                    Buscar();
                }
            };

            EstiloCompras.Boton(cmdBuscar, "Buscar", true);
            EstiloCompras.Boton(cmdRecientes, "Ver recientes", false);
            EstiloCompras.Boton(cmdAgregar, "Agregar ajuste", true);
            EstiloCompras.Boton(cmdImprimir, "Ver / imprimir comprobante", false);
            EstiloCompras.Boton(cmdCerrar, "Cerrar", false);
            cmdBuscar.Size = new Size(90, 28);
            cmdRecientes.Size = new Size(110, 28);
            cmdAgregar.Size = new Size(130, 28);
            cmdImprimir.Size = new Size(200, 28);
            cmdCerrar.Size = new Size(90, 28);
            cmdBuscar.Click += delegate { Buscar(); };
            cmdRecientes.Click += delegate
            {
                txtBusqueda.Clear();
                Cargar(null, null);
            };
            cmdAgregar.Click += delegate { Agregar(); };
            cmdImprimir.Click += delegate { ImprimirElegido(); };
            cmdCerrar.Click += delegate { Close(); };

            FlowLayoutPanel busqueda = EstiloCompras.Linea();
            EstiloCompras.EnLinea(busqueda, rbtNumero, 10, 6);
            EstiloCompras.EnLinea(busqueda, rbtComentario, 8, 6);
            EstiloCompras.EnLinea(busqueda, txtBusqueda, 12, 4);
            EstiloCompras.EnLinea(busqueda, cmdBuscar, 10, 2);
            EstiloCompras.EnLinea(busqueda, cmdRecientes, 8, 2);
            FlowLayoutPanel acciones = EstiloCompras.Linea();
            EstiloCompras.EnLinea(acciones, cmdAgregar, 10, 2);
            EstiloCompras.EnLinea(acciones, cmdImprimir, 8, 2);
            EstiloCompras.EnLinea(acciones, cmdCerrar, 8, 2);

            EstiloCompras.GrillaDeLista(grilla);
            grilla.CellDoubleClick += delegate (object s, DataGridViewCellEventArgs ev)
            {
                if (ev.RowIndex >= 0)
                {
                    ImprimirElegido();
                }
            };
            Control tarjeta = Tarjeta("Ajustes", grilla, out cabecera);

            lblAviso.TextAlign = ContentAlignment.MiddleLeft;
            lblAviso.ForeColor = TextoSecundario;

            TableLayoutPanel raiz = EstiloCompras.Raiz(62, 82, 0, 26);
            EstiloCompras.Fila(raiz, EstiloCompras.Encabezado(TituloVentana,
                "Ajustes y traslados de inventario registrados. Doble clic en un ajuste para ver su comprobante."), 0, 3);
            EstiloCompras.Fila(raiz, EstiloCompras.Filtros(busqueda, acciones), 1, 0);
            EstiloCompras.Fila(raiz, tarjeta, 2, 1);
            EstiloCompras.Fila(raiz, lblAviso, 3, 2);
            Controls.Clear();
            Controls.Add(raiz);
            ResumeLayout(true);
        }

        // ---------------------------------------------------------------- lista

        private void Buscar()
        {
            string texto = txtBusqueda.Text.Trim();
            if (rbtNumero.Checked && texto.Length > 0 && (texto.Length > 12 || !texto.All(char.IsDigit)))
            {
                MessageBox.Show(this, "El número de ajuste lleva solo dígitos.", TituloVentana, MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtBusqueda.Focus();
                return;
            }
            Cargar(rbtNumero.Checked ? texto : null, rbtNumero.Checked ? null : texto);
            txtBusqueda.Focus();
            txtBusqueda.SelectAll();
        }

        private void Cargar(string numero, string comentario, string seleccionar = null)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                DataTable datos = ajustes.Listar(numero, comentario);
                bool recortado = datos.Rows.Count > AjustesInventario.MaximoLista;
                if (recortado)
                {
                    datos.Rows.RemoveAt(datos.Rows.Count - 1);
                }
                grilla.DataSource = datos;
                EstiloCompras.Columna(grilla.Columns["numero"], "Número", 14);
                EstiloCompras.Columna(grilla.Columns["fecha"], "Fecha", 10);
                grilla.Columns["fecha"].DefaultCellStyle.Format = "dd/MM/yyyy";
                EstiloCompras.Columna(grilla.Columns["comentario1"], "Comentario 1", 34);
                EstiloCompras.Columna(grilla.Columns["comentario2"], "Comentario 2", 34);
                EstiloCompras.Columna(grilla.Columns["estado"], "Estado", 8);
                if (seleccionar != null)
                {
                    foreach (DataGridViewRow fila in grilla.Rows)
                    {
                        if (Convert.ToString(fila.Cells["numero"].Value).Trim() == seleccionar)
                        {
                            grilla.CurrentCell = fila.Cells[0];
                            break;
                        }
                    }
                }
                ActualizarContador(grilla, cabecera, "Ajustes");
                lblAviso.Text = datos.Rows.Count == 0 ? "No hay ajustes con esa búsqueda."
                    : recortado ? "Se muestran los " + AjustesInventario.MaximoLista + " más recientes: use la búsqueda para encontrar los anteriores." : "";
                cmdImprimir.Enabled = datos.Rows.Count > 0;
            }
            catch (Exception ex)
            {
                RegistroErrores.Registrar(ex, "Entradas y Salidas: listado");
                MessageBox.Show("No se pudo consultar los ajustes.\n\n" + ex.Message, TituloVentana, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        // ---------------------------------------------------------------- acciones

        private Principal Sistema()
        {
            return MdiParent as Principal;
        }

        private void Agregar()
        {
            Principal principal = Sistema();
            if (principal == null || principal.usuarioActual == null)
            {
                MessageBox.Show(this, "Abra esta pantalla desde el menú del sistema.", TituloVentana, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DocumentoAjuste grabado = null;
            using (frmAjusteInventario ventana = new frmAjusteInventario(ajustes, Convert.ToString(principal.usuarioActual.Id),
                Convert.ToString(principal.usuarioActual.IpPc)))
            {
                if (ventana.ShowDialog(this) == DialogResult.OK)
                {
                    grabado = ventana.Documento;
                }
            }
            if (grabado == null)
            {
                return;
            }
            txtBusqueda.Clear();
            Cargar(null, null, grabado.Numero);
            if (MessageBox.Show(this, "Quedó grabado el ajuste " + grabado.Numero + ".\n\n¿Ver el comprobante?", TituloVentana,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                Imprimir(grabado.Numero, grabado.Fecha);
            }
        }

        private void ImprimirElegido()
        {
            if (grilla.CurrentRow == null)
            {
                return;
            }
            object fecha = grilla.CurrentRow.Cells["fecha"].Value;
            Imprimir(Convert.ToString(grilla.CurrentRow.Cells["numero"].Value).Trim(),
                fecha == null || fecha == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(fecha));
        }

        private void Imprimir(string numero, DateTime fecha)
        {
            ComprobanteAjuste comprobante = new ComprobanteAjuste();
            try
            {
                comprobante.Lineas = ajustes.Lineas(numero);
                if (comprobante.Lineas.Rows.Count == 0)
                {
                    MessageBox.Show(this, "El ajuste " + numero + " no tiene líneas registradas.", TituloVentana, MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }
                comprobante.Sucursal = ajustes.NombreSucursal(Convert.ToString(comprobante.Lineas.Rows[0]["sucursal"]).Trim());
            }
            catch (Exception ex)
            {
                RegistroErrores.Registrar(ex, "Entradas y Salidas: comprobante");
                MessageBox.Show(this, "No se pudo consultar el ajuste.\n\n" + ex.Message, TituloVentana, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Principal principal = Sistema();
            comprobante.Empresa = principal != null && principal.empresaActual != null ? principal.empresaActual.Nombre : "";
            comprobante.Rif = principal != null && principal.empresaActual != null ? principal.empresaActual.Rif : "";
            comprobante.Numero = numero;
            comprobante.Fecha = fecha;
            comprobante.VistaPrevia(this);
        }
    }
}
