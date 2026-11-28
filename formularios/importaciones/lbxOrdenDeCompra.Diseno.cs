using System.Drawing;
using System.Windows.Forms;
using lebrun.formularios.compras;
using static lebrun.formularios.compras.EstiloCompras;
using static lebrun.formularios.gerencial.EstiloGerencial;

namespace lebrun.formularios.importaciones
{
    // Aspecto de la lista de ordenes de compra.
    public partial class lbxOrdenDeCompra
    {
        private Label cabeceraLista;

        private void AplicarDiseno()
        {
            SuspendLayout();
            PrepararVentana(this, new Size(1080, 600));
            MinimumSize = new Size(900, 470);

            FlowLayoutPanel buscar = Linea();
            Seccion(buscar, "Buscar por");
            radioButton1.Text = "Código del proveedor";
            radioButton2.Text = "Nombre del proveedor";
            radioButton3.Text = "Documento";
            foreach (RadioButton opcionBusqueda in new[] { radioButton1, radioButton2, radioButton3 })
            {
                opcionBusqueda.AutoSize = true;
                opcionBusqueda.ForeColor = Color.Black;
                EnLinea(buscar, opcionBusqueda, 4, 6);
            }
            txtBusqueda.BorderStyle = BorderStyle.FixedSingle;
            txtBusqueda.Font = new Font(Fuente, 10F);
            txtBusqueda.Width = 270;
            EnLinea(buscar, txtBusqueda, 14, 4);
            Label ayuda = new Label();
            RotuloEnLinea(buscar, ayuda, "Escriba y presione Enter", 10);

            FlowLayoutPanel acciones = Linea();
            Boton(button1, "Cargar", true);
            Boton(button2, "Modificar", false);
            Boton(button3, "Ver", false);
            Boton(btnImpNacional, "Imprimir", false);
            Boton(button4, "Cerrar", false);
            int orden = 0;
            foreach (Button b in new[] { button1, button2, button3, btnImpNacional, button4 })
            {
                b.Size = new Size(108, 28);
                EnLinea(acciones, b, orden == 0 ? 8 : 6, 2, orden++);
            }
            // esta oculto en el disenador y sigue oculto
            EnLinea(acciones, btnImpImportada, 6, 2, orden);

            GrillaDeLista(dataGridView1);
            dataGridView1.RowHeadersVisible = false;
            dataGridView1.Margin = new Padding(0);
            dataGridView1.DataBindingComplete += delegate { configurarColumnas(); };
            Control lista = Tarjeta("Órdenes de compra", dataGridView1, out cabeceraLista);
            lista.Margin = new Padding(0);

            TableLayoutPanel raiz = Raiz(66, 80, 0);
            Fila(raiz, Encabezado("Órdenes de compra", "Órdenes de compra de productos: cargar, modificar, ver e imprimir."), 0, 2);
            Fila(raiz, Filtros(buscar, acciones), 1, 0);
            Fila(raiz, lista, 2, 1);

            Controls.Clear();
            Controls.Add(raiz);
            ResumeLayout(true);
        }

        private void configurarColumnas()
        {
            ajustar("Correlativo", "Orden", 11);
            ajustar("Tipo Doc", "Tipo", 6);
            ajustar("Orden Compra", "Orden de compra", 12);
            ajustar("Documento", "Referencia", 12);
            ajustar("Sufijo", "Sufijo", 6);
            ajustar("Concepto", "Observaciones", 26);
            ajustar("Cod Proveedor", "Código", 10);
            ajustar("Nombre Proveedor", "Proveedor", 30);
            ActualizarContador(dataGridView1, cabeceraLista, "Órdenes de compra");
        }

        private void ajustar(string columna, string titulo, float peso)
        {
            if (dataGridView1.Columns.Contains(columna))
            {
                Columna(dataGridView1.Columns[columna], titulo, peso);
            }
        }
    }
}
