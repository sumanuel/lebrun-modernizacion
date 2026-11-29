using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using lebrun.formularios.productos;
using lebrun.clases.producto;
using MySql.Data.MySqlClient;
using lebrun.clasesData;
using lebrun.formularios.complementos;

namespace lebrun.formularios.productos
{
    public partial class frmMantProductos : Form
    {
        private Productos productos;
        DataSet ds=new DataSet();
        AutoCompleteStringCollection source = new AutoCompleteStringCollection();
        AutoCompleteStringCollection source1 = new AutoCompleteStringCollection();
        AutoCompleteStringCollection source2 = new AutoCompleteStringCollection();
        public string codCategoria;
        public string eleccion;
        public string idPc;
        public string ipPc;
        public string modulo;
        string[] campoDatos = new string[21];

        public frmMantProductos()
        {
            InitializeComponent();
            cmdDescEdit.DropDownStyle = ComboBoxStyle.DropDownList;
            cmdEstado.DropDownStyle = ComboBoxStyle.DropDownList;
            cmdProced.DropDownStyle = ComboBoxStyle.DropDownList;
            cmdIva.DropDownStyle = ComboBoxStyle.DropDownList;
            this.ttmensajes.SetToolTip(this.BtnRegistra, "Registra");
            this.ttmensajes.SetToolTip(this.btnActulizar, "Actualizar");
            this.ttmensajes.SetToolTip(this.btnCancelar, "Cancelar");
            this.ttmensajes.SetToolTip(this.btnLimpiar, "Limpiar");
            this.ttmensajes.SetToolTip(this.button1, "Categoria");
            this.ttmensajes.SetToolTip(this.button2, "buscar Sub-Categoria");
            this.ttmensajes.SetToolTip(this.button3, "Buscar Arancel");
            this.ttmensajes.SetToolTip(this.button4, "Buscar Iva");
            txtCodigo.Leave += txtCodigo_Leave;
            txtCapacidad.KeyPress += txtCapacidad_KeyPress;
            LimitarLargos();
        }

        // Largo de las columnas de adminv: lo que no cabe se recorta sin avisar o hace fallar el guardado.
        private void LimitarLargos()
        {
            txtObser1.MaxLength = txtObser2.MaxLength = txtObser3.MaxLength = 120;
            txtExMax.MaxLength = txtExMin.MaxLength = txtAlto.MaxLength = txtAncho.MaxLength = 6;
            txtVolume.MaxLength = 5;
            txtGPD.MaxLength = 3;
        }

        private void button3_Click(object sender, EventArgs e)
        {
            lbxArancel arancel = new lbxArancel();
            arancel.eleccion = "Selecionar";
            arancel.frmProduct = "Producto";
            arancel.aracelPasado+=new lbxArancel.aracelPD(ejecutarAracelSelec);
            arancel.arancelDPasado += new lbxArancel.aracelPDD(ejecutarAracelSelecDescrip);
            arancel.ShowDialog();
            txtArancel.Focus();
        }
        public void ejecutarAracelSelec(string datoArancel) 
        {
            txtArancel.Text = datoArancel;
        }
        public void ejecutarAracelSelecDescrip(string datoDesArancel) 
        {
            txtArancelD.Text = datoDesArancel;
        }

        private void frmMantProductos_Load(object sender, EventArgs e)
        {
            productos = new Productos();
                //Source();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            lbxALICU_IVA iva = new lbxALICU_IVA();
            iva.frmProduct = "Producto";
            iva.Show();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            
        }

        private void button2_Click(object sender, EventArgs e)
        {
            
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {

        }





        private void txtFabricate_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = char.IsNumber(e.KeyChar) || e.KeyChar == 8 ? false : true;
            cmdDescEdit.Focus();
        }

        private void cmdDescEdit_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = char.IsNumber(e.KeyChar) || e.KeyChar == 8 ? false : true;
            cmdProced.Focus();
        }

