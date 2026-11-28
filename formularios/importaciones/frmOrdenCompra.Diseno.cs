using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using lebrun.formularios.compras;
using static lebrun.formularios.compras.EstiloCompras;
using static lebrun.formularios.gerencial.EstiloGerencial;

namespace lebrun.formularios.importaciones
{
    // Aspecto de la orden de compra. El orden de tabulacion es el del disenador.
    public partial class frmOrdenCompra
    {
        private void AplicarDiseno()
        {
            SuspendLayout();
            PrepararVentana(this, new Size(1110, 680));
            MinimumSize = Size;

            TableLayoutPanel raiz = Raiz(62, 192, 0, 78);
            Fila(raiz, Encabezado("Orden de compra", "Proveedor, condiciones, productos y totales de la orden."), 0, 20);
            Fila(raiz, armarDatos(), 1, 1);
            Fila(raiz, armarDetalle(), 2, 2);
            Fila(raiz, armarTotales(), 3, 3);

            Controls.Clear();
            Controls.Add(raiz);
            ResumeLayout(true);
        }

        private Control armarDatos()
        {
            Panel datos = Lienzo(1090, 184, true);
            TituloDeLienzo(datos, "Datos de la orden");

            Rotulo(datos, label1, "Orden N.º", 14, 38);
            Campo(datos, txtOrdenNum, 110, 35, 130);
            Rotulo(datos, label2, "Proveedor", 262, 38);
            Campo(datos, txtCodProvee, 350, 35, 110);
            Lupa(datos, button1, 466, 34);
            Nombre(datos, lblNombreProvee, 510, 35, 420);
            Rotulo(datos, lblRif, null, 940, 39);

            Rotulo(datos, label4, "Condición", 14, 68);
            Lista(datos, cmbCond, 110, 65, 130);
            Rotulo(datos, lblDocum, "Referencia", 262, 68);
            Campo(datos, txtDocumento, 350, 65, 110);
            Campo(datos, txtSufijo, 466, 65, 34);
            Rotulo(datos, label6, "Fecha de la orden", 800, 68);
            Lista(datos, dateTimePicker1, 936, 65, 120);

            Rotulo(datos, label8, "Moneda", 14, 98);
            Lista(datos, cmbMoneda, 110, 95, 130);
            Rotulo(datos, label11, "Valor cambio", 262, 98);
            Campo(datos, txtValCamb, 350, 95, 150);
            Rotulo(datos, label7, "Fecha de recepción", 800, 98);
            Lista(datos, dateTimePicker2, 936, 95, 120);

            Rotulo(datos, label5, "Observaciones", 14, 128);
            Campo(datos, txtConcepto, 110, 125, 666);

            // descuentos de la ficha del proveedor: solo se muestran
            Rotulo(datos, label18, "Descuento 1 %", 14, 154);
            Campo(datos, txtDescuento1, 110, 151, 60);
            Rotulo(datos, label19, "Descuento 2 %", 186, 154);
            Campo(datos, txtDescuento2, 282, 151, 60);
            Rotulo(datos, label20, "Descuento 3 %", 358, 154);
            Campo(datos, txtDescuento3, 454, 151, 60);

            // campos ocultos que usa el programa: siguen ocultos
            Poner(datos, txtOrd, 800, 128);
            Poner(datos, txtProd, 874, 128);
            Poner(datos, txtTotalDivisa, 948, 128);
            return datos;
        }

