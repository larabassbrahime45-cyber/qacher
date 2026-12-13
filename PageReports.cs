// =====================================================================
//  ADALYA natif — Page Rapports (journalier / mensuel) + impression A4
//  + export HTML (lisible et imprimable partout).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Adalya
{
    public class ReportData
    {
        public string Label = "";
        public string PeriodKey = "";
        public int Count = 0;
        public double Total = 0;
        public double Matin = 0, Soir = 0;
        public int OpenCount = 0; public double OpenTotal = 0;
        public List<string[]> ByPay = new List<string[]>();
        public List<string[]> ByServer = new List<string[]>();
        public List<string[]> ByLoc = new List<string[]>();
        public List<string[]> ByProduct = new List<string[]>();
        public List<string[]> ByOpen = new List<string[]>();
    }

    public partial class MainForm
    {
        ComboBox _rType;
        ComboBox _rShift;
        ComboBox _rServer;
        DateTimePicker _rDay;
        DateTimePicker _rMonth;
        Panel _reportBox;

        void BuildReports()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 108;
            bar.BackColor = Ui.Panel;

            _rType = Ui.Cb(150, 11f);
            _rType.Items.Add(I18n.T("Journalier", "يومي"));
            _rType.Items.Add(I18n.T("Mensuel", "شهري"));
            _rType.SelectedIndex = 0;
            _rType.Location = new Point(12, 14);
            _rType.SelectedIndexChanged += delegate { SyncReportPickers(); RenderReport(); };
            bar.Controls.Add(_rType);

            _rDay = new DateTimePicker();
            _rDay.Format = DateTimePickerFormat.Custom;
            _rDay.CustomFormat = "dd/MM/yyyy";
            _rDay.Font = Ui.F(11f, false);
            _rDay.Width = 140;
            _rDay.Location = new Point(174, 14);
            _rDay.Value = Util.BusinessDate(DateTime.Now).Date;
            _rDay.ValueChanged += delegate { RenderReport(); };
            bar.Controls.Add(_rDay);

            _rMonth = new DateTimePicker();
            _rMonth.Format = DateTimePickerFormat.Custom;
            _rMonth.CustomFormat = "MM/yyyy";
            _rMonth.ShowUpDown = true;
            _rMonth.Font = Ui.F(11f, false);
            _rMonth.Width = 110;
            _rMonth.Location = new Point(174, 14);
            _rMonth.Visible = false;
            _rMonth.Value = Util.BusinessDate(DateTime.Now).Date;
            _rMonth.ValueChanged += delegate { RenderReport(); };
            bar.Controls.Add(_rMonth);

            // filtre par service : Tous / Matin / Soir
            _rShift = Ui.Cb(150, 11f);
            _rShift.Items.Add(I18n.T("Tous les services", "كل الدوامات"));
            _rShift.Items.Add(I18n.T("Matin (7h-16h)", "صباحي"));
            _rShift.Items.Add(I18n.T("Soir (16h-1h)", "مسائي"));
            _rShift.SelectedIndex = 0;
            _rShift.Location = new Point(324, 14);
            _rShift.SelectedIndexChanged += delegate { RenderReport(); };
            bar.Controls.Add(_rShift);

            // 2e ligne : filtre par SERVEUR (écran seulement — l'impression reste inchangée)
            Label lsrv = Ui.Lbl(I18n.T("Serveur :", "النادل:"), 9.5f, false, Ui.Muted);
            lsrv.Location = new Point(12, 66);
            bar.Controls.Add(lsrv);
            _rServer = Ui.Cb(220, 11f);
            _rServer.Items.Add(I18n.T("Tous les serveurs", "كل النُّدُل"));
            foreach (User u in Store.Users)
                if (u.Role == "serveur") _rServer.Items.Add(u.Name);
            _rServer.SelectedIndex = 0;
            _rServer.Location = new Point(90, 60);
            _rServer.SelectedIndexChanged += delegate { RenderReport(); };
            bar.Controls.Add(_rServer);

            Button bPrint = Ui.Ghost(I18n.T("Imprimer", "طباعة"), 130, 40);
            bPrint.Location = new Point(486, 58);
            bPrint.Click += delegate
            {
                // impression : totaux seulement, SANS détail produits et SANS filtre serveur
                ReportData d = ComputeReport(false);
                string err;
                bool ok = Printing.PrintReport(ReportLines(d, false), out err);
                if (!ok && err != "annule") Toast(I18n.T("Erreur : ", "خطأ: ") + err);
            };
            bar.Controls.Add(bPrint);

            Button bHtml = Ui.Gold1(I18n.T("Exporter (fichier)", "تصدير (ملف)"), 170, 40);
            bHtml.Location = new Point(624, 58);
            bHtml.Click += delegate { ExportReportHtml(); };
            bar.Controls.Add(bHtml);

            Button bMail = Ui.Ghost(I18n.T("Envoyer e-mail", "إرسال بريد"), 150, 40);
            bMail.Location = new Point(802, 58);
            bMail.Click += delegate
            {
                string dayKey = Util.TodayKey();
                if (_rType.SelectedIndex == 0)
                    dayKey = _rDay.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                string err;
                bool ok = EmailReports.SendDailyReport(dayKey, out err);
                if (ok) Toast(I18n.T("Rapport envoyé par e-mail", "تم إرسال التقرير بالبريد"));
                else MessageBox.Show(this, err, "Adalya");
            };
            bar.Controls.Add(bMail);

            _reportBox = new Panel();
            _reportBox.Dock = DockStyle.Fill;
            _reportBox.AutoScroll = true;
            _reportBox.BackColor = Ui.Bg;

            _content.Controls.Add(_reportBox);
            _content.Controls.Add(bar);
            RenderReport();
        }

        void SyncReportPickers()
        {
            bool day = (_rType.SelectedIndex == 0);
            _rDay.Visible = day;
            _rMonth.Visible = !day;
        }

        ReportData ComputeReport(bool applyServerFilter)
        {
            ReportData d = new ReportData();
            bool daily = (_rType.SelectedIndex == 0);
            string key;
            if (daily)
            {
                key = _rDay.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                d.Label = I18n.T("Rapport journalier", "تقرير يومي") + " — " + _rDay.Value.ToString("dd/MM/yyyy");
            }
            else
            {
                key = _rMonth.Value.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                d.Label = I18n.T("Rapport mensuel", "تقرير شهري") + " — " + _rMonth.Value.ToString("MM/yyyy");
            }
            d.PeriodKey = key;

            List<Order> all = Store.Orders.Where(delegate(Order o)
            {
                string k = daily ? Util.DayKeyOf(o.DateIso) : Util.MonthKeyOf(o.DateIso);
                return k == key;
            }).ToList();

            // filtre par service (matin/soir) — s'applique à tout le rapport
            int shiftSel = (_rShift != null) ? _rShift.SelectedIndex : 0;
            if (shiftSel == 1)
            {
                all = all.Where(delegate(Order o) { return o.Shift == "matin"; }).ToList();
                d.Label = d.Label + " — " + I18n.T("Matin", "صباحي");
            }
            else if (shiftSel == 2)
            {
                all = all.Where(delegate(Order o) { return o.Shift == "soir"; }).ToList();
                d.Label = d.Label + " — " + I18n.T("Soir", "مسائي");
            }

            // filtre par serveur (écran uniquement)
            if (applyServerFilter && _rServer != null && _rServer.SelectedIndex > 0)
            {
                string srvName = (string)_rServer.Items[_rServer.SelectedIndex];
                all = all.Where(delegate(Order o) { return o.ServerName == srvName; }).ToList();
                d.Label = d.Label + " — " + srvName;
            }

            List<Order> paid = all.Where(delegate(Order o) { return o.Status == "paid"; }).ToList();
            List<Order> open = all.Where(delegate(Order o) { return o.Status == "open"; }).ToList();

            d.Count = paid.Count;
            d.Total = paid.Sum(delegate(Order o) { return o.Total; });
            d.OpenCount = open.Count;
            d.OpenTotal = open.Sum(delegate(Order o) { return o.Total; });
            d.Matin = paid.Where(delegate(Order o) { return o.Shift == "matin"; }).Sum(delegate(Order o) { return o.Total; });
            d.Soir = paid.Where(delegate(Order o) { return o.Shift == "soir"; }).Sum(delegate(Order o) { return o.Total; });

            Dictionary<string, double> byPay = new Dictionary<string, double>();
            Dictionary<string, double[]> bySrv = new Dictionary<string, double[]>();
            Dictionary<string, double[]> byLoc = new Dictionary<string, double[]>();
            Dictionary<string, double[]> byProd = new Dictionary<string, double[]>();
            foreach (Order o in paid)
            {
                string pk = string.IsNullOrEmpty(o.PaymentName) ? "-" : o.PaymentName;
                if (!byPay.ContainsKey(pk)) byPay[pk] = 0;
                byPay[pk] += o.Total;

                string sk = string.IsNullOrEmpty(o.ServerName) ? "-" : o.ServerName;
                if (!bySrv.ContainsKey(sk)) bySrv[sk] = new double[] { 0, 0 };
                bySrv[sk][0] += 1; bySrv[sk][1] += o.Total;

                string lk = string.IsNullOrEmpty(o.LocationName) ? "-" : o.LocationName;
                if (!byLoc.ContainsKey(lk)) byLoc[lk] = new double[] { 0, 0 };
                byLoc[lk][0] += 1; byLoc[lk][1] += o.Total;

                foreach (OrderItem it in o.Items)
                {
                    if (!byProd.ContainsKey(it.Name)) byProd[it.Name] = new double[] { 0, 0 };
                    byProd[it.Name][0] += it.Qty; byProd[it.Name][1] += it.Price * it.Qty;
                }
            }
            foreach (KeyValuePair<string, double> kv in byPay)
                d.ByPay.Add(new string[] { kv.Key, Util.Money(kv.Value) });
            foreach (KeyValuePair<string, double[]> kv in bySrv)
                d.ByServer.Add(new string[] { kv.Key, ((int)kv.Value[0]).ToString(), Util.Money(kv.Value[1]) });
            foreach (KeyValuePair<string, double[]> kv in byLoc)
                d.ByLoc.Add(new string[] { kv.Key, ((int)kv.Value[0]).ToString(), Util.Money(kv.Value[1]) });
            List<KeyValuePair<string, double[]>> prodSorted = byProd.ToList();
            prodSorted.Sort(delegate(KeyValuePair<string, double[]> a, KeyValuePair<string, double[]> b)
            { return b.Value[0].CompareTo(a.Value[0]); });
            foreach (KeyValuePair<string, double[]> kv in prodSorted)
                d.ByProduct.Add(new string[] { kv.Key, ((int)kv.Value[0]).ToString(), Util.Money(kv.Value[1]) });

            // commandes non payées (ouvertes) : lieu/table + serveur, heure, montant
            List<Order> openSorted = open.OrderBy(delegate(Order o) { return o.DateIso; }).ToList();
            foreach (Order o in openSorted)
            {
                string desc = string.IsNullOrEmpty(o.LocationName) ? "-" : o.LocationName;
                if (!string.IsNullOrEmpty(o.ServerName)) desc += " — " + o.ServerName;
                string hm = Util.ParseIsoLocal(o.DateIso).ToString("HH:mm");
                d.ByOpen.Add(new string[] { desc, hm, Util.Money(o.Total) });
            }
            return d;
        }

        void RenderReport()
        {
            if (_reportBox == null) return;
            _reportBox.Controls.Clear();
            ReportData d = ComputeReport(true);   // écran : filtre serveur appliqué

            FlowLayoutPanel stats = new FlowLayoutPanel();
            stats.SetBounds(0, 0, _reportBox.Width - 24, 74);
            stats.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            stats.BackColor = Ui.Bg;
            stats.Controls.Add(StatBox(d.Count.ToString(), I18n.T("Commandes encaissées", "طلبات محصلة")));
            stats.Controls.Add(StatBox(Util.Money(d.Total), I18n.T("Total encaissé", "إجمالي التحصيل")));
            stats.Controls.Add(StatBox(Util.Money(d.Matin), I18n.T("Service Matin", "دوام صباحي")));
            stats.Controls.Add(StatBox(Util.Money(d.Soir), I18n.T("Service Soir", "دوام مسائي")));
            if (d.OpenCount > 0)
                stats.Controls.Add(StatBox(Util.Money(d.OpenTotal) + " (" + d.OpenCount + ")", I18n.T("En attente", "قيد الانتظار")));
            _reportBox.Controls.Add(stats);

            int y = 84;
            y = AddReportSection(I18n.T("Par mode de paiement", "حسب طريقة الدفع"),
                new string[] { I18n.T("Mode", "الطريقة"), I18n.T("Total", "المجموع") }, d.ByPay, y);
            y = AddReportSection(I18n.T("Par serveur", "حسب النادل"),
                new string[] { I18n.T("Serveur", "النادل"), I18n.T("Cmd", "عدد"), I18n.T("Total", "المجموع") }, d.ByServer, y);
            y = AddReportSection(I18n.T("Par lieu", "حسب المكان"),
                new string[] { I18n.T("Lieu", "المكان"), I18n.T("Cmd", "عدد"), I18n.T("Total", "المجموع") }, d.ByLoc, y);
            y = AddReportSection(I18n.T("Produits vendus", "المنتجات المباعة"),
                new string[] { I18n.T("Produit", "المنتج"), I18n.T("Qté", "كمية"), I18n.T("Total", "المجموع") }, d.ByProduct, y);
            y = AddReportSection(I18n.T("Commandes non payées", "طلبات غير مدفوعة"),
                new string[] { I18n.T("Commande", "الطلب"), I18n.T("Heure", "الساعة"), I18n.T("Total", "المجموع") }, d.ByOpen, y);
        }

        int AddReportSection(string title, string[] heads, List<string[]> rows, int y)
        {
            Label l = Ui.Lbl(title, 12f, true, Ui.Txt);
            l.Location = new Point(4, y);
            _reportBox.Controls.Add(l);
            y += 28;

            ListView lv = new ListView();
            lv.View = View.Details;
            lv.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            lv.FullRowSelect = true;
            lv.BackColor = Ui.Panel; lv.ForeColor = Ui.Txt;
            lv.Font = Ui.F(10f, false);
            int height = 34 + Math.Max(1, rows.Count) * 22;
            if (height > 420) height = 420;
            lv.SetBounds(4, y, 640, height);
            if (heads.Length == 2)
            {
                lv.Columns.Add(heads[0], 380);
                lv.Columns.Add(heads[1], 220, HorizontalAlignment.Right);
            }
            else
            {
                lv.Columns.Add(heads[0], 340);
                lv.Columns.Add(heads[1], 90, HorizontalAlignment.Right);
                lv.Columns.Add(heads[2], 180, HorizontalAlignment.Right);
            }
            foreach (string[] r in rows)
            {
                ListViewItem li = new ListViewItem(r[0]);
                for (int i = 1; i < r.Length; i++) li.SubItems.Add(r[i]);
                lv.Items.Add(li);
            }
            if (rows.Count == 0) lv.Items.Add(new ListViewItem("—"));
            _reportBox.Controls.Add(lv);
            return y + height + 18;
        }

        List<Printing.RLine> ReportLines(ReportData d, bool withProducts)
        {
            List<Printing.RLine> L = new List<Printing.RLine>();
            L.Add(new Printing.RLine("title", "ADALYA — " + Store.Cfg.Restaurant, "", ""));
            L.Add(new Printing.RLine("row", d.Label + "   (" + I18n.T("édité le", "حُرر في") + " " + DateTime.Now.ToString("dd/MM/yyyy HH:mm") + ")", "", ""));
            L.Add(new Printing.RLine("gap", "", "", ""));
            L.Add(new Printing.RLine("row", I18n.T("Commandes encaissées", "طلبات محصلة") + " : " + d.Count, "", ""));
            L.Add(new Printing.RLine("row", I18n.T("Total encaissé", "إجمالي التحصيل") + " : " + Util.Money(d.Total), "", ""));
            L.Add(new Printing.RLine("row", I18n.T("Service Matin", "دوام صباحي") + " : " + Util.Money(d.Matin) + "    " + I18n.T("Service Soir", "دوام مسائي") + " : " + Util.Money(d.Soir), "", ""));
            if (d.OpenCount > 0)
                L.Add(new Printing.RLine("row", I18n.T("En attente", "قيد الانتظار") + " : " + Util.Money(d.OpenTotal) + " (" + d.OpenCount + ")", "", ""));

            L.Add(new Printing.RLine("section", I18n.T("Par mode de paiement", "حسب طريقة الدفع"), "", ""));
            L.Add(new Printing.RLine("head", I18n.T("Mode", "الطريقة"), "", I18n.T("Total", "المجموع")));
            foreach (string[] r in d.ByPay) L.Add(new Printing.RLine("row", r[0], "", r[1]));

            L.Add(new Printing.RLine("section", I18n.T("Par serveur", "حسب النادل"), "", ""));
            L.Add(new Printing.RLine("head", I18n.T("Serveur", "النادل"), I18n.T("Cmd", "عدد"), I18n.T("Total", "المجموع")));
            foreach (string[] r in d.ByServer) L.Add(new Printing.RLine("row", r[0], r[1], r[2]));

            L.Add(new Printing.RLine("section", I18n.T("Par lieu", "حسب المكان"), "", ""));
            L.Add(new Printing.RLine("head", I18n.T("Lieu", "المكان"), I18n.T("Cmd", "عدد"), I18n.T("Total", "المجموع")));
            foreach (string[] r in d.ByLoc) L.Add(new Printing.RLine("row", r[0], r[1], r[2]));

            if (withProducts)
            {
                L.Add(new Printing.RLine("section", I18n.T("Produits vendus", "المنتجات المباعة"), "", ""));
                L.Add(new Printing.RLine("head", I18n.T("Produit", "المنتج"), I18n.T("Qté", "كمية"), I18n.T("Total", "المجموع")));
                foreach (string[] r in d.ByProduct) L.Add(new Printing.RLine("row", r[0], r[1], r[2]));
            }
            if (d.ByOpen.Count > 0)
            {
                L.Add(new Printing.RLine("section", I18n.T("Commandes non payées", "طلبات غير مدفوعة"), "", ""));
                L.Add(new Printing.RLine("head", I18n.T("Commande", "الطلب"), I18n.T("Heure", "الساعة"), I18n.T("Total", "المجموع")));
                foreach (string[] r in d.ByOpen) L.Add(new Printing.RLine("row", r[0], r[1], r[2]));
            }
            return L;
        }

        void ExportReportHtml()
        {
            ReportData d = ComputeReport(true);   // le fichier exporté = ce qui est à l'écran
            StringBuilder sb = new StringBuilder();
            sb.Append("<!doctype html><html><head><meta charset=\"utf-8\"><title>").Append(H(d.Label)).Append("</title>");
            sb.Append("<style>body{font-family:Arial;color:#111;margin:24px} h1{text-align:center} h2{margin:18px 0 6px}");
            sb.Append("table{border-collapse:collapse;width:100%;max-width:640px} td,th{border-bottom:1px solid #ccc;padding:6px 8px;text-align:left}");
            sb.Append(".r{text-align:right}</style></head><body>");
            sb.Append("<h1>ADALYA — ").Append(H(Store.Cfg.Restaurant)).Append("</h1>");
            sb.Append("<p style=\"text-align:center\">").Append(H(d.Label)).Append("</p>");
            sb.Append("<p><b>").Append(I18n.T("Commandes encaissées", "طلبات محصلة")).Append(" :</b> ").Append(d.Count);
            sb.Append("  <b>").Append(I18n.T("Total", "المجموع")).Append(" :</b> ").Append(H(Util.Money(d.Total)));
            sb.Append("  <b>Matin :</b> ").Append(H(Util.Money(d.Matin)));
            sb.Append("  <b>Soir :</b> ").Append(H(Util.Money(d.Soir))).Append("</p>");
            AppendHtmlTable(sb, I18n.T("Par mode de paiement", "حسب طريقة الدفع"), new string[] { "Mode", "Total" }, d.ByPay);
            AppendHtmlTable(sb, I18n.T("Par serveur", "حسب النادل"), new string[] { "Serveur", "Cmd", "Total" }, d.ByServer);
            AppendHtmlTable(sb, I18n.T("Par lieu", "حسب المكان"), new string[] { "Lieu", "Cmd", "Total" }, d.ByLoc);
            AppendHtmlTable(sb, I18n.T("Produits vendus", "المنتجات المباعة"), new string[] { "Produit", "Qté", "Total" }, d.ByProduct);
            AppendHtmlTable(sb, I18n.T("Commandes non payées", "طلبات غير مدفوعة"), new string[] { "Commande", "Heure", "Total" }, d.ByOpen);
            sb.Append("</body></html>");

            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "Page HTML|*.html";
                dlg.FileName = "rapport-adalya-" + d.PeriodKey + ".html";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                Toast(I18n.T("Rapport exporté", "تم تصدير التقرير"));
            }
        }

        static void AppendHtmlTable(StringBuilder sb, string title, string[] heads, List<string[]> rows)
        {
            sb.Append("<h2>").Append(H(title)).Append("</h2><table><tr>");
            for (int i = 0; i < heads.Length; i++)
                sb.Append("<th").Append(i > 0 ? " class=\"r\"" : "").Append(">").Append(H(heads[i])).Append("</th>");
            sb.Append("</tr>");
            foreach (string[] r in rows)
            {
                sb.Append("<tr>");
                for (int i = 0; i < r.Length; i++)
                    sb.Append("<td").Append(i > 0 ? " class=\"r\"" : "").Append(">").Append(H(r[i])).Append("</td>");
                sb.Append("</tr>");
            }
            if (rows.Count == 0) sb.Append("<tr><td>—</td></tr>");
            sb.Append("</table>");
        }

        static string H(string s)
        {
            if (s == null) return "";
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }
    }
}