        private void cmdProced_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = char.IsNumber(e.KeyChar) || e.KeyChar == 8 ? false : true;
            cmdEstado.Focus();
        }

        private void cmdIva_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = char.IsNumber(e.KeyChar) || e.KeyChar == 8 ? false : true;
            txtPDD.Focus();
        }

        private void cmdEstado_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = char.IsNumber(e.KeyChar) || e.KeyChar == 8 ? false : true;
            cmdIva.Focus();
        }

        private void txtArancel_KeyPress(object sender, KeyPressEventArgs e)
        {
            txtComVenta.Focus();
        }

        private void txtPDD_KeyPress(object sender, KeyPressEventArgs e)
        {
            SoloDecimal((TextBox)sender, e);
            if ((txtPDD.Text.Length > 0 && e.KeyChar == 13))
            {
                txtComCobra.Focus();
            }
            
        }
        public void Source() 
        {

            DataTable dt = new DataTable();
            DataTable dt1 = new DataTable();
            DataTable dt2 = new DataTable();
            dt = productos.imformaAracel();
            foreach (DataRow row in dt.Rows) 
            {
                source.Add(Convert.ToString(row["ara_descri"]));
            }
        
        }

        private void txtArancel_TextChanged(object sender, EventArgs e)
        {
            txtArancel.AutoCompleteCustomSource = source;
            txtArancel.AutoCompleteMode = AutoCompleteMode.Suggest;
            txtArancel.AutoCompleteSource = AutoCompleteSource.CustomSource;
        }

        private void txtCodigo_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = char.IsNumber(e.KeyChar) || e.KeyChar == 8 ? false : true;

            txtCodigo.MaxLength = 15;
            if ((txtCodigo.Text.Length > 0 && e.KeyChar == 13))
            {
                if (RevisarCodigo())
                {
                    txtDescripcion.Focus();
                }
                else
                {
                    txtCodigo.Focus();
                }
            }

        }

        // Al dejar el codigo con Tab o con el raton se revisa igual que con Enter.
        private void txtCodigo_Leave(object sender, EventArgs e)
        {
            if (eleccion == "Agregar" && txtCodigo.Text != "" && !RevisarCodigo())
            {
                BeginInvoke((Action)(() => txtCodigo.Focus()));
            }
        }

        // Completa el codigo con ceros hasta 15 digitos. Si no son solo numeros o ya existe, avisa y lo borra.
        private bool RevisarCodigo()
        {
            string codigo = txtCodigo.Text.Trim();

            if (codigo == "")
            {
                return false;
            }

            if (!codigo.All(char.IsDigit))
            {
                txtCodigo.Clear();
                MessageBox.Show("El código solo admite números.", "Invalido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            codigo = codigo.PadLeft(15, '0');
            txtCodigo.Text = codigo;

            if (productos.validaCodProducto(codigo) != "0")
            {
                txtCodigo.Clear();
                MessageBox.Show("El Codigo Ya Existe!!", "Invalido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private void txtDescripcion_KeyPress(object sender, KeyPressEventArgs e)
        {
            if ((txtDescripcion.Text.Length > 0 && e.KeyChar == 13))
            {
                txtFabricate.Focus();
                txtFabricate.Text = txtCodigo.Text;
                txtFabricate.SelectionStart = 0;
                txtFabricate.SelectionLength = txtFabricate.Text.Length;

            }
        }

        private void button1_Click_1(object sender, EventArgs e)
        {
            lbxCategoria categoria = new lbxCategoria();
            categoria.categoriaPasado+=new lbxCategoria.categoriaPD(ejecutarCategoriaSelec);
            categoria.categoriaPDescrip += new lbxCategoria.categoriaPDD(ejecutarCategoriaSelecDescrip);
            categoria.Eleccion = "Seleccion Producto";
            categoria.frmProduct = "Producto";
            categoria.ShowDialog();
            txtCategoria.Focus();
        }
        public void ejecutarCategoriaSelec(string datoCategoria) 
        {
            txtCategoria.Text = datoCategoria;
        }
        public void ejecutarCategoriaSelecDescrip(string dataCategoriaDescrip) 
        {
            txtDescripCategoria.Text = dataCategoriaDescrip;
        }

        private void button2_Click_1(object sender, EventArgs e)
        {
            if (txtCategoria.Text != "")
            {
                lbxSubCategoria subCategoria = new lbxSubCategoria();
                subCategoria.eleccion = "Selecionar";
                subCategoria.codeCategoria = txtCategoria.Text;
                subCategoria.subCagoriaPasado += new lbxSubCategoria.subCategoriaPD(ejecutarSubCategoriaSelect);
                subCategoria.subCategoriaDescrip += new lbxSubCategoria.subCategoriaD(ejecutarSubCategoriaSelectD);
                subCategoria.frmProduct = "Producto";
                subCategoria.ShowDialog();
                txtSubCategoria.Focus();
            }
            else
            {
                MessageBox.Show("Debe Seleccionar Una Sub-Categoria", "Invalido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                button1.Focus();
            }
        }
        public void ejecutarSubCategoriaSelect(string datoSubcategoria) 
        {
            txtSubCategoria.Text = datoSubcategoria;
        }
        public void ejecutarSubCategoriaSelectD(string datoSubCategoria) 
        {
            txtDescripSubCategoria.Text = datoSubCategoria;
        }

        private void txtFabricate_KeyPress_1(object sender, KeyPressEventArgs e)
        {
            e.Handled = char.IsNumber(e.KeyChar) || e.KeyChar == 8 ? false : true;
            if ((cmdDescEdit.Text.Length > 0 && e.KeyChar == 13))
            {
                cmdDescEdit.Focus();
            }
        }

        private void cmdProced_KeyPress_1(object sender, KeyPressEventArgs e)
        {
            if ((cmdEstado.Text.Length > 0 && e.KeyChar == 13))
            {
                cmdEstado.Focus();
            }
            
        }

        private void cmdDescEdit_KeyPress_1(object sender, KeyPressEventArgs e)
        {
            if ((cmdProced.Text.Length > 0 && e.KeyChar == 13))
            {
                cmdProced.Focus();
            }
        }

        private void cmdEstado_KeyPress_1(object sender, KeyPressEventArgs e)
        {
            if (eleccion == "Modificar")
            {
                productos.exitProducto(txtCodigo.Text);
                if (productos.ExiteProdc != "0,00")
                {
                    MessageBox.Show("No puede Inactivar Producto, Comunicarse con Departamento Sistemas", "Invalido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else 
                {
                    if ((cmdIva.Text.Length > 0 && e.KeyChar == 13))
                    {
                        cmdIva.Focus();
                    }
                }
            }
            else
            {
               if ((cmdIva.Text.Length > 0 && e.KeyChar == 13))
               {
                cmdIva.Focus();
                }
            }
        }
        private void cmdIva_KeyPress_1(object sender, KeyPressEventArgs e)
        {
            if ((cmdIva.Text.Length > 0 && e.KeyChar == 13))
            {
                txtContenido.Focus();
                //if (cmdIva.Text != "GN")
                //{
                //    if (MessageBox.Show("¿Esta Seguro Que Desea Cambiar La Tasa Inpuesto?", "Pregunta", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
                //    {
                //        cmdIva.Focus();
                //    }
                //}
            }
        }



        private void txtArancel_KeyPress_1(object sender, KeyPressEventArgs e)
        {
            e.Handled = e.KeyChar == 8 ? false : true;
            if ((txtArancel.Text.Length > 0 && e.KeyChar == 13))
            {
                button1.Focus();
            }
        }

        public void txtCategoria_KeyPress(object sender, KeyPressEventArgs e)
        {
            if ((txtCategoria.Text.Length > 0 && e.KeyChar == 13))
            {
                button2.Focus();
            }
        }

        private void txtSubCategoria_KeyPress(object sender, KeyPressEventArgs e)
        {
            if ((txtSubCategoria.Text.Length > 0 && e.KeyChar == 13))
            {
                txtObser1.Focus();
            }
        }

        private void txtObser1_KeyPress(object sender, KeyPressEventArgs e)
        {
            if ((e.KeyChar == 13))
            {
                txtObser2.Focus();
            }
        }

        private void txtObser2_KeyPress(object sender, KeyPressEventArgs e)
        {
            if ((e.KeyChar == 13))
            {
                txtObser3.Focus();
            }
        }

        private void txtObser3_KeyPress(object sender, KeyPressEventArgs e)
        {
            if ((e.KeyChar == 13))
            {
                if (eleccion == "Agregar")
                {
                    BtnRegistra.Focus();
                }
                if (eleccion == "Modificar")
                {
                    btnActulizar.Focus();
                }

            }
        }

        private void txtArancelD_KeyPress(object sender, KeyPressEventArgs e)
        {
         
        }

        private void txtContenido_KeyPress(object sender, KeyPressEventArgs e)
        {
            SoloDecimal((TextBox)sender, e);
            if ((txtContenido.Text.Length > 0 && e.KeyChar == 13))
            {
                button3.Focus();
            }
        }

        private void txtComCobra_KeyPress(object sender, KeyPressEventArgs e)
        {
            SoloDecimal((TextBox)sender, e);
            if ((txtComCobra.Text.Length > 0 && e.KeyChar == 13))
            {
                txtComVenta.Focus();
            }
        }

        private void txtComVenta_KeyPress(object sender, KeyPressEventArgs e)
        {
            SoloDecimal((TextBox)sender, e);
            if ((txtComVenta.Text.Length > 0 && e.KeyChar == 13))
            {
                txtExMax.Focus();
            }

        }

        private void txtExMax_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = char.IsNumber(e.KeyChar) || e.KeyChar == 8 ? false : true;
            if ((txtExMax.Text.Length > 0 && e.KeyChar == 13))
            {
                txtExMin.Focus();
            }

        }

        private void txtExMin_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = char.IsNumber(e.KeyChar) || e.KeyChar == 8 ? false : true;
            if ((txtExMin.Text.Length > 0 && e.KeyChar == 13))
            {
                txtGPD.Focus();
            }
        }

        private void txtGPD_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = char.IsNumber(e.KeyChar) || e.KeyChar == 8 ? false : true;
            if ((txtGPD.Text.Length > 0 && e.KeyChar == 13))
            {
                txtAlto.Focus();
            }
        }

        private void txtAlto_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = char.IsNumber(e.KeyChar) || e.KeyChar == 8 ? false : true;
            if ((txtAlto.Text.Length > 0 && e.KeyChar == 13))
            {
                txtAncho.Focus();
            }
        }

        private void txtAncho_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = char.IsNumber(e.KeyChar) || e.KeyChar == 8 ? false : true;
            if ((txtAncho.Text.Length > 0 && e.KeyChar == 13))
            {
                txtVolume.Focus();
            }
        }

        private void txtVolume_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = char.IsNumber(e.KeyChar) || e.KeyChar == 8 ? false : true;
            if ((txtVolume.Text.Length > 0 && e.KeyChar == 13))
            {
                txtCapacidad.Focus();
            }
        }

        private void BtnRegistra_Click(object sender, EventArgs e)
        {
            if (validarCampos() || !NumerosValidos())
            {
                return;
            }

            if (!RevisarCodigo())
            {
                txtCodigo.Focus();
                return;
            }

            if (cmdIva.Text != "GN" && MessageBox.Show("¿Esta Seguro Que Desea Cambiar La Tasa Inpuesto?", "Pregunta",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
            {
                cmdIva.Focus();
                return;
            }

            FichaProducto ficha = LeerFicha();

            // El producto se graba al confirmar el proveedor; si esa ventana se cierra sin grabar, la ficha sigue abierta.
            using (frmAsignarProveedor proveedor = new frmAsignarProveedor())
            {
                proveedor.txtCodProd.Text = ficha.Codigo;
                proveedor.txtDesProd.Text = ficha.Descripcion;
                proveedor.Grabar = (codigoProveedor, codigoPais, moneda) =>
                    productos.CrearProducto(ficha, codigoProveedor, codigoPais, moneda, idPc, ipPc, modulo);

                if (proveedor.ShowDialog() == DialogResult.OK)
                {
                    this.Close();
                }
            }
        }

        // Lo que hay escrito en la ficha, con los decimales escritos con punto como los guarda la base.
        private FichaProducto LeerFicha()
        {
            return new FichaProducto
            {
                Codigo = txtCodigo.Text, Descripcion = txtDescripcion.Text, Categoria = txtCategoria.Text,
                SubCategoria = txtSubCategoria.Text, Editable = cmdDescEdit.Text, Estado = cmdEstado.Text, Iva = cmdIva.Text,
                Procedencia = cmdProced.Text, Arancel = txtArancel.Text, CodigoFabricante = txtFabricate.Text,
                Observacion1 = txtObser1.Text, Observacion2 = txtObser2.Text, Observacion3 = txtObser3.Text,
                Contenido = ConPunto(txtContenido), Capacidad = ConPunto(txtCapacidad), PorcentajeDescuento = ConPunto(txtPDD),
                ComisionVenta = ConPunto(txtComVenta), ComisionCobranza = ConPunto(txtComCobra),
                ExistenciaMaxima = txtExMax.Text, ExistenciaMinima = txtExMin.Text, Garantia = txtGPD.Text,
                Volumen = txtVolume.Text, Alto = txtAlto.Text, Ancho = txtAncho.Text
            };
        }

        private static string ConPunto(TextBox campo)
        {
            return campo.Text.Trim().Replace(",", ".");
        }

        // Las casillas decimales no pueden quedar vacias. Descuento y comision de venta admiten hasta 99,99.
        private bool NumerosValidos()
        {
            return EsNumero(txtContenido, "Contenido", null) && EsNumero(txtPDD, "Porcentaje de Descuento", 99.99m)
                && EsNumero(txtComCobra, "Comisión de Cobranza", null) && EsNumero(txtComVenta, "Comisión de Venta", 99.99m)
                && EsNumero(txtCapacidad, "Capacidad", null);
        }

        private static bool EsNumero(TextBox campo, string nombre, decimal? maximo)
        {
            decimal valor;

            if (decimal.TryParse(ConPunto(campo), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out valor)
                && decimal.Round(valor, 2) == valor && (maximo == null || valor <= maximo))
            {
                return true;
            }

            string pedido = maximo == null ? "un número" : "un número entre 0 y 99,99";
            MessageBox.Show("La casilla «" + nombre + "» debe tener " + pedido + ", con 2 decimales como máximo. Si no aplica, coloque 0.",
                "ADVERTENCIA", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            campo.Focus();
            campo.SelectAll();
            return false;
        }

        private bool validarCampos() 
        {
            bool ciclipe = false;
            if(txtCodigo.Text=="")
            {
                MessageBox.Show("El Codigo Es Un Campo Obligatorio!!","ADVERTENCIA", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                ciclipe = true;
            }
            if(txtDescripcion.Text=="")
            {
                MessageBox.Show("La DESCRIPCION Es Un Campo Obligatorio!!","ADVERTENCIA", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                ciclipe = true;
            }
            if (txtCategoria.Text == "" && txtDescripCategoria.Text == "")
            {
                MessageBox.Show("La CATEGORIA Es Un Campo Obligatorio!!","ADVERTENCIA", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                ciclipe = true;
            }
            if (txtArancel.Text == "" && txtArancelD.Text == "")
            {
                MessageBox.Show("La ARANCEL Es Un Campo Obligatorio!!", "ADVERTENCIA", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                ciclipe = true;
            }
            if (txtDescripSubCategoria.Text == "" && txtSubCategoria.Text == "")
            {
                MessageBox.Show("La SUB-CATEGORIA Es Un Campo Obligatorio!!", "ADVERTENCIA", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                ciclipe = true;
            }
            return ciclipe;
        }

        private void frmMantProductos_Shown(object sender, EventArgs e)
        {
            if(eleccion=="Agregar")
            {
                btnActulizar.Visible = false;

            }
            if (eleccion == "Modificar") 
            {
                BtnRegistra.Visible = false;
                txtCodigo.ReadOnly = true;
                btnLimpiar.Visible = false;
            }
            if (eleccion == "Visor")
            {
                btnLimpiar.Visible = false;
                BtnRegistra.Visible = false;
                btnActulizar.Visible = false;
                button1.Visible = false;
                button2.Visible = false;
                button3.Visible = false;
                button4.Visible = false;
                txtCodigo.ReadOnly = true;
                txtDescripcion.ReadOnly = true;
                txtFabricate.ReadOnly = true;
                cmdDescEdit.Enabled = false;
                cmdEstado.Enabled = false;
                cmdProced.Enabled = false;
                cmdIva.Enabled = false;
                txtArancel.ReadOnly = true;
                txtArancelD.ReadOnly = true;
                txtCategoria.ReadOnly = true;
                txtDescripCategoria.ReadOnly = true;
                txtSubCategoria.ReadOnly = true;
                txtDescripSubCategoria.ReadOnly = true;
                txtObser1.ReadOnly = true;
                txtObser2.ReadOnly = true;
                txtObser3.ReadOnly = true;
                txtPDD.ReadOnly = true;
                txtComCobra.ReadOnly = true;
                txtComVenta.ReadOnly = true;
                txtExMax.ReadOnly = true;
                txtExMin.ReadOnly = true;
                txtGPD.ReadOnly = true;
                txtAlto.ReadOnly = true;
                txtAncho.ReadOnly = true;
                txtVolume.ReadOnly = true;
                txtCapacidad.ReadOnly = true;
                txtContenido.ReadOnly = true;

            }
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnLimpiar_Click(object sender, EventArgs e)
        {
            txtCodigo.Clear();
            txtDescripcion.Clear();
            txtFabricate.Clear();
            txtContenido.Text = "0.00";
            txtArancel.Clear();
            txtCategoria.Clear();
            txtSubCategoria.Clear();
            txtArancelD.Clear();
            txtDescripCategoria.Clear();
            txtSubCategoria.Clear();
            txtDescripSubCategoria.Clear();
            txtPDD.Text = "0.00";
            txtComCobra.Text = "0.00";
            txtComVenta.Text = "0.00";
            txtExMax.Text = "0";
            txtExMin.Text = "0";
            txtGPD.Text = "0";
            txtAlto.Text = "0";
            txtAncho.Text = "0";
            txtVolume.Text = "0";
            txtCapacidad.Text = "0.00";
            txtObser1.Clear();
            txtObser2.Clear();
            txtObser3.Clear();
            txtContenido.Text = "0.00";
        }
        private void btnActulizar_Click(object sender, EventArgs e)
        {
            if (validarCampos() || !NumerosValidos())
            {
                return;
            }

            try
            {
                productos.GuardarCambios(LeerFicha(), idPc, ipPc, modulo);
            }
            catch (Exception ex)
            {
                RegistroErrores.Registrar(ex, "Modificar el producto " + txtCodigo.Text);
                MessageBox.Show("No se guardaron los cambios.\n\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MessageBox.Show("Se a Actualizado Correctamente!!", "Exito", MessageBoxButtons.OK, MessageBoxIcon.Information);
            this.Close();
        }

        private void frmMantProductos_FormClosed(object sender, FormClosedEventArgs e)
        {
            lbxMantProductos mantProduct = new lbxMantProductos();
            mantProduct.frmProduct = "Producto";
            mantProduct.ipMaq = ipPc;
            mantProduct.IdMaq = idPc;
            mantProduct.Show();
            
        }

        // Casillas decimales: digitos y un solo separador, coma o punto.
        private static void SoloDecimal(TextBox campo, KeyPressEventArgs e)
        {
            string queda = campo.Text.Remove(campo.SelectionStart, campo.SelectionLength);
            bool separador = (e.KeyChar == ',' || e.KeyChar == '.') && queda.IndexOfAny(new char[] { ',', '.' }) < 0;
            e.Handled = !(char.IsDigit(e.KeyChar) || e.KeyChar == 8 || separador);
        }

        private void txtCapacidad_KeyPress(object sender, KeyPressEventArgs e)
        {
            SoloDecimal(txtCapacidad, e);
            if (e.KeyChar == 13)
            {
                if (eleccion == "Agregar")
                {
                    BtnRegistra.Focus();
                }
                if (eleccion == "Modificar") 
                {
                    btnActulizar.Focus();
                }
            }

        }

        private void button5_Click(object sender, EventArgs e)
        {
            lbxProveedores proveedor = new lbxProveedores();
            proveedor.ShowDialog();
        }

    }
}