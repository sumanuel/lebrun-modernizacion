using System.Drawing;
using System.Windows.Forms;
using static lebrun.formularios.compras.EstiloCompras;
using static lebrun.formularios.gerencial.EstiloGerencial;

namespace lebrun.formularios.compras
{
    // Aspecto de la carga de documentos de Otras Cuentas x Pagar.
    // El orden de tabulacion es el del disenador: descripcion, fechas, condicion, montos y luego el movimiento contable. Por eso la condicion
    // de pago va con las fechas. Al salir de los montos se calculan el IVA y las lineas contables.
    public partial class frmServicios
    {
        private const int AnchoDiseno = 1110;

        private void AplicarDiseno()
        {
            SuspendLayout();
            PrepararVentana(this, new Size(AnchoDiseno, 700));

            TableLayoutPanel raiz = Raiz(62, 304, 0, 48);
            Fila(raiz, Encabezado("Otras Cuentas x Pagar", "Datos del documento, sus montos y el asiento contable."), 0, 90);
            Fila(raiz, armarPestanas(), 1, 0);
            Fila(raiz, armarMovimiento(), 2, 1);
            Fila(raiz, armarPie(), 3, 2);

            Controls.Clear();
            Controls.Add(raiz);
            armarCierre();
            ResumeLayout(true);
        }

        private Control armarPestanas()
        {
            EstiloPestanas(tabControl1);
            tabControl1.ItemSize = new Size(150, 28);

            Panel documento = Lienzo(756, 178, true);
            TituloDeLienzo(documento, "Documento");

            Rotulo(documento, label1, "Tipo", 14, 38);
            Campo(documento, txtTipoDoc, 100, 35, 46);
            Lupa(documento, button1, 152, 34);
            Nombre(documento, lblTipoDoc, 196, 35, 430);

            Rotulo(documento, label4, "Proveedor", 14, 66);
            Campo(documento, txtProveedor, 100, 63, 110);
            Lupa(documento, button2, 216, 62);
            Nombre(documento, lblNombrePro, 260, 63, 370);
            Rotulo(documento, lblRifProveedor, null, 640, 67);

            Rotulo(documento, label3, "Devolución", 14, 94);
            Campo(documento, txtDCOM, 100, 91, 110);
            Campo(documento, txtSufDCOM, 216, 91, 34);
            Rotulo(documento, label6, "Control", 268, 94);
            Campo(documento, txtControlDCOM, 340, 91, 130);

            Rotulo(documento, label7, null, 14, 122);
            Campo(documento, txtFCOM, 100, 119, 110);
            Campo(documento, txtSufFCOM, 216, 119, 34);
            Rotulo(documento, label8, null, 268, 122);
            Campo(documento, txtControlFCOM, 340, 119, 130);

            Rotulo(documento, label13, "Descripción", 14, 150);
            Campo(documento, txtDescripcion, 100, 147, 640);

            Panel fechas = Lienzo(308, 178, true);
            Label[] rotulos = { label22, label23, label24, label29, label30, label10 };
            string[] textos = { "Emisión", "Recepción", "Vencimiento", "Retención", "Libro de compras", "Condición" };
            Control[] campos = { fechaEmision, fechaRecepcion, fechaVenc, fechaRetencion, fechaLibro, cmbCodicionPago };
            for (int i = 0; i < campos.Length; i++)
            {
                int y = 9 + i * 27;
                Rotulo(fechas, rotulos[i], textos[i], 14, y + 4);
                Lista(fechas, campos[i], 134, y, i == campos.Length - 1 ? 160 : 118);
            }

            Panel montos = Lienzo(1072, 66, true);
            Rotulo(montos, label14, "Monto total", 14, 13);
            Campo(montos, txtMontoTotal, 94, 9, 110);
            Rotulo(montos, label15, "IVA total", 14, 41);
            Campo(montos, txtIvaTotal, 94, 37, 110);
            Rotulo(montos, label16, "Subtotal", 222, 13);
            Campo(montos, txtSubTotal, 284, 9, 110);
            Rotulo(montos, label17, "Base GN", 414, 13);
            Campo(montos, txtGN, 478, 9, 100);
            Rotulo(montos, label18, "IVA GN", 414, 41);
            Campo(montos, txtIvaGN, 478, 37, 100);
            Rotulo(montos, label19, "Base RD", 598, 13);
            Campo(montos, txtRD, 660, 9, 100);
            Rotulo(montos, label20, "IVA RD", 598, 41);
            Campo(montos, txtIvaRD, 660, 37, 100);
            Rotulo(montos, label21, "Exento", 780, 13);
            Campo(montos, txtEX, 834, 9, 100);
            Rotulo(montos, lblDescuadreBase, null, 960, 13);
            Rotulo(montos, lblDescuadreIva, null, 960, 41);
            lblDescuadreBase.Font = new Font(Fuente, 9.5F, FontStyle.Bold);
            lblDescuadreIva.Font = new Font(Fuente, 9.5F, FontStyle.Bold);
            lblDescuadreBase.ForeColor = Color.Black;
            lblDescuadreIva.ForeColor = Color.Black;

            // las cajas de los montos van alineadas a la derecha, como numeros
            foreach (TextBox monto in new[] { txtMontoTotal, txtIvaTotal, txtSubTotal, txtGN, txtIvaGN, txtRD, txtIvaRD, txtEX })
            {
                monto.TextAlign = HorizontalAlignment.Right;
            }

            tabPage1.Controls.Clear();
            tabPage1.BackColor = Fondo;
            tabPage1.UseVisualStyleBackColor = false;
            tabPage1.AutoScroll = true;
            // mismo orden de tabulacion del disenador: documento, fechas y condicion, montos
            documento.TabIndex = 1;
            fechas.TabIndex = 2;
            montos.TabIndex = 3;
            Poner(tabPage1, documento, 2, 6);
            Poner(tabPage1, fechas, 766, 6);
            Poner(tabPage1, montos, 2, 190);

            otrosDatos();
            return tabControl1;
        }

