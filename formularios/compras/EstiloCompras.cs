using System;
using System.Drawing;
using System.Windows.Forms;
using static lebrun.formularios.gerencial.EstiloGerencial;

namespace lebrun.formularios.compras
{
    // Piezas de diseno de las pantallas de Compras (Otras Cuentas x Pagar y Orden de compra), con el mismo aspecto que el Informe de Precios.
    // Los controles son los del disenador: solo se cambian de lugar y de aspecto. Los nombres, los eventos, el orden de tabulacion y lo que
    // esta visible o habilitado no cambian, porque los calculos de estas pantallas dependen de ellos. Cada ventana tiene su archivo .Diseno.cs.
    internal static class EstiloCompras
    {
        // El tamano se ajusta a pantallas pequenas. Se llama desde el constructor para que la ventana se centre con su tamano final.
        public static void PrepararVentana(Form ventana, Size tamano)
        {
            ventana.AutoScaleMode = AutoScaleMode.None;
            ventana.Font = new Font(Fuente, 9F);
            ventana.BackColor = Fondo;
            ventana.BackgroundImage = null;
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            ventana.ClientSize = new Size(Math.Min(tamano.Width, area.Width - 30), Math.Min(tamano.Height, area.Height - 55));
        }

        // Tabla de una columna que ocupa la ventana: filas de alto fijo y, con alto 0, la que se queda con el resto.
        public static TableLayoutPanel Raiz(params int[] altos)
        {
            TableLayoutPanel raiz = new TableLayoutPanel();
            raiz.Dock = DockStyle.Fill;
            raiz.BackColor = Fondo;
            raiz.ColumnCount = 1;
            raiz.RowCount = altos.Length;
            raiz.Padding = new Padding(10, 8, 10, 8);
            raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (int alto in altos)
            {
                raiz.RowStyles.Add(alto > 0 ? new RowStyle(SizeType.Absolute, alto) : new RowStyle(SizeType.Percent, 100));
            }
            return raiz;
        }

        public static void Fila(TableLayoutPanel raiz, Control control, int fila, int orden)
        {
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(0, 0, 0, fila == raiz.RowCount - 1 ? 0 : 8);
            control.TabIndex = orden;
            raiz.Controls.Add(control, 0, fila);
        }

