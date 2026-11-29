using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using lebrun.clases.producto;
using lebrun.clasesData;
namespace lebrun.formularios.productos
{
    public partial class lbxElimiPromo : Form
    {
        Productos productos;
        private DataTable dt;
        private DataRow porTerminar;   // la promocion que se pidio eliminar, aunque despues se marque otra fila
        public string idPc;
        public string ipPc;
        public string modulo = "Eliminacion De Promo";
        public lbxElimiPromo()
        {
            InitializeComponent();
            Text = "Eliminacion De Promociones";
            this.ttmensajes.SetToolTip(this.btnSalir, "Salir");
            this.ttmensajes.SetToolTip(this.btnCancelar, "Cancelar");
            this.ttmensajes.SetToolTip(this.btnEliminar, "Eliminar");
            this.ttmensajes.SetToolTip(this.btnAgreUnidad, "Aceptar");
        }
        public void colorActivo()
        {
            for (int i = 0; i < dataGridView1.Rows.Count; i++)
            {
                string val = dataGridView1.Rows[i].Cells["Status"].Value.ToString();
                if (val == "Activo")
                {
                    dataGridView1.Rows[i].DefaultCellStyle.BackColor = Color.Green;
                }
            }

        }

        private void lbxElimiPromo_Load(object sender, EventArgs e)
        {
            productos = new Productos();
            dataGridView1.DataBindingComplete += delegate { colorActivo(); };
            Cargar();
            groupBox2.Visible = false;
        }

        private void Cargar()
        {
            dt = productos.eliminarPromo(txtCodigo.Text);
            this.dataGridView1.DataSource = dt;

            if (dataGridView1.Columns.Count == 0)
            {
                return;
            }

            string[,] titulos =
            {
                { "prom_lista", "Lista" }, { "prom_undmed", "Medida" }, { "prom_undpro", "Medida promo" },
                { "prom_canreq", "Requerida" }, { "prom_cantpro", "Otorgada" }, { "porm_precio", "Precio" },
                { "prom_multiplo", "Multiplo" }, { "desde", "Desde" }, { "hasta", "Hasta" },
                { "prom_observ", "Observacion" }, { "Status", "Estado" }
            };

            for (int i = 0; i < titulos.GetLength(0); i++)
            {
                dataGridView1.Columns[titulos[i, 0]].HeaderText = titulos[i, 1];
            }

            dataGridView1.Columns["clave_desde"].Visible = false;
            dataGridView1.Columns["clave_hasta"].Visible = false;
            colorActivo();
        }

        private void btnEliminar_Click(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow == null)
            {
                MessageBox.Show("El producto no tiene promociones.", "Información", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            porTerminar = ((DataRowView)dataGridView1.CurrentRow.DataBoundItem).Row;

            if (porTerminar["Status"].ToString() == "Inactivo")
            {
                MessageBox.Show("Solo Se Puede Desactivar Una Promocion Activa o Programada !!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

            groupBox2.Visible = true;
            groupBox1.Visible = false;
            label3.Text = "¿Desea Eliminar Esta Promocion?";
        }

        private void btnSalir_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            groupBox2.Visible = false;
            groupBox1.Visible = true;
        }

        private void btnAgreUnidad_Click(object sender, EventArgs e)
        {
            groupBox2.Visible = false;
            groupBox1.Visible = true;

            try
            {
                productos.TerminarPromocion(txtCodigo.Text, porTerminar, idPc, ipPc, modulo);
            }
            catch (Exception ex)
            {
                RegistroErrores.Registrar(ex, "Eliminar una promocion del producto " + txtCodigo.Text);
                MessageBox.Show("No se eliminó la promoción.\n\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Cargar();
            MessageBox.Show("Se Desactivo Con Exito !!", "Exito", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}