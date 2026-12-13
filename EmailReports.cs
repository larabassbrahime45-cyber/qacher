// =====================================================================
//  ADALYA — Envoi des rapports par e-mail (SMTP) quand le PC a Internet.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace Adalya
{
    public static class EmailReports
    {
        public static bool IsConfigured()
        {
            Settings s = Store.Cfg;
            return s.EmailEnabled
                && !string.IsNullOrEmpty(s.EmailTo)
                && !string.IsNullOrEmpty(s.SmtpHost)
                && !string.IsNullOrEmpty(s.SmtpUser)
                && !string.IsNullOrEmpty(s.EmailFrom);
        }

        public static bool NetworkLooksUp()
        {
            try
            {
                return System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable();
            }
            catch { return true; } // tenter quand même l'envoi
        }

        /// <summary>Construit et envoie le rapport du jour commercial (ou d'une clé yyyy-MM-dd).</summary>
        public static bool SendDailyReport(string dayKey, out string error)
        {
            error = "";
            if (!IsConfigured())
            {
                error = I18n.T("Configurez l'e-mail dans Paramètres.", "اضبط البريد في الإعدادات.");
                return false;
            }
            if (!NetworkLooksUp())
            {
                error = I18n.T("Pas de connexion Internet.", "لا يوجد اتصال بالإنترنت.");
                return false;
            }
            if (string.IsNullOrEmpty(dayKey)) dayKey = Util.TodayKey();

            string html = BuildDayHtml(dayKey);
            string subject = "Adalya — " + Store.Cfg.Restaurant + " — " + dayKey;
            return SendHtml(subject, html, out error);
        }

        public static bool SendHtml(string subject, string htmlBody, out string error)
        {
            error = "";
            try
            {
                // Gmail et la plupart des SMTP exigent TLS 1.2 (important sur vieux PC / .NET 4.0)
                try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; }
                catch { }

                Settings s = Store.Cfg;
                using (MailMessage msg = new MailMessage())
                {
                    msg.From = new MailAddress(s.EmailFrom, Store.Cfg.Restaurant);
                    foreach (string part in s.EmailTo.Split(new char[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string addr = part.Trim();
                        if (addr.Length > 0) msg.To.Add(addr);
                    }
                    if (msg.To.Count == 0)
                    {
                        error = I18n.T("Adresse destinataire invalide.", "عنوان المستلم غير صالح.");
                        return false;
                    }
                    msg.Subject = subject;
                    msg.Body = htmlBody;
                    msg.IsBodyHtml = true;
                    msg.BodyEncoding = Encoding.UTF8;
                    msg.SubjectEncoding = Encoding.UTF8;

                    using (SmtpClient client = new SmtpClient(s.SmtpHost, s.SmtpPort > 0 ? s.SmtpPort : 587))
                    {
                        client.EnableSsl = s.SmtpSsl;
                        client.DeliveryMethod = SmtpDeliveryMethod.Network;
                        client.UseDefaultCredentials = false;
                        client.Credentials = new NetworkCredential(s.SmtpUser, s.SmtpPass);
                        client.Timeout = 30000;
                        client.Send(msg);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static string BuildDayHtml(string dayKey)
        {
            List<Order> all = Store.Orders.Where(delegate(Order o)
            {
                return Util.DayKeyOf(o.DateIso) == dayKey && o.Status != "cancelled";
            }).ToList();
            List<Order> paid = all.Where(delegate(Order o) { return o.Status == "paid"; }).ToList();
            List<Order> open = all.Where(delegate(Order o) { return o.Status == "open"; }).ToList();

            double total = paid.Sum(delegate(Order o) { return o.Total; });
            double matin = paid.Where(delegate(Order o) { return o.Shift == "matin"; }).Sum(delegate(Order o) { return o.Total; });
            double soir = paid.Where(delegate(Order o) { return o.Shift == "soir"; }).Sum(delegate(Order o) { return o.Total; });
            double openTot = open.Sum(delegate(Order o) { return o.Total; });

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
                    byProd[it.Name][0] += it.Qty;
                    byProd[it.Name][1] += it.Price * it.Qty;
                }
            }

            StringBuilder sb = new StringBuilder();
            sb.Append("<!doctype html><html><head><meta charset=\"utf-8\"><title>Rapport ").Append(H(dayKey)).Append("</title>");
            sb.Append("<style>body{font-family:Tahoma,Arial,sans-serif;color:#0b1220;margin:24px;background:#f4f7fb}");
            sb.Append(".card{background:#fff;border-radius:8px;padding:16px 20px;max-width:720px;margin:0 auto;");
            sb.Append("box-shadow:0 2px 12px rgba(11,18,32,.08)} h1{color:#0b1220;font-size:20px;margin:0 0 8px}");
            sb.Append("h2{color:#0891b2;font-size:15px;margin:18px 0 8px;border-bottom:1px solid #e2e8f0;padding-bottom:4px}");
            sb.Append("table{border-collapse:collapse;width:100%} td,th{border-bottom:1px solid #e2e8f0;padding:7px 8px;text-align:left;font-size:13px}");
            sb.Append(".r{text-align:right} .muted{color:#64748b;font-size:12px}</style></head><body><div class=\"card\">");
            sb.Append("<h1>ADALYA — ").Append(H(Store.Cfg.Restaurant)).Append("</h1>");
            sb.Append("<p class=\"muted\">").Append(H(I18n.T("Rapport journalier", "تقرير يومي"))).Append(" — ").Append(H(dayKey));
            sb.Append(" · ").Append(H(DateTime.Now.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture))).Append("</p>");
            sb.Append("<p><b>").Append(I18n.T("Commandes encaissées", "طلبات محصلة")).Append(" :</b> ").Append(paid.Count);
            sb.Append(" &nbsp; <b>").Append(I18n.T("Total", "المجموع")).Append(" :</b> ").Append(H(Util.Money(total)));
            sb.Append("<br/><b>").Append(I18n.T("Matin", "صباحي")).Append(" :</b> ").Append(H(Util.Money(matin)));
            sb.Append(" &nbsp; <b>").Append(I18n.T("Soir", "مسائي")).Append(" :</b> ").Append(H(Util.Money(soir)));
            if (open.Count > 0)
                sb.Append("<br/><b>").Append(I18n.T("En attente", "قيد الانتظار")).Append(" :</b> ").Append(H(Util.Money(openTot))).Append(" (").Append(open.Count).Append(")");
            sb.Append("</p>");

            AppendTable(sb, I18n.T("Par paiement", "حسب الدفع"), new string[] { I18n.T("Mode", "الطريقة"), I18n.T("Total", "المجموع") },
                byPay.Select(delegate(KeyValuePair<string, double> kv) { return new string[] { kv.Key, Util.Money(kv.Value) }; }).ToList());
            AppendTable(sb, I18n.T("Par employé", "حسب العامل"), new string[] { I18n.T("Employé", "العامل"), I18n.T("Cmd", "عدد"), I18n.T("Total", "المجموع") },
                bySrv.Select(delegate(KeyValuePair<string, double[]> kv) { return new string[] { kv.Key, ((int)kv.Value[0]).ToString(), Util.Money(kv.Value[1]) }; }).ToList());
            AppendTable(sb, I18n.T("Par lieu", "حسب المكان"), new string[] { I18n.T("Lieu", "المكان"), I18n.T("Cmd", "عدد"), I18n.T("Total", "المجموع") },
                byLoc.Select(delegate(KeyValuePair<string, double[]> kv) { return new string[] { kv.Key, ((int)kv.Value[0]).ToString(), Util.Money(kv.Value[1]) }; }).ToList());
            List<KeyValuePair<string, double[]>> prods = byProd.ToList();
            prods.Sort(delegate(KeyValuePair<string, double[]> a, KeyValuePair<string, double[]> b) { return b.Value[0].CompareTo(a.Value[0]); });
            AppendTable(sb, I18n.T("Produits", "المنتجات"), new string[] { I18n.T("Produit", "المنتج"), I18n.T("Qté", "كمية"), I18n.T("Total", "المجموع") },
                prods.Select(delegate(KeyValuePair<string, double[]> kv) { return new string[] { kv.Key, ((int)kv.Value[0]).ToString(), Util.Money(kv.Value[1]) }; }).ToList());

            sb.Append("<p class=\"muted\">Adalya 2 — envoi automatique</p></div></body></html>");
            return sb.ToString();
        }

        static void AppendTable(StringBuilder sb, string title, string[] heads, List<string[]> rows)
        {
            sb.Append("<h2>").Append(H(title)).Append("</h2><table><tr>");
            for (int i = 0; i < heads.Length; i++)
                sb.Append("<th").Append(i > 0 ? " class=\"r\"" : "").Append(">").Append(H(heads[i])).Append("</th>");
            sb.Append("</tr>");
            if (rows == null || rows.Count == 0)
                sb.Append("<tr><td colspan=\"").Append(heads.Length).Append("\">—</td></tr>");
            else
            {
                foreach (string[] r in rows)
                {
                    sb.Append("<tr>");
                    for (int i = 0; i < r.Length; i++)
                        sb.Append("<td").Append(i > 0 ? " class=\"r\"" : "").Append(">").Append(H(r[i])).Append("</td>");
                    sb.Append("</tr>");
                }
            }
            sb.Append("</table>");
        }

        static string H(string s)
        {
            if (s == null) return "";
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }
    }
}
