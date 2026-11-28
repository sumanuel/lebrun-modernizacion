using System.Drawing;
using System.Windows.Forms;
using static lebrun.formularios.compras.EstiloCompras;
using static lebrun.formularios.gerencial.EstiloGerencial;

namespace lebrun.formularios.compras
{
    // Aspecto de la lista de Otras Cuentas x Pagar.
    public partial class lbxServicios
    {
        private Label cabeceraLista;

        private void AplicarDiseno()
        {
            SuspendLayout();
            PrepararVentana(this, new Size(1080, 620));
            MinimumSize = new Size(960, 480);
            Text = "Otras Cuentas x Pagar";

            // busqueda
            FlowLayoutPanel buscar = Linea();
            Seccion(buscar, "Buscar por");
            radioButton1.Text = "Número";
            radioButton2.Text = "Proveedor";
            radioButton3.Text = "Fecha";
            foreach (RadioButton opcionBusqueda in new[] { radioButton1, radioButton2, radioButton3 })
            {
                opcionBusqueda.AutoSize = true;
                EnLinea(buscar, opcionBusqueda, 4, 6);
            }
            RotuloEnLinea(buscar, lblDesde, "Desde", 14);
            dateTimeDesde.Width = 105;
            EnLinea(buscar, dateTimeDesde, 4, 4);
            RotuloEnLinea(buscar, lblHasta, "Hasta", 10);
            dateTimeHasta.Width = 105;
            EnLinea(buscar, dateTimeHasta, 4, 4);
            txtBusqueda.BorderStyle = BorderStyle.FixedSingle;
            txtBusqueda.Font = new Font(Fuente, 10F);
            txtBusqueda.Width = 270;
            EnLinea(buscar, txtBusqueda, 14, 4);
            Boton(btnBuscar, "Buscar", true);
            btnBuscar.Size = new Size(100, 28);
            EnLinea(buscar, btnBuscar, 12, 3);

            // estados que se muestran
            FlowLayoutPanel mostrar = Linea();
            Seccion(mostrar, "Mostrar");
            foreach (CheckBox estado in new[] { checkCarga, checkTransito, checkLiquidada, checkAnuladas })
            {
                estado.AutoSize = true;
                EnLinea(mostrar, estado, 4, 6);
            }

            // acciones sobre el documento elegido
            FlowLayoutPanel acciones = Linea();
            Boton(btnCargar, "Cargar", true);
            Boton(btnModificar, "Modificar", false);
            Boton(btnVer, "ISLR", false);
            Boton(btnOpciones, "Opciones", false);
            Boton(btnSalir, "Cerrar", false);
            int orden = 0;
            foreach (Button b in new[] { btnCargar, btnModificar, btnVer, btnOpciones, btnSalir })
            {
                b.Size = new Size(108, 28);
                EnLinea(acciones, b, orden == 0 ? 8 : 6, 2, orden++);
            }

            GrillaDeLista(dataGridView1);
            dataGridView1.AllowUserToResizeColumns = false;
            dataGridView1.Margin = new Padding(0);
            dataGridView1.CellFormatting += colorearEstado;
            dataGridView1.DataBindingComplete += delegate { contarDocumentos(); };
            Control lista = Tarjeta("Documentos", dataGridView1, out cabeceraLista);
            lista.Margin = new Padding(0);

            TableLayoutPanel raiz = Raiz(66, 112, 0);
            Fila(raiz, Encabezado("Otras Cuentas x Pagar", "Documentos por pagar: cargar, modificar, aplicar la retención de ISLR y abrir sus opciones."), 0, 3);
            Control filtros = Filtros(buscar, mostrar, acciones);
            Fila(raiz, filtros, 1, 0);
            Fila(raiz, lista, 2, 1);

            Controls.Clear();
            Controls.Add(raiz);
            ResumeLayout(true);
        }

        private void contarDocumentos()
        {
            ActualizarContador(dataGridView1, cabeceraLista, "Documentos");
        }

        private void colorearEstado(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 7 || e.Value == null)
            {
                return;
            }

            string estado = e.Value.ToString();

            if (estado == "En Carga")
            {
                e.CellStyle.ForeColor = Color.FromArgb(176, 96, 0);
            }
            else if (estado == "Anulada")
            {
                e.CellStyle.ForeColor = Negativo;
            }
        }

        // Columnas de la lista; se repite cada vez que se vuelve a consultar.
        private void configurarColumnas()
        {
            dataGridView1.Columns[2].Visible = false;
            dataGridView1.Columns[9].Visible = false;

            Columna(dataGridView1.Columns[0], "Número", 13);
            Columna(dataGridView1.Columns[1], "Sufijo", 6);
            Columna(dataGridView1.Columns[3], "Código", 9);
            Columna(dataGridView1.Columns[4], "Proveedor", 32);
            Columna(dataGridView1.Columns[5], "Fecha", 9);
            Columna(dataGridView1.Columns[6], "Hora", 8);
            Columna(dataGridView1.Columns[7], "Estado", 10);
            Columna(dataGridView1.Columns[8], "Monto", 12, true);
            Columna(dataGridView1.Columns[10], "Tipo", 5);

            dataGridView1.Columns[5].DefaultCellStyle.Format = "dd/MM/yyyy";
            dataGridView1.Columns[8].DefaultCellStyle.Format = "n2";
        }
    }
}
