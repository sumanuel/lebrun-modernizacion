using System.Drawing;
using System.Windows.Forms;
using static lebrun.formularios.compras.EstiloCompras;
using static lebrun.formularios.gerencial.EstiloGerencial;

namespace lebrun.formularios.compras
{
    // Aspecto de las opciones de un documento (retenciones y comprobante). La ventana no tiene boton de cerrar: se sale con "Salir".
    public partial class frmOpcionesServicios
    {
        private void AplicarDiseno()
        {
            SuspendLayout();
            PrepararVentana(this, new Size(400, 520));

            Panel datos = Lienzo(376, 150, true);
            TituloDeLienzo(datos, "Documento");
            Rotulo(datos, label1, "Tipo", 14, 40);
            Campo(datos, txtTipoDoc, 100, 36, 60);
            Rotulo(datos, label2, "Número", 14, 68);
            Campo(datos, txtDocumento, 100, 64, 214);
            Campo(datos, txtSufijo, 320, 64, 40);
            Rotulo(datos, label3, "Proveedor", 14, 96);
            Campo(datos, txtCodigo, 100, 92, 110);
            Rotulo(datos, label4, "Nombre", 14, 124);
            Campo(datos, txtNombre, 100, 120, 260);

            // las retenciones que no aplican se ocultan, como antes
            Panel acciones = Lienzo(376, 270, false);
            acciones.BackColor = Fondo;
            Boton(btnIva, "Generar retención de IVA", true);
            Boton(btnISLR, "Generar retención de ISLR", true);
            Boton(btnComprobante, "Comprobante contable", false);
            Boton(btnSalir, "Salir", false);
            Poner(acciones, btnIva, 0, 4, 376, 44);
            Poner(acciones, btnISLR, 0, 56, 376, 44);
            Poner(acciones, btnComprobante, 0, 108, 376, 44);
            Poner(acciones, btnSalir, 0, 216, 376, 44);

            TableLayoutPanel raiz = Raiz(66, 158, 0);
            Fila(raiz, Encabezado("Opciones", "Retenciones y comprobante del documento."), 0, 2);
            Fila(raiz, datos, 1, 0);
            Fila(raiz, acciones, 2, 1);

            Controls.Clear();
            Controls.Add(raiz);
            ResumeLayout(true);
        }
    }
}