        // La pestaña "Otros Datos" conserva sus campos y posiciones; solo cambia el aspecto.
        private void otrosDatos()
        {
            Panel lienzo = Lienzo(1072, 150, true);
            TituloDeLienzo(lienzo, "Otros datos");
            Rotulo(lienzo, label31, "Centro de costo", 14, 40);
            Campo(lienzo, txtCentroCosto, 150, 37, 110);
            Lupa(lienzo, btnCentroCosto, 266, 36);
            Rotulo(lienzo, label37, null, 310, 40);
            Rotulo(lienzo, label33, "Planilla de importación", 14, 72);
            Campo(lienzo, txtPlanilla, 150, 69, 150);
            Rotulo(lienzo, label35, "Divisa", 322, 72);
            Campo(lienzo, txtDivisa, 366, 69, 40);
            Rotulo(lienzo, label36, "Cambio", 424, 72);
            Campo(lienzo, txtCambio, 478, 69, 80);
            Rotulo(lienzo, label34, "Recibido por", 14, 104);
            Campo(lienzo, txtRecibidor, 150, 101, 150);

            // transporte esta oculto en el disenador y sigue oculto
            Rotulo(lienzo, label32, null, 580, 40);
            Campo(lienzo, txtTransporte, 660, 37, 110);
            Lupa(lienzo, btnTransporte, 776, 36);
            Rotulo(lienzo, label38, null, 820, 40);

            tabPage2.Controls.Clear();
            tabPage2.BackColor = Fondo;
            tabPage2.UseVisualStyleBackColor = false;
            Poner(tabPage2, lienzo, 2, 6);
        }