        // Tarjeta de encabezado: titulo azul y, debajo, para que sirve la pantalla.
        public static Control Encabezado(string titulo, string descripcion)
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.BackColor = Color.White;
            t.Padding = new Padding(14, 6, 14, 4);
            t.ColumnCount = 1;
            t.RowCount = 2;
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 29));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            ConBorde(t);

            Label l = new Label();
            l.Text = titulo;
            l.Dock = DockStyle.Fill;
            l.Margin = new Padding(0);
            l.Font = new Font(Fuente, 15F, FontStyle.Bold);
            l.ForeColor = Azul;
            Label d = new Label();
            d.Text = descripcion;
            d.Dock = DockStyle.Fill;
            d.Margin = new Padding(2, 0, 0, 0);
            d.ForeColor = TextoSecundario;
            t.Controls.Add(l, 0, 0);
            t.Controls.Add(d, 0, 1);
            return t;
        }

        // Superficie blanca donde los campos se colocan por posicion. El tamano es el de diseno: los controles anclados a la derecha lo usan
        // como referencia, asi que se fija antes de ponerlos.
        public static Panel Lienzo(int ancho, int alto, bool conBorde)
        {
            Panel p = new Panel();
            p.BackColor = Color.White;
            p.Size = new Size(ancho, alto);
            p.Margin = new Padding(0);
            if (conBorde)
            {
                ConBorde(p);
            }
            return p;
        }

        // Titulo pequeno dentro de un lienzo con borde.
        public static void TituloDeLienzo(Panel lienzo, string texto)
        {
            Label l = Subtitulo(texto);
            l.Font = new Font(Fuente, 9.5F, FontStyle.Bold);
            l.Location = new Point(12, 8);
            lienzo.Controls.Add(l);
        }

        public static void Poner(Control destino, Control control, int x, int y, int ancho = 0, int alto = 0)
        {
            control.Dock = DockStyle.None;
            control.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            control.Location = new Point(x, y);
            destino.Controls.Add(control);
            if (ancho > 0)
            {
                control.Width = ancho;
            }
            if (alto > 0)
            {
                control.Height = alto;
            }
        }

        // Etiqueta de un campo. No toca Visible: varias se muestran o se ocultan segun el tipo de documento o la busqueda.
        public static void Rotulo(Control destino, Label etiqueta, string texto, int x, int y)
        {
            if (texto != null)
            {
                etiqueta.Text = texto;
            }
            etiqueta.AutoSize = true;
            etiqueta.Font = new Font(Fuente, 9F);
            etiqueta.ForeColor = TextoSecundario;
            etiqueta.BackColor = Color.Transparent;
            Poner(destino, etiqueta, x, y);
        }

        // Nombre que acompana a un codigo (proveedor, producto, tipo de documento): en verde, como en el Informe de Precios.
        public static void Nombre(Control destino, Label etiqueta, int x, int y, int ancho)
        {
            etiqueta.AutoSize = false;
            etiqueta.AutoEllipsis = true;
            etiqueta.TextAlign = ContentAlignment.MiddleLeft;
            etiqueta.Font = new Font(Fuente, 11F, FontStyle.Bold);
            etiqueta.ForeColor = Color.DarkGreen;
            etiqueta.BackColor = Color.Transparent;
            Poner(destino, etiqueta, x, y, ancho, 24);
        }

        // Campo de texto: solo cambia el aspecto; se conserva si es de solo lectura o esta deshabilitado.
        public static void Campo(Control destino, TextBox campo, int x, int y, int ancho)
        {
            campo.BorderStyle = BorderStyle.FixedSingle;
            campo.Font = new Font(Fuente, 9.5F);
            Poner(destino, campo, x, y, ancho);
        }

        public static void Lista(Control destino, Control lista, int x, int y, int ancho)
        {
            lista.Font = new Font(Fuente, 9F);
            Poner(destino, lista, x, y, ancho);
        }

        // Boton plano: el principal en azul y los demas en blanco con borde. Deshabilitado se ve apagado.
        public static void Boton(Button b, string texto, bool principal)
        {
            if (texto != null)
            {
                b.Text = texto;
            }
            b.Image = null;
            b.TextAlign = ContentAlignment.MiddleCenter;
            b.FlatStyle = FlatStyle.Flat;
            b.UseVisualStyleBackColor = false;
            b.Cursor = Cursors.Hand;
            b.Font = new Font(Fuente, 9F, FontStyle.Bold);
            EventHandler pintar = delegate
            {
                if (principal)
                {
                    b.FlatAppearance.BorderSize = 0;
                    b.BackColor = b.Enabled ? Azul : Borde;
                    b.ForeColor = Color.White;
                }
                else
                {
                    b.FlatAppearance.BorderSize = 1;
                    b.FlatAppearance.BorderColor = Borde;
                    b.BackColor = Color.White;
                    b.ForeColor = Azul;
                }
            };
            b.EnabledChanged += pintar;
            pintar(b, EventArgs.Empty);
        }

        public static void Lupa(Control destino, Button b, int x, int y)
        {
            b.Text = "";
            b.Image = global::lebrun.Properties.Resources.Search_16x16;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Borde;
            b.UseVisualStyleBackColor = false;
            b.BackColor = Color.White;
            b.Cursor = Cursors.Hand;
            Poner(destino, b, x, y, 34, 26);
        }

        public static FlowLayoutPanel Linea()
        {
            FlowLayoutPanel l = new FlowLayoutPanel();
            l.Dock = DockStyle.Fill;
            l.WrapContents = false;
            l.BackColor = Color.White;
            l.Margin = new Padding(0);
            return l;
        }

        // Agrega un control a una linea de filtros con su separacion. Los ocultos no ocupan lugar.
        public static void EnLinea(FlowLayoutPanel linea, Control control, int izquierda, int arriba, int orden = -1)
        {
            control.Dock = DockStyle.None;
            control.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            control.Margin = new Padding(izquierda, arriba, 0, 0);
            if (orden >= 0)
            {
                control.TabIndex = orden;
            }
            linea.Controls.Add(control);
        }

        public static void RotuloEnLinea(FlowLayoutPanel linea, Label etiqueta, string texto, int izquierda)
        {
            etiqueta.Text = texto;
            etiqueta.AutoSize = true;
            etiqueta.Font = new Font(Fuente, 9F);
            etiqueta.ForeColor = TextoSecundario;
            etiqueta.BackColor = Color.Transparent;
            EnLinea(linea, etiqueta, izquierda, 8);
        }

        public static Label Seccion(FlowLayoutPanel linea, string texto)
        {
            Label l = new Label();
            RotuloEnLinea(linea, l, texto, 8);
            l.Font = new Font(Fuente, 9.5F, FontStyle.Bold);
            l.AutoSize = false;
            l.Size = new Size(90, 20);
            l.Margin = new Padding(8, 7, 0, 0);
            return l;
        }

        // Tarjeta blanca con las lineas de filtros y botones, una debajo de otra.
        public static TableLayoutPanel Filtros(params FlowLayoutPanel[] lineas)
        {
            TableLayoutPanel f = new TableLayoutPanel();
            f.BackColor = Color.White;
            f.Padding = new Padding(6, 6, 6, 2);
            f.ColumnCount = 1;
            f.RowCount = lineas.Length;
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < lineas.Length; i++)
            {
                f.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / lineas.Length));
                lineas[i].TabIndex = i;
                f.Controls.Add(lineas[i], 0, i);
            }
            ConBorde(f);
            return f;
        }

        // Rejilla de una lista de documentos: se elige la fila completa y no tiene la fila vacia del final.
        public static void GrillaDeLista(DataGridView g)
        {
            EstiloGrilla(g);
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.ReadOnly = true;
            g.MultiSelect = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        // Para las rejillas con columnas del disenador: se reparte el ancho cuando la rejilla ya existe en pantalla. Si se activa antes, los anchos
        // relativos se recalculan a partir de los anchos fijos del disenador.
        public static void AjustarAlAncho(Form ventana, DataGridView g)
        {
            float[] pesos = new float[g.Columns.Count];
            for (int i = 0; i < pesos.Length; i++)
            {
                pesos[i] = g.Columns[i].FillWeight;
            }
            MethodInvoker repartir = delegate
            {
                g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
                g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                for (int i = 0; i < pesos.Length; i++)
                {
                    g.Columns[i].FillWeight = pesos[i];
                }
            };
            // cuando la ventana ya esta en pantalla, para que la rejilla tenga su ancho final
            ventana.Shown += delegate { repartir(); };
        }

        // Titulo, ancho relativo y alineacion de una columna.
        public static void Columna(DataGridViewColumn c, string titulo, float peso, bool derecha = false)
        {
            if (titulo != null)
            {
                c.HeaderText = titulo;
            }
            c.FillWeight = peso;
            if (derecha)
            {
                c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
        }
    }
}
