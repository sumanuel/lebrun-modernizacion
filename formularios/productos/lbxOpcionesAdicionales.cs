using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

using lebrun.clases.complementos;

namespace lebrun.formularios.productos
{
    public partial class lbxOpcionesAdicionales : Form
    {
        public string frmProduct;
        public string ipMaq;
        public string IdMaq;


        public string IPMAQ
        {
            get { return ipMaq; ;}
            set { ipMaq = value; }
        }
        public string IDMAQ
        {
            get { return IdMaq; ;}
            set { IdMaq = value; }
        }
        public lbxOpcionesAdicionales()
        {
            InitializeComponent();
            button2.Click += button2_Click;
            button3.Click += button3_Click;

            // Ubicacion Fisica no tiene pantalla en este sistema: se oculta el boton y se recoge la ventana.
            int sobra = button4.Bottom - button3.Bottom;
            button4.Visible = false;
            groupBox2.Height -= sobra;
            ClientSize = new System.Drawing.Size(ClientSize.Width, ClientSize.Height - sobra);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            frmUnidaXProducto unixProd = new frmUnidaXProducto();
            unixProd.txtCodProd.Text = txtCodProd.Text;
            unixProd.txtDesProd.Text = txtDescProduc.Text;
            unixProd.codigoProd = txtCodProd.Text;
            unixProd.ipPc = IPMAQ;
            unixProd.idPc = IDMAQ;
            unixProd.modulo = "opciones adicionales";
            unixProd.Show();
            this.Close();
        }

        // Precios de venta: la pantalla de Cambio de Precio con el producto ya cargado.
        private void button2_Click(object sender, EventArgs e)
        {
            if (ProductoListo())
            {
                frmCambioPrecio precios = new frmCambioPrecio();
                precios.Show();
                precios.CargarProducto(txtCodProd.Text);
            }
        }

        // Promociones: la pantalla Off con el producto ya cargado.
        private void button3_Click(object sender, EventArgs e)
        {
            if (ProductoListo())
            {
                frmPromociones promociones = new frmPromociones();
                promociones.Show();
                promociones.CargarProducto(txtCodProd.Text);
            }
        }

        // Los precios y las promociones necesitan un producto activo y con unidad de medida.
        private bool ProductoListo()
        {
            DataTable producto = new Producto().buscarProductoUnico(txtCodProd.Text);
            string problema = null;

            if (producto.Rows.Count == 0)
            {
                problema = "El producto está inactivo: no se le pueden asignar precios ni promociones.";
            }
            else if (producto.Rows[0]["Unidad"].ToString() == "")
            {
                problema = "Primero asigne la unidad de medida del producto (botón «Unidad De Medida»).";
            }

            if (problema != null)
            {
                MessageBox.Show(problema, "Información", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            return problema == null;
        }

        private void lbxOpcionesAdicionales_Load(object sender, EventArgs e)
        {

        }
    }
}
