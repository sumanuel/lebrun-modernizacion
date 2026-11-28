using System.Drawing;
using System.Windows.Forms;
using static lebrun.formularios.compras.EstiloCompras;
using static lebrun.formularios.gerencial.EstiloGerencial;

namespace lebrun.formularios.compras
{
    // Aspecto del aviso con el RIF del proveedor.
    public partial class frmRif
    {
        private void AplicarDiseno()
        {
            SuspendLayout();
            PrepararVentana(this, new Size(340, 140));

            Panel tarjeta = Lienzo(320, 82, true);
            Rotulo(tarjeta, lblNombrePro, "RIF del proveedor", 14, 14);
            Rotulo(tarjeta, lblRifPro, null, 14, 38);
            lblRifPro.Font = new Font(Fuente, 18F, FontStyle.Bold);
            lblRifPro.ForeColor = Azul;
            Poner(this, tarjeta, 10, 8);

            Boton(button1, "Aceptar", true);
            Poner(this, button1, 120, 100, 100, 30);
            Controls.Remove(groupBox1);
            ResumeLayout(true);
        }
    }
}
