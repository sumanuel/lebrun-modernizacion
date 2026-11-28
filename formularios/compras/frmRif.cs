using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace lebrun.formularios.compras
{
    public partial class frmRif : Form
    {
        public frmRif()
        {
            InitializeComponent();
            AplicarDiseno();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
