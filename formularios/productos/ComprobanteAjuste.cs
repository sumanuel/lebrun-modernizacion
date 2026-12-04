using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Globalization;
using System.Windows.Forms;
using lebrun.clases.producto;
using lebrun.clasesData;

namespace lebrun.formularios.productos
{
    // Comprobante de un ajuste de inventario, con la misma disposicion que el de ModelSoft: empresa y datos del documento arriba, una linea por
    // producto (almacen, transaccion, producto, cantidad, costo y total) y el total general. Con muchas lineas sigue en otras paginas.
    internal sealed class ComprobanteAjuste
    {
        public string Empresa = "", Rif = "", Numero = "", Sucursal = "";
        public DateTime Fecha;
        public DataTable Lineas;       // las columnas que devuelve AjustesInventario.Lineas

        private int fila;
        private int pagina;

        private static readonly string[] Titulos = { "Almacén", "Código de\nTransacción", "Producto", "Cantidad", "Costo", "Total" };
        private static readonly float[] Anchos = { 11f, 13f, 39f, 11f, 12f, 14f };

        public void VistaPrevia(IWin32Window duenio)
        {
            try
            {
                using (PrintDocument documento = Documento())
                using (PrintPreviewDialog vista = new PrintPreviewDialog())
                {
                    vista.Document = documento;
                    vista.Width = 900;
                    vista.Height = 720;
                    vista.StartPosition = FormStartPosition.CenterParent;
                    vista.ShowDialog(duenio);
                }
            }
            catch (Exception ex)
            {
                RegistroErrores.Registrar(ex, "Comprobante de ajuste: imprimir");
                MessageBox.Show(duenio, "No se pudo preparar la impresión.\n\n" + ex.Message, "Comprobante de ajuste", MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        public PrintDocument Documento()
        {
            PrintDocument documento = new PrintDocument();
            documento.DocumentName = "Ajuste de inventario " + Numero;
            documento.DefaultPageSettings.Margins = new Margins(40, 40, 40, 50);
            // la vista previa y la impresion recorren las paginas cada una desde el principio
            documento.BeginPrint += delegate
            {
                fila = 0;
                pagina = 0;
            };
            documento.PrintPage += ImprimirPagina;
            return documento;
        }

        private decimal TotalGeneral()
        {
            decimal total = 0m;
            foreach (DataRow r in Lineas.Rows)
            {
                total += Decimal(r["total"]);
            }
            return total;
        }

        private static decimal Decimal(object valor)
        {
            return valor == null || valor == DBNull.Value ? 0m : Convert.ToDecimal(valor);
        }

        private void ImprimirPagina(object sender, PrintPageEventArgs e)
        {
            pagina++;
            Graphics g = e.Graphics;
            Rectangle area = e.MarginBounds;
            using (Font fEtiqueta = new Font("Tahoma", 9F, FontStyle.Bold))
            using (Font fDato = new Font("Tahoma", 9F))
            using (Font fTexto = new Font("Times New Roman", 9F))
            using (Pen linea = new Pen(Color.Black, 1f))
            using (Pen punteada = new Pen(Color.Black, 1f) { DashStyle = DashStyle.Dash })
            using (StringFormat izquierda = new StringFormat())
            using (StringFormat centro = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (StringFormat arribaCentro = new StringFormat { Alignment = StringAlignment.Center })
            using (StringFormat derecha = new StringFormat { Alignment = StringAlignment.Far })
            {
                float y = area.Top;
                float renglon = fDato.GetHeight(g) + 5;

                g.DrawString("Empresa:", fEtiqueta, Brushes.Black, area.Left + 10, y);
                g.DrawString(Empresa, fDato, Brushes.Black, area.Left + 90, y);
                g.DrawString("RIF:", fEtiqueta, Brushes.Black, area.Left + 10, y + renglon);
                g.DrawString(Rif, fDato, Brushes.Black, area.Left + 90, y + renglon);

                string[,] datos =
                {
                    { "Número:", Numero },
                    { "Fecha:", Fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) },
                    { "Fecha de Impresión:", DateTime.Today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) },
                    { "Sucursal:", Sucursal }
                };
                float columnaDatos = area.Left + area.Width * 0.64f;
                for (int i = 0; i < datos.GetLength(0); i++)
                {
                    g.DrawString(datos[i, 0], fEtiqueta, Brushes.Black, columnaDatos, y + renglon * i);
                    g.DrawString(datos[i, 1], fDato, Brushes.Black,
                        new RectangleF(columnaDatos, y + renglon * i, area.Right - 8 - columnaDatos, renglon), derecha);
                }
                y += renglon * 4 + 28;

                float[] x = new float[Anchos.Length + 1];
                x[0] = area.Left;
                for (int i = 0; i < Anchos.Length; i++)
                {
                    x[i + 1] = x[i] + area.Width * Anchos[i] / 100f;
                }

                const float AltoCabecera = 36f;
                g.DrawRectangle(linea, area.Left, y, area.Width, AltoCabecera);
                for (int i = 0; i < Titulos.Length; i++)
                {
                    g.DrawString(Titulos[i], fEtiqueta, Brushes.Black, new RectangleF(x[i], y, x[i + 1] - x[i], AltoCabecera), centro);
                    if (i > 0)
                    {
                        g.DrawLine(punteada, x[i], y, x[i], y + AltoCabecera);
                    }
                }
                y += AltoCabecera + 5;

                int primeraDeLaPagina = fila;
                while (fila < Lineas.Rows.Count)
                {
                    DataRow r = Lineas.Rows[fila];
                    string producto = Convert.ToString(r["codigo"]).Trim() + "  " + Convert.ToString(r["descripcion"]).Trim();
                    // en las correcciones de costo la columna Costo lleva el nuevo: debajo del producto va el que habia
                    bool correccion = AjustesInventario.EsCorreccionDeCosto(Convert.ToString(r["transaccion"]).Trim());
                    if (correccion)
                    {
                        producto += "\nCosto anterior: " + Decimal(r["anterior"]).ToString("0.##");
                    }
                    float ancho = x[3] - x[2] - 10;
                    float alto = g.MeasureString(producto, fTexto, (int)ancho).Height + 8;
                    // la primera linea de una pagina se imprime aunque sea muy alta, para que la impresion siempre avance
                    if (y + alto > area.Bottom && fila > primeraDeLaPagina)
                    {
                        break;
                    }
                    g.DrawString(Convert.ToString(r["almacen"]).Trim(), fTexto, Brushes.Black, x[0] + 8, y);
                    g.DrawString(Convert.ToString(r["transaccion"]).Trim(), fTexto, Brushes.Black, new RectangleF(x[1], y, x[2] - x[1], alto), arribaCentro);
                    g.DrawString(producto, fTexto, Brushes.Black, new RectangleF(x[2] + 6, y, ancho, alto), izquierda);
                    g.DrawString(correccion ? "" : Decimal(r["cantidad"]).ToString("0.##"), fTexto, Brushes.Black, new RectangleF(x[3], y, x[4] - x[3], alto), arribaCentro);
                    g.DrawString(Decimal(r["costo"]).ToString("0.##"), fTexto, Brushes.Black, new RectangleF(x[4], y, x[5] - x[4] - 8, alto), derecha);
                    g.DrawString(Decimal(r["total"]).ToString("N2"), fDato, Brushes.Black, new RectangleF(x[5], y, x[6] - x[5] - 6, alto), derecha);
                    for (int i = 1; i < Titulos.Length; i++)
                    {
                        g.DrawLine(punteada, x[i], y, x[i], y + alto - 4);
                    }
                    y += alto;
                    fila++;
                }

                bool faltaElTotal = false;
                if (fila >= Lineas.Rows.Count)
                {
                    const float AltoTotal = 32f;
                    if (y + 20 + AltoTotal > area.Bottom && fila > primeraDeLaPagina)
                    {
                        faltaElTotal = true;     // va en una pagina mas
                    }
                    else
                    {
                        y += 20;
                        float inicio = area.Left + area.Width * 0.62f;
                        g.DrawRectangle(linea, inicio, y, area.Right - inicio, AltoTotal);
                        g.DrawString("Total General:", fEtiqueta, Brushes.Black, inicio + 14, y + 9);
                        g.DrawString(TotalGeneral().ToString("N2"), fEtiqueta, Brushes.Black,
                            new RectangleF(inicio, y + 9, area.Right - inicio - 6, AltoTotal - 9), derecha);
                    }
                }

                g.DrawString(pagina.ToString(), fTexto, Brushes.Black, new RectangleF(area.Left, area.Bottom + 6, area.Width, 20), derecha);
                e.HasMorePages = fila < Lineas.Rows.Count || faltaElTotal;
            }
        }
    }
}