        private Control armarDetalle()
        {
            Panel entrada = Lienzo(1074, 66, false);
            Rotulo(entrada, lblProducto, "Producto", 2, 8);
            Campo(entrada, txtProducto, 78, 5, 140);
            Lupa(entrada, button2, 224, 4);
            Nombre(entrada, lblDesProducto, 268, 5, 480);
            Rotulo(entrada, label12, "Unidad", 770, 8);
            Campo(entrada, txtUnidad, 826, 5, 60);
            Rotulo(entrada, lblDescriUni, null, 894, 8);

            Rotulo(entrada, lblCant, "Cantidad", 2, 40);
            Campo(entrada, txtCant, 78, 37, 70);
            Rotulo(entrada, label14, "Costo", 160, 40);
            Campo(entrada, txtCosto, 202, 37, 130);
            Rotulo(entrada, lblDesc, "% Desc.", 346, 40);
            Campo(entrada, txtDes1, 402, 37, 54);
            Campo(entrada, txtDes2, 462, 37, 54);
            Campo(entrada, txtDes3, 522, 37, 54);
            Rotulo(entrada, label21, "Cód. arancel", 592, 40);
            Campo(entrada, txtCodArancel, 678, 37, 94);
            Rotulo(entrada, lblPorcAra, "% Arancel", 784, 40);
            Campo(entrada, txtPorcArancel, 852, 37, 56);
            Boton(btnAddProduct, "Agregar", true);
            Poner(entrada, btnAddProduct, 940, 35, 120, 28);
            foreach (TextBox numero in new[] { txtCant, txtCosto, txtDes1, txtDes2, txtDes3, txtPorcArancel })
            {
                numero.TextAlign = HorizontalAlignment.Right;
            }

            Poner(entrada, lblOrigen, 960, 8);
            Poner(entrada, lblpro_principal, 1004, 8);

            EstiloGrilla(gridProductos);
            gridProductos.Margin = new Padding(0, 2, 6, 0);
            Columna(Column1, "Ítem", 4);
            Columna(Column2, "Código", 13);
            Columna(Column3, "Producto", 27);
            Columna(Column4, "Unidad", 6);
            Columna(Column5, "Cant.", 6, true);
            Columna(Column6, "Costo", 9, true);
            Columna(Column7, "Des1", 5, true);
            Columna(Column9, "Des2", 5, true);
            Columna(Column8, "Des3", 5, true);
            Columna(Column10, "Total", 9, true);
            Columna(Column18, "Costo c/desc.", 10, true);
            Columna(Column19, "Total c/desc.", 10, true);
            Columna(Column21, "Arancel", 7, true);
            AjustarAlAncho(this, gridProductos);
            gridProductos.CellFormatting += mostrarCifra;

            TableLayoutPanel cuerpo = new TableLayoutPanel();
            cuerpo.BackColor = Color.White;
            cuerpo.Margin = new Padding(0);
            cuerpo.ColumnCount = 1;
            cuerpo.RowCount = 2;
            cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            cuerpo.RowStyles.Add(new RowStyle(SizeType.Absolute, 68));
            cuerpo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            entrada.Dock = DockStyle.Fill;
            entrada.TabIndex = 1;
            gridProductos.Dock = DockStyle.Fill;
            cuerpo.Controls.Add(entrada, 0, 0);
            cuerpo.Controls.Add(gridProductos, 0, 1);

            Control tarjeta = Tarjeta("Productos", cuerpo);
            tarjeta.Margin = new Padding(0);
            return tarjeta;
        }

        // Solo cambia como se ven las cifras de la rejilla (venian con hasta diez decimales y con punto o coma); el valor de la celda no se toca.
        private void mostrarCifra(object sender, DataGridViewCellFormattingEventArgs e)
        {
            string formato = e.ColumnIndex == 5 || e.ColumnIndex == 17 ? "0.00####"
                : e.ColumnIndex == 9 || e.ColumnIndex == 18 || e.ColumnIndex == 19 ? "0.00" : null;
            decimal cifra;

            if (e.RowIndex >= 0 && formato != null && e.Value != null &&
                decimal.TryParse(Convert.ToString(e.Value).Trim().Replace(",", "."), NumberStyles.Number, CultureInfo.InvariantCulture, out cifra))
            {
                e.Value = cifra.ToString(formato);
                e.FormattingApplied = true;
            }
        }

        private Control armarTotales()
        {
            Panel totales = Lienzo(1090, 78, true);
            Boton(button3, "Eliminar línea", false);
            Poner(totales, button3, 10, 25, 112, 28);

            Rotulo(totales, label3, "Ítems", 140, 15);
            Campo(totales, txtItems, 206, 11, 80);
            Rotulo(totales, label9, "Unidades", 140, 47);
            Campo(totales, txtUnidades, 206, 43, 80);
            Rotulo(totales, label10, "Total", 304, 15);
            Campo(totales, txtTotal1, 382, 11, 112);
            Rotulo(totales, label17, "Total en Bs", 304, 47);
            Campo(totales, txtTotalCambio, 382, 43, 112);
            Rotulo(totales, label13, "Desc. ítem", 512, 15);
            Campo(totales, txtDesitem, 582, 11, 100);
            Rotulo(totales, label16, "Desc. doc.", 512, 47);
            Campo(totales, txtDesDocum, 582, 43, 100);
            foreach (TextBox cifra in new[] { txtItems, txtUnidades, txtTotal1, txtTotalCambio, txtDesitem, txtDesDocum })
            {
                cifra.TextAlign = HorizontalAlignment.Right;
            }

            Rotulo(totales, label15, "Total de la orden", 702, 8);
            Campo(totales, txtTotal, 702, 30, 148);
            txtTotal.Font = new Font(Fuente, 16F, FontStyle.Bold);
            txtTotal.ForeColor = Azul;
            txtTotal.BackColor = Color.White;
            txtTotal.TextAlign = HorizontalAlignment.Right;

            Boton(button5, "Aceptar", true);
            Boton(button4, "Cancelar", false);
            Poner(totales, button5, 868, 25, 100, 30);
            Poner(totales, button4, 976, 25, 100, 30);
            button5.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            button4.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            return totales;
        }
    }
}
