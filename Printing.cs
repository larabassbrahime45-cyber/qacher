// =====================================================================
//  ADALYA natif — Impression GDI native Windows (pas de Chromium !).
//  - Ticket 72mm (bon de commande / reçu), bilingue FR/AR, silencieux.
//  - Rapport A4 avec pagination.
//  L'impression silencieuse utilise StandardPrintController : aucun
//  dialogue, aucun processus externe -> stable sur Windows 7 / Atom.
//  Tiroir-caisse : réglage "ouvrir à l'impression" du pilote RONGTA.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace Adalya
{
    public static class Printing
    {
        // ------------- TICKET 72 mm -------------
        // type = "bon" (avant paiement) | "recu" (après encaissement)
        // Imprimantes virtuelles qui ouvrent "Enregistrer sous..." — interdites pour les tickets.
        public static bool IsFilePrinter(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            return n.IndexOf("pdf") >= 0
                || n.IndexOf("xps") >= 0
                || n.IndexOf("onenote") >= 0
                || n.IndexOf("fax") >= 0
                || n.IndexOf("microsoft print to") >= 0
                || n.IndexOf("send to onenote") >= 0
                || n.IndexOf("document writer") >= 0;
        }

        /// <summary>True si le nom ressemble à une imprimante ticket (Rongta USB, etc.).</summary>
        public static bool IsTicketPrinterName(string name)
        {
            if (string.IsNullOrEmpty(name) || IsFilePrinter(name)) return false;
            string n = name.ToLowerInvariant();
            return n.IndexOf("rongta") >= 0
                || n.IndexOf("rpp") >= 0
                || n.IndexOf("rp80") >= 0
                || n.IndexOf("rp58") >= 0
                || n.IndexOf("pos-") >= 0
                || n.IndexOf("pos ") >= 0
                || n.IndexOf("thermal") >= 0
                || n.IndexOf("receipt") >= 0
                || n.IndexOf("ticket") >= 0
                || n.IndexOf("80mm") >= 0
                || n.IndexOf("58mm") >= 0
                || n.IndexOf("xp-") >= 0
                || n.IndexOf("xprinter") >= 0
                || n.IndexOf("epson tm") >= 0;
        }

        /// <summary>Liste des imprimantes utilisables pour tickets (sans PDF).</summary>
        public static List<string> ListTicketPrinters()
        {
            List<string> list = new List<string>();
            foreach (string pr in PrinterSettings.InstalledPrinters)
            {
                if (!IsFilePrinter(pr)) list.Add(pr);
            }
            return list;
        }

        /// <summary>Choisit Rongta / ticket si possible, sinon première imprimante réelle.</summary>
        public static string FindTicketPrinter()
        {
            if (!string.IsNullOrEmpty(Store.Cfg.PrinterName)
                && !IsFilePrinter(Store.Cfg.PrinterName))
            {
                try
                {
                    PrinterSettings check = new PrinterSettings();
                    check.PrinterName = Store.Cfg.PrinterName;
                    if (check.IsValid) return Store.Cfg.PrinterName;
                }
                catch { }
            }
            string firstReal = null;
            foreach (string pr in PrinterSettings.InstalledPrinters)
            {
                if (IsFilePrinter(pr)) continue;
                if (IsTicketPrinterName(pr)) return pr;
                if (firstReal == null) firstReal = pr;
            }
            return firstReal;
        }

        public static bool PrintTicket(Order o, string type, out string error)
        {
            error = "";
            try
            {
                PrintDocument pd = new PrintDocument();
                pd.PrintController = new StandardPrintController();   // AUCUN dialogue/état

                string chosen = FindTicketPrinter();
                if (string.IsNullOrEmpty(chosen))
                {
                    error = I18n.T(
                        "Aucune imprimante ticket trouvée. Installez le pilote Rongta (USB).",
                        "لا توجد طابعة تذاكر. ثبّت درايفر Rongta (USB).");
                    return false;
                }
                pd.PrinterSettings.PrinterName = chosen;
                if (!pd.PrinterSettings.IsValid)
                {
                    error = I18n.T(
                        "Imprimante invalide : ",
                        "طابعة غير صالحة: ") + chosen;
                    return false;
                }
                // Ne jamais envoyer le ticket vers PDF/XPS (fenêtre "enregistrer sur le PC")
                if (IsFilePrinter(pd.PrinterSettings.PrinterName))
                {
                    error = I18n.T(
                        "Choisissez l'imprimante ticket dans Paramètres (pas PDF / enregistrer).",
                        "اختر طابعة التذاكر من الإعدادات (وليس PDF / حفظ ملف).");
                    return false;
                }
                // 72 mm = 2.835 pouces = 283 centièmes ; hauteur généreuse (le rouleau coupe)
                PaperSize ps = new PaperSize("Ticket72", 283, 1400);
                pd.DefaultPageSettings.PaperSize = ps;
                pd.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
                pd.OriginAtMargins = false;

                Order copy = o; string tp = type;
                pd.PrintPage += delegate(object s, PrintPageEventArgs e)
                {
                    DrawTicket(e.Graphics, copy, tp);
                    e.HasMorePages = false;
                };
                // Nombre de tickets paramétrable (Paramètres) : chaque copie est un travail
                // d'impression séparé -> la coupe automatique sépare bien les 2 tickets.
                int copies = (type == "recu") ? Store.Cfg.CopiesRecu : Store.Cfg.CopiesBon;
                if (copies < 1) copies = 1; if (copies > 2) copies = 2;
                for (int i = 0; i < copies; i++) pd.Print();
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        static float DrawCenter(Graphics g, string text, Font f, Brush b, float width, float y)
        {
            SizeF sz = g.MeasureString(text, f);
            g.DrawString(text, f, b, (width - sz.Width) / 2f, y);
            return y + sz.Height;
        }
        static void DrawLeft(Graphics g, string text, Font f, Brush b, float x, float y)
        {
            g.DrawString(text, f, b, x, y);
        }
        static void DrawRight(Graphics g, string text, Font f, Brush b, float rightX, float y)
        {
            SizeF sz = g.MeasureString(text, f);
            g.DrawString(text, f, b, rightX - sz.Width, y);
        }
        static float DashLine(Graphics g, float x0, float x1, float y)
        {
            Pen p = new Pen(Color.Black, 1f);
            p.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
            g.DrawLine(p, x0, y, x1, y);
            p.Dispose();
            return y + 4f;
        }

        static void DrawTicket(Graphics g, Order o, string type)
        {
            float W = 272f;          // zone utile ~72mm à 100dpi
            float xL = 6f, xR = W - 6f;
            float y = 6f;
            Brush black = Brushes.Black;
            Font fTitle = new Font("Times New Roman", 19f, FontStyle.Bold);
            Font fSub = new Font(Ui.FontName, 7.5f, FontStyle.Regular);
            Font fB = new Font(Ui.FontName, 9.5f, FontStyle.Bold);
            Font fN = new Font(Ui.FontName, 8.5f, FontStyle.Regular);
            Font fTot = new Font(Ui.FontName, 12.5f, FontStyle.Bold);

            bool recu = (type == "recu");

            y = DrawCenter(g, "ADALYA", fTitle, black, W, y);
            y = DrawCenter(g, "RESTAURANT - CAFE - مطعم ومقهى", fSub, black, W, y);
            y = DrawCenter(g, Store.Cfg.Restaurant, fB, black, W, y + 1);
            y = DashLine(g, xL, xR, y + 2);
            y = DrawCenter(g, recu ? "REÇU / إيصال" : "BON DE COMMANDE / طلب", fB, black, W, y);
            y = DrawCenter(g, Util.FmtDateTime(o.DateIso), fN, black, W, y);
            y += 2;

            DrawLeft(g, "Lieu / المكان : " + o.LocationName, fN, black, xL, y); y += 13;
            string num = o.Id.Length >= 4 ? o.Id.Substring(o.Id.Length - 4).ToUpperInvariant() : o.Id;
            DrawLeft(g, "N° " + num, fN, black, xL, y); y += 13;
            DrawLeft(g, "Employé / العامل : " + o.ServerName, fN, black, xL, y); y += 14;
            y = DashLine(g, xL, xR, y);

            // entête colonnes : Article | P.U | Qté | Total
            float cPU = 150f, cQ = 196f, cT = xR;
            DrawLeft(g, "Article / صنف", fN, black, xL, y);
            DrawRight(g, "P.U", fN, black, cPU + 24, y);
            DrawRight(g, "Qté", fN, black, cQ + 18, y);
            DrawRight(g, "Total", fN, black, cT, y);
            y += 13;
            y = DashLine(g, xL, xR, y);

            foreach (OrderItem it in o.Items)
            {
                // nom (peut prendre 2 lignes)
                string name = it.Name;
                SizeF nsz = g.MeasureString(name, fN, (int)(cPU - xL));
                RectangleF rect = new RectangleF(xL, y, cPU - xL, nsz.Height);
                g.DrawString(name, fN, black, rect);
                DrawRight(g, Util.Num(it.Price), fN, black, cPU + 24, y);
                DrawRight(g, it.Qty.ToString(), fN, black, cQ + 18, y);
                DrawRight(g, Util.Num(it.Price * it.Qty), fN, black, cT, y);
                y += Math.Max(13f, nsz.Height);
            }

            y = DashLine(g, xL, xR, y + 2);
            DrawLeft(g, "TOTAL / المجموع", fTot, black, xL, y);
            DrawRight(g, Util.Money(o.Total), fTot, black, cT, y);
            y += 22;

            if (recu)
            {
                y = DrawCenter(g, "Paiement / الدفع : " + (string.IsNullOrEmpty(o.PaymentName) ? "-" : o.PaymentName) + "  PAYÉ / مدفوع", fN, black, W, y);
                y = DrawCenter(g, "Merci de votre visite !", fN, black, W, y + 3);
                y = DrawCenter(g, "شكرًا لزيارتكم", fN, black, W, y);
            }
            else
            {
                y = DrawCenter(g, "Non payé - à régler en caisse", fN, black, W, y + 2);
                y = DrawCenter(g, "غير مدفوع - يُدفع في الصندوق", fN, black, W, y);
            }

            fTitle.Dispose(); fSub.Dispose(); fB.Dispose(); fN.Dispose(); fTot.Dispose();
        }

        public static bool TestPrint(out string error)
        {
            Order demo = new Order();
            demo.Id = "test0000";
            demo.DateIso = Util.NowIso();
            demo.LocationName = "TEST";
            demo.Table = -1;
            demo.ServerName = (Store.Session != null) ? Store.Session.Name : "Test";
            demo.PaymentName = "Espèces";
            demo.Status = "paid";
            demo.Total = 60;
            OrderItem it = new OrderItem(); it.Name = "Espresso"; it.Price = 60; it.Qty = 1;
            demo.Items.Add(it);
            return PrintTicket(demo, "recu", out error);
        }

        // ------------- RAPPORT A4 -------------
        // Lignes préparées par PageReports : chaque ligne = type + colonnes.
        public class RLine
        {
            public string Kind = "row";   // title | head | row | gap | section
            public string C1 = "", C2 = "", C3 = "";
            public RLine(string kind, string c1, string c2, string c3) { Kind = kind; C1 = c1; C2 = c2; C3 = c3; }
        }

        public static bool PrintReport(List<RLine> lines, out string error)
        {
            error = "";
            try
            {
                PrintDocument pd = new PrintDocument();
                // rapport : laisser le choix de l'imprimante (A4 / PDF...)
                using (PrintDialog dlg = new PrintDialog())
                {
                    dlg.Document = pd;
                    dlg.UseEXDialog = true;
                    if (dlg.ShowDialog() != DialogResult.OK) { error = "annule"; return false; }
                }
                pd.DefaultPageSettings.Margins = new Margins(50, 50, 50, 50);
                int index = 0;
                pd.PrintPage += delegate(object s, PrintPageEventArgs e)
                {
                    Font fTitle = new Font(Ui.FontName, 16f, FontStyle.Bold);
                    Font fSec = new Font(Ui.FontName, 12f, FontStyle.Bold);
                    Font fHead = new Font(Ui.FontName, 9f, FontStyle.Bold);
                    Font fRow = new Font(Ui.FontName, 10f, FontStyle.Regular);
                    float x0 = e.MarginBounds.Left, x1 = e.MarginBounds.Right;
                    float colB = x1 - 210, colC = x1 - 60;
                    float y = e.MarginBounds.Top;
                    while (index < lines.Count)
                    {
                        RLine ln = lines[index];
                        float h = 20f;
                        if (ln.Kind == "title") h = 30f;
                        if (ln.Kind == "section") h = 28f;
                        if (ln.Kind == "gap") h = 12f;
                        if (y + h > e.MarginBounds.Bottom) { e.HasMorePages = true; break; }
                        if (ln.Kind == "title")
                        {
                            SizeF sz = e.Graphics.MeasureString(ln.C1, fTitle);
                            e.Graphics.DrawString(ln.C1, fTitle, Brushes.Black, x0 + (x1 - x0 - sz.Width) / 2f, y);
                        }
                        else if (ln.Kind == "section")
                        {
                            e.Graphics.DrawString(ln.C1, fSec, Brushes.Black, x0, y + 6);
                        }
                        else if (ln.Kind == "head")
                        {
                            e.Graphics.DrawString(ln.C1, fHead, Brushes.Black, x0, y);
                            if (ln.C2.Length > 0) e.Graphics.DrawString(ln.C2, fHead, Brushes.Black, colB, y);
                            if (ln.C3.Length > 0)
                            {
                                SizeF sz = e.Graphics.MeasureString(ln.C3, fHead);
                                e.Graphics.DrawString(ln.C3, fHead, Brushes.Black, colC + 60 - sz.Width, y);
                            }
                            e.Graphics.DrawLine(Pens.Gray, x0, y + 16, x1, y + 16);
                        }
                        else if (ln.Kind == "row")
                        {
                            e.Graphics.DrawString(ln.C1, fRow, Brushes.Black, x0, y);
                            if (ln.C2.Length > 0) e.Graphics.DrawString(ln.C2, fRow, Brushes.Black, colB, y);
                            if (ln.C3.Length > 0)
                            {
                                SizeF sz = e.Graphics.MeasureString(ln.C3, fRow);
                                e.Graphics.DrawString(ln.C3, fRow, Brushes.Black, colC + 60 - sz.Width, y);
                            }
                        }
                        y += h;
                        index++;
                    }
                    if (index >= lines.Count) e.HasMorePages = false;
                    fTitle.Dispose(); fSec.Dispose(); fHead.Dispose(); fRow.Dispose();
                };
                pd.Print();
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }
    }
}
