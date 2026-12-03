using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using lebrun.clases.producto;
using lebrun.clasesData;
using lebrun.formularios.compras;
using static lebrun.formularios.gerencial.EstiloGerencial;

namespace lebrun.formularios.productos
{
    // Codigo de Transacciones (Inventario > Fichero): activar o desactivar las transacciones de inventario de esta empresa. Las desactivadas
    // no se ofrecen en Entradas y Salidas. Solo cambia el estado (adminvtran_estado): no crea, renombra ni borra codigos.
    public class lbxCodigosTransaccion : Form
    {
        private const string TituloVentana = "Código de Transacciones";

        private readonly AjustesInventario ajustes = new AjustesInventario();
        private readonly DataGridView grilla = new DataGridView();
        private readonly Button cmdGuardar = new Button();
        private readonly Button cmdCerrar = new Button();
        private readonly Label lblAviso = new Label();
        private Label cabecera;
        private bool guardando;

        protected override void OnLoad(EventArgs e)
        {
            Armar();
            Cargar();
            base.OnLoad(e);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            grilla.EndEdit();
            if (Cambios().Count > 0 &&
                MessageBox.Show(this, "Hay cambios sin guardar.\n\n¿Cerrar sin guardarlos?", TituloVentana, MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                e.Cancel = true;
            }
            base.OnFormClosing(e);
        }

        private void Armar()
        {
            SuspendLayout();
            Text = TituloVentana;
            EstiloCompras.PrepararVentana(this, new Size(760, 500));
            MinimumSize = new Size(700, 440);
            StartPosition = FormStartPosition.CenterParent;

            EstiloCompras.Boton(cmdGuardar, "Guardar", true);
            EstiloCompras.Boton(cmdCerrar, "Cerrar", false);
            cmdGuardar.Size = new Size(110, 28);
            cmdCerrar.Size = new Size(90, 28);
            cmdGuardar.Click += delegate { Guardar(); };
            cmdCerrar.Click += delegate { Close(); };
            FlowLayoutPanel acciones = EstiloCompras.Linea();
            EstiloCompras.EnLinea(acciones, cmdGuardar, 10, 2);
            EstiloCompras.EnLinea(acciones, cmdCerrar, 8, 2);

            EstiloGrilla(grilla);
            grilla.AllowUserToAddRows = false;
            grilla.AllowUserToDeleteRows = false;
            grilla.MultiSelect = false;
            grilla.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grilla.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grilla.EditMode = DataGridViewEditMode.EditOnEnter;
            DataGridViewCheckBoxColumn activa = new DataGridViewCheckBoxColumn();
            activa.Name = "activa";
            grilla.Columns.Add(activa);
            grilla.Columns.Add("codigo", "");
            grilla.Columns.Add("descripcion", "");
            grilla.Columns.Add("version", "");
            EstiloCompras.Columna(grilla.Columns["activa"], "Activa", 10);
            EstiloCompras.Columna(grilla.Columns["codigo"], "Código", 12);
            EstiloCompras.Columna(grilla.Columns["descripcion"], "Descripción", 46);
            EstiloCompras.Columna(grilla.Columns["version"], "En el sistema nuevo", 32);
            foreach (DataGridViewColumn c in grilla.Columns)
            {
                c.ReadOnly = c.Name != "activa";
                c.SortMode = DataGridViewColumnSortMode.NotSortable;
            }
            // la casilla se toma apenas se marca, sin esperar a salir de la celda
            grilla.CurrentCellDirtyStateChanged += delegate
            {
                if (grilla.IsCurrentCellDirty)
                {
                    grilla.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            };
            grilla.CellValueChanged += delegate { ActualizarBoton(); };
            Control tarjeta = Tarjeta("Transacciones", grilla, out cabecera);

            lblAviso.TextAlign = ContentAlignment.MiddleLeft;
            lblAviso.ForeColor = TextoSecundario;

            TableLayoutPanel raiz = EstiloCompras.Raiz(62, 46, 0, 40);
            EstiloCompras.Fila(raiz, EstiloCompras.Encabezado(TituloVentana,
                "Desmarque las transacciones que esta empresa no usa: dejan de ofrecerse en Entradas y Salidas."), 0, 3);
            EstiloCompras.Fila(raiz, EstiloCompras.Filtros(acciones), 1, 0);
            EstiloCompras.Fila(raiz, tarjeta, 2, 1);
            EstiloCompras.Fila(raiz, lblAviso, 3, 2);
            Controls.Clear();
            Controls.Add(raiz);
            ResumeLayout(true);
        }

        private void Cargar()
        {
            guardando = true;       // mientras se llena no hay cambios que avisar
            try
            {
                grilla.Rows.Clear();
                foreach (DataRow r in ajustes.TransaccionesConEstado().Rows)
                {
                    string codigo = Convert.ToString(r["tab_codigo"]).Trim();
                    bool activa = Convert.ToString(r["estatus"]).Trim() != "0";
                    int i = grilla.Rows.Add(activa, codigo, Convert.ToString(r["tab_descri"]).Trim(),
                        AjustesInventario.EstaEnEstaVersion(codigo) ? "Disponible" : "Todavía no");
                    grilla.Rows[i].Tag = activa;      // estado guardado
                }
                cabecera.Text = "Transacciones  ·  " + grilla.Rows.Count;
                lblAviso.Text = "El cambio vale para el sistema nuevo. ModelSoft sigue ofreciendo todas.";
            }
            catch (AjusteNoPermitido ex)
            {
                lblAviso.ForeColor = Negativo;
                lblAviso.Text = "No se pueden mostrar las transacciones.";
                MessageBox.Show(ex.Message, TituloVentana, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                RegistroErrores.Registrar(ex, "Codigo de transacciones: listado");
                MessageBox.Show("No se pudo consultar las transacciones.\n\n" + ex.Message, TituloVentana, MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            finally
            {
                guardando = false;
                ActualizarBoton();
            }
        }

        private Dictionary<string, bool> Cambios()
        {
            Dictionary<string, bool> cambios = new Dictionary<string, bool>();
            foreach (DataGridViewRow fila in grilla.Rows)
            {
                bool activa = Convert.ToBoolean(fila.Cells["activa"].Value);
                if (fila.Tag is bool && activa != (bool)fila.Tag)
                {
                    cambios[Convert.ToString(fila.Cells["codigo"].Value)] = activa;
                }
            }
            return cambios;
        }

        private void ActualizarBoton()
        {
            if (!guardando)
            {
                cmdGuardar.Enabled = Cambios().Count > 0;
            }
        }

        private void Guardar()
        {
            grilla.EndEdit();
            Dictionary<string, bool> cambios = Cambios();
            if (cambios.Count == 0)
            {
                return;
            }
            Principal principal = MdiParent as Principal;
            if (principal == null || principal.usuarioActual == null)
            {
                MessageBox.Show(this, "Abra esta pantalla desde el menú del sistema.", TituloVentana, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            List<string> detalle = new List<string>();
            foreach (KeyValuePair<string, bool> cambio in cambios)
            {
                detalle.Add(cambio.Key + (cambio.Value ? ": se activa" : ": se desactiva"));
            }
            if (MessageBox.Show(this, string.Join("\n", detalle.ToArray()) + "\n\n¿Guardar?", TituloVentana, MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }
            try
            {
                ajustes.CambiarEstados(cambios, Convert.ToString(principal.usuarioActual.Id), Convert.ToString(principal.usuarioActual.IpPc));
            }
            catch (Exception ex)
            {
                RegistroErrores.Registrar(ex, "Codigo de transacciones: guardar");
                MessageBox.Show(this, "No se pudo guardar.\n\n" + ex.Message, TituloVentana, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Cargar();
            MessageBox.Show(this, "Cambios guardados.", TituloVentana, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
