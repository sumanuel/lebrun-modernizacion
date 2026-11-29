using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using lebrun.formularios.complementos;
using lebrun.clases.producto;
using lebrun.clasesData;

namespace lebrun.formularios.productos
{
    // Ultimo paso del alta de un producto: el proveedor es obligatorio y el producto se graba aqui, junto con el.
    public partial class frmAsignarProveedor : Form
    {
        Productos producto;
        lbxProveedores proveedores;

        // La entrega la ficha: graba el producto completo con el proveedor, el pais y la moneda. Si falla, lanza el error.
        public Action<string, string, string> Grabar;


        public frmAsignarProveedor()
        {
            InitializeComponent();
            txtCodProv.TextChanged += txtCodProv_TextChanged;
            FormClosing += frmAsignarProveedor_FormClosing;
        }

        private void button5_Click(object sender, EventArgs e)
        {
            proveedores = lbxProveedores.DefInstance;
            proveedores.destino(this, this.Name);
            proveedores.Proviene = "Asginar Proveedor";
            proveedores.Show();

        }

        private void frmAsignarProveedor_Load(object sender, EventArgs e)
        {
            producto = new Productos();
            producto.llenarComboxPais(cmdPdO);
            producto.llenarComboxMoneda(cmdMoneda);
        }

        private void frmAsignarProveedor_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (DialogResult == DialogResult.OK || e.CloseReason != CloseReason.UserClosing)
            {
                return;
            }

            if (MessageBox.Show("El producto todavía no se ha grabado: necesita un proveedor.\n\n¿Cerrar esta ventana y volver a la ficha sin grabar?",
                "Pregunta", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
            {
                e.Cancel = true;
            }
        }

        private void frmAsignarProveedor_FormClosed(object sender, FormClosedEventArgs e)
        {
            if (proveedores != null && !proveedores.IsDisposed && proveedores.Visible)
            {
                proveedores.Close();
            }
        }

        private void frmAsignarProveedor_Shown(object sender, EventArgs e)
        {
            txtCodProd.ReadOnly=true;
            txtDesProd.ReadOnly = true;
            txtCodProv.ReadOnly = true;
            txtDesProv.ReadOnly = true;
        }

        private void btnLimpiar_Click(object sender, EventArgs e)
        {
            txtCodProv.Clear();
            txtDesProv.Clear();
        }

        private void BtnRegistra_Click(object sender, EventArgs e)
        {
            if (txtCodProv.Text == "" || txtDesProv.Text == "")
            {
                Advertir("El Proveedor Es Un Campo Obligatorio!!", button5);
                return;
            }

            string codigoPais = producto.CodigoDePais(cmdPdO.Text);

            if (codigoPais == "")
            {
                Advertir("Seleccione el país de origen.", cmdPdO);
                return;
            }

            if (!cmdMoneda.Items.Contains(cmdMoneda.Text))
            {
                Advertir("Seleccione la moneda.", cmdMoneda);
                return;
            }

            try
            {
                Grabar(txtCodProv.Text, codigoPais, cmdMoneda.Text);
            }
            catch (Exception ex)
            {
                RegistroErrores.Registrar(ex, "Crear el producto " + txtCodProd.Text);
                MessageBox.Show("No se grabó el producto.\n\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MessageBox.Show("Se Creado El Producto Con Exito!!", "EXITO", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
        }

        private static void Advertir(string mensaje, Control control)
        {
            MessageBox.Show(mensaje, "ADVERTENCIA", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            control.Focus();
        }

        // La lista de proveedores escribe el codigo elegido: con el se proponen el pais y la moneda de su ficha.
        private void txtCodProv_TextChanged(object sender, EventArgs e)
        {
            if (producto == null)
            {
                return;
            }

            string pais = "";
            string moneda = "";

            if (txtCodProv.Text != "")
            {
                producto.PaisYMonedaDeProveedor(txtCodProv.Text, out pais, out moneda);
            }

            cmdPdO.Text = pais;
            cmdMoneda.Text = moneda;
        }

        private void txtCodProv_KeyPress(object sender, KeyPressEventArgs e)
        {
            if ((txtCodProv.Text.Length > 0 && e.KeyChar == 13))
            {
                cmdPdO.Focus();
            }
        }

        private void cmdPdO_KeyPress(object sender, KeyPressEventArgs e)
        {
            if ((txtCodProv.Text.Length > 0 && e.KeyChar == 13))
            {
                cmdMoneda.Focus();
            }
        }

        private void cmdMoneda_KeyPress(object sender, KeyPressEventArgs e)
        {
            if ((txtCodProv.Text.Length > 0 && e.KeyChar == 13))
            {
                BtnRegistra.Focus();
            }
        }
    }
}