        private Control armarMovimiento()
        {
            Panel entrada = Lienzo(1074, 60, false);
            Rotulo(entrada, label25, "Cuenta", 2, 6);
            Campo(entrada, txtCuenta, 64, 3, 110);
            Lupa(entrada, btnBuscarCuenta, 180, 2);
            Rotulo(entrada, label26, "Auxiliar", 2, 36);
            Campo(entrada, txtAuxiliar, 64, 33, 110);
            Lupa(entrada, btnAuxiliar, 180, 32);

            // los dos botones de opcion van en su propio panel para que sigan siendo un grupo
            Panel tipo = Lienzo(150, 30, false);
            rDebito.Text = "Débito";
            rCredito.Text = "Crédito";
            Poner(tipo, rDebito, 4, 6);
            Poner(tipo, rCredito, 74, 6);
            rDebito.AutoSize = true;
            rCredito.AutoSize = true;
            Poner(entrada, tipo, 226, 18);

            Rotulo(entrada, label27, "Descripción", 386, 6);
            Campo(entrada, txtDescripcionMov, 386, 25, 440);
            Rotulo(entrada, label28, "Monto", 838, 6);
            Campo(entrada, txtMontoMov, 838, 25, 112);
            txtMontoMov.TextAlign = HorizontalAlignment.Right;
            Boton(btnAgregar, "Agregar", true);
            Poner(entrada, btnAgregar, 962, 23, 104, 28);

            // orden del disenador: cuenta, auxiliar, tipo, descripcion, monto, agregar y despues las lupas
            txtCuenta.TabIndex = 1;
            txtAuxiliar.TabIndex = 2;
            tipo.TabIndex = 3;
            txtDescripcionMov.TabIndex = 4;
            txtMontoMov.TabIndex = 5;
            btnAgregar.TabIndex = 6;

            EstiloGrilla(dataGridView1);
            Columna(Column1, "Ítem", 5);
            Columna(Column2, "Descripción", 22);
            Columna(Column3, "Cuenta", 38);
            Columna(Column4, "Tipo", 9);
            Columna(Column5, "Débito", 11, true);
            Columna(Column6, "Crédito", 11, true);
            Columna(Column11, "ISLR", 6);
            AjustarAlAncho(this, dataGridView1);

            TableLayoutPanel cuerpo = new TableLayoutPanel();
            cuerpo.BackColor = Color.White;
            cuerpo.Margin = new Padding(0);
            cuerpo.ColumnCount = 1;
            cuerpo.RowCount = 2;
            cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            cuerpo.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            cuerpo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            entrada.Dock = DockStyle.Fill;
            entrada.TabIndex = 1;
            dataGridView1.Dock = DockStyle.Fill;
            dataGridView1.Margin = new Padding(0, 2, 6, 0);
            dataGridView1.TabIndex = 10;
            cuerpo.Controls.Add(entrada, 0, 0);
            cuerpo.Controls.Add(dataGridView1, 0, 1);

            Control tarjeta = Tarjeta("Movimiento contable", cuerpo);
            tarjeta.Margin = new Padding(0);
            return tarjeta;
        }

        private Control armarPie()
        {
            Panel pie = Lienzo(1090, 40, true);
            Boton(btnEliminar, "Eliminar línea", false);
            Poner(pie, btnEliminar, 10, 6, 120, 28);

            Rotulo(pie, label11, "Débito", 170, 12);
            Campo(pie, txtDebito, 220, 8, 120);
            Rotulo(pie, label9, "Crédito", 362, 12);
            Campo(pie, txtCredito, 416, 8, 120);
            Rotulo(pie, label5, "Diferencia", 558, 12);
            Campo(pie, txtDiferencia, 628, 8, 120);
            foreach (TextBox total in new[] { txtDebito, txtCredito, txtDiferencia })
            {
                total.TextAlign = HorizontalAlignment.Right;
                total.Font = new Font(Fuente, 9.5F, FontStyle.Bold);
            }

            Boton(btnAceptar, "Aceptar", true);
            Boton(btnSalir, "Salir", false);
            Poner(pie, btnAceptar, 848, 6, 112, 28);
            Poner(pie, btnSalir, 968, 6, 112, 28);
            btnAceptar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnSalir.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            return pie;
        }

        // El recuadro "Cerrar documento" queda sobre el movimiento contable, centrado.
        private void armarCierre()
        {
            panel1.BackColor = Color.White;
            panel1.BorderStyle = BorderStyle.None;
            panel1.Size = new Size(400, 130);
            ConBorde(panel1);

            label39.AutoSize = false;
            label39.Text = "Cerrar documento";
            label39.TextAlign = ContentAlignment.MiddleCenter;
            label39.Font = new Font(Fuente, 13F, FontStyle.Bold);
            label39.ForeColor = Azul;
            label39.Location = new Point(0, 18);
            label39.Size = new Size(400, 30);

            Boton(btnDefinitivo, "Definitivo", true);
            Boton(btnTemporal, "Temporal", false);
            Boton(btnCancelar, "Cancelar", false);
            btnDefinitivo.SetBounds(28, 72, 108, 34);
            btnTemporal.SetBounds(146, 72, 108, 34);
            btnCancelar.SetBounds(264, 72, 108, 34);

            Controls.Add(panel1);
            panel1.Location = new Point((ClientSize.Width - panel1.Width) / 2, ClientSize.Height - 48 - panel1.Height - 50);
            panel1.Anchor = AnchorStyles.Bottom;
            panel1.TabIndex = 13;
            panel1.BringToFront();
        }
    }
}
