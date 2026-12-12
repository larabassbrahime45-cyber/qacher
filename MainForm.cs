// =====================================================================
//  ADALYA natif — Fenêtre principale : menu latéral, en-tête, pages.
//  Cette partie : coquille + Caisse + Mes Commandes + actions commande.
//  (Nouvelle Commande -> PageOrder.cs, Rapports -> PageReports.cs,
//   pages d'administration -> PageAdmin.cs)
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Adalya
{
    public class CartState
    {
        public List<OrderItem> Items = new List<OrderItem>();
        public string LocationId = "";
        public int Table = -1;
        public string ServerId = "";     // serveur choisi via la place
        public string ServerName = "";
        public string PaymentId = "";
        public string EditId = "";
        public string ReturnPage = "";
        public void Reset()
        {
            Items = new List<OrderItem>();
            LocationId = ""; Table = -1; ServerId = ""; ServerName = "";
            PaymentId = ""; EditId = ""; ReturnPage = "";
        }
    }

    public partial class MainForm : Form
    {
        public bool LogoutRequested = false;

        Panel _side; Panel _head; Panel _content;
        Label _title; Label _clock; Label _shiftLbl;
        Label _toast; Timer _toastTimer;
        Timer _clockTimer;
        string _page = "";
        CartState _cart = new CartState();

        public MainForm()
        {
            Text = "Adalya — Système de Caisse";
            BackColor = Ui.Bg;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1000, 620);
            try { Icon = new Icon(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icon.ico")); } catch { }
            BuildShell();
            Go("caisse");
        }

        // ---------------- coquille ----------------
        void BuildShell()
        {
            Controls.Clear();
            RightToLeft = (I18n.Lang == "ar") ? RightToLeft.Yes : RightToLeft.No;

            _content = new Panel();
            _content.Dock = DockStyle.Fill;
            _content.BackColor = Ui.Bg;
            _content.Padding = new Padding(14);

            _head = new Panel();
            _head.Dock = DockStyle.Top;
            _head.Height = 56;
            _head.BackColor = Ui.Panel;

            _title = Ui.Lbl("Adalya", 14f, true, Ui.Txt);
            _title.Location = new Point(16, 15);
            _head.Controls.Add(_title);

            _clock = Ui.Lbl("", 10f, false, Ui.Muted);
            _clock.AutoSize = false; _clock.Size = new Size(120, 24);
            _clock.TextAlign = ContentAlignment.MiddleRight;
            _head.Controls.Add(_clock);

            _shiftLbl = Ui.Lbl("", 9.5f, true, Ui.Gold);
            _shiftLbl.AutoSize = false; _shiftLbl.Size = new Size(230, 24);
            _shiftLbl.TextAlign = ContentAlignment.MiddleRight;
            _head.Controls.Add(_shiftLbl);

            Button lang = Ui.Ghost(I18n.Lang == "ar" ? "Français" : "العربية", 100, 32);
            lang.Click += delegate
            {
                I18n.Lang = (I18n.Lang == "ar") ? "fr" : "ar";
                Store.Cfg.Lang = I18n.Lang; Store.Save();
                string cur = _page;
                BuildShell();
                Go(cur);
            };
            _head.Controls.Add(lang);

            _head.Resize += delegate
            {
                _clock.Location = new Point(_head.Width - 136, 16);
                _shiftLbl.Location = new Point(_head.Width - 380, 16);
                lang.Location = new Point(_head.Width - 496, 12);
            };
            _clock.Location = new Point(_head.Width - 136, 16);
            _shiftLbl.Location = new Point(_head.Width - 380, 16);
            lang.Location = new Point(_head.Width - 496, 12);

            _side = new Panel();
            _side.Dock = DockStyle.Left;
            _side.Width = 190;
            _side.BackColor = Ui.Panel;
            BuildNav();

            _toast = new Label();
            _toast.AutoSize = false;
            _toast.Size = new Size(460, 44);
            _toast.BackColor = Ui.Green; _toast.ForeColor = Color.White;
            _toast.Font = Ui.F(10.5f, true);
            _toast.TextAlign = ContentAlignment.MiddleCenter;
            _toast.Visible = false;

            Controls.Add(_content);
            Controls.Add(_side);
            Controls.Add(_head);
            Controls.Add(_toast);
            _toast.BringToFront();

            if (_clockTimer == null)
            {
                _clockTimer = new Timer();
                _clockTimer.Interval = 1000;
                _clockTimer.Tick += delegate { TickClock(); };
                _clockTimer.Start();
            }
            TickClock();

            FormClosed += delegate { if (_clockTimer != null) _clockTimer.Stop(); };
        }

        void TickClock()
        {
            _clock.Text = DateTime.Now.ToString("dd/MM HH:mm");
            _shiftLbl.Text = Util.ShiftLabel(Util.CurrentShift());
        }

        void BuildNav()
        {
            _side.Controls.Clear();

            Label logo = Ui.Lbl("ADALYA", 19f, true, Ui.Gold);
            logo.Font = new Font("Times New Roman", 19f, FontStyle.Bold);
            logo.Location = new Point(34, 16);
            _side.Controls.Add(logo);
            Label logo2 = Ui.Lbl("RESTAURANT-CAFÉ", 7f, false, Ui.Muted);
            logo2.Location = new Point(38, 50);
            _side.Controls.Add(logo2);

            List<string[]> items = new List<string[]>();
            if (Store.Session.Role == "admin")
            {
                items.Add(new string[] { "caisse", I18n.T("Caisse", "الصندوق") });
                items.Add(new string[] { "nouvelle", I18n.T("Nouvelle Commande", "طلب جديد") });
                items.Add(new string[] { "rapports", I18n.T("Rapports", "التقارير") });
                items.Add(new string[] { "produits", I18n.T("Produits", "المنتجات") });
                items.Add(new string[] { "paiements", I18n.T("Paiements", "طرق الدفع") });
                items.Add(new string[] { "serveurs", I18n.T("Serveurs", "النُّدُل") });
                items.Add(new string[] { "lieux", I18n.T("Lieux & Tables", "الأماكن") });
                items.Add(new string[] { "parametres", I18n.T("Paramètres", "الإعدادات") });
            }
            else
            {
                // caissier : la caisse + les commandes
                items.Add(new string[] { "caisse", I18n.T("Caisse", "الصندوق") });
                items.Add(new string[] { "nouvelle", I18n.T("Nouvelle Commande", "طلب جديد") });
            }

            int y = 84;
            foreach (string[] it in items)
            {
                string key = it[0];
                Button b = Ui.Btn(it[1], (_page == key) ? Ui.Gold : Ui.Panel, (_page == key) ? Color.Black : Ui.Txt, 174, 44, 10.5f, _page == key);
                b.Location = new Point(8, y);
                b.TextAlign = ContentAlignment.MiddleLeft;
                b.Tag = key;
                b.Click += delegate { Go(key); };
                _side.Controls.Add(b);
                y += 48;
            }

            Label who = Ui.Lbl(Store.Session.Name, 10f, true, Ui.Txt);
            who.Location = new Point(12, _side.Height - 96);
            who.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            _side.Controls.Add(who);
            Label role = Ui.Lbl(Store.Session.Role == "admin" ? I18n.T("Administrateur", "مدير") : I18n.T("Caissier", "أمين الصندوق"), 8.5f, false, Ui.Muted);
            role.Location = new Point(12, _side.Height - 76);
            role.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            _side.Controls.Add(role);

            Button logout = Ui.Ghost(I18n.T("Déconnexion", "خروج"), 174, 40);
            logout.Location = new Point(8, _side.Height - 52);
            logout.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            logout.Click += delegate { LogoutRequested = true; Close(); };
            _side.Controls.Add(logout);
        }

        public void Toast(string msg)
        {
            _toast.Text = msg;
            _toast.Location = new Point((Width - _toast.Width) / 2, Height - 140);
            _toast.Visible = true;
            _toast.BringToFront();
            if (_toastTimer == null)
            {
                _toastTimer = new Timer();
                _toastTimer.Interval = 2000;
                _toastTimer.Tick += delegate { _toast.Visible = false; _toastTimer.Stop(); };
            }
            _toastTimer.Stop(); _toastTimer.Start();
        }

        bool Ask(string title, string msg)
        {
            return MessageBox.Show(this, msg, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        // ---------------- routeur ----------------
        public void Go(string page)
        {
            _page = page;
            BuildNav();
            _content.Controls.Clear();
            if (page == "caisse") { _title.Text = I18n.T("Caisse", "الصندوق"); BuildCaisse(Store.Session.Role == "admin"); }
            else if (page == "nouvelle") { _title.Text = I18n.T("Nouvelle Commande", "طلب جديد"); BuildOrderPage(); }
            else if (page == "rapports") { _title.Text = I18n.T("Rapports", "التقارير"); BuildReports(); }
            else if (page == "produits") { _title.Text = I18n.T("Produits", "المنتجات"); BuildProduits(); }
            else if (page == "paiements") { _title.Text = I18n.T("Modes de Paiement", "طرق الدفع"); BuildPaiements(); }
            else if (page == "serveurs") { _title.Text = I18n.T("Serveurs", "النُّدُل"); BuildServeurs(); }
            else if (page == "lieux") { _title.Text = I18n.T("Lieux & Tables", "الأماكن والطاولات"); BuildLieux(); }
            else if (page == "parametres") { _title.Text = I18n.T("Paramètres", "الإعدادات"); BuildParametres(); }
        }

        // ---------------- Caisse ----------------
        List<Order> DayOrders()
        {
            string today = Util.TodayKey();
            List<Order> list = Store.Orders.Where(delegate(Order o)
            {
                return Util.DayKeyOf(o.DateIso) == today;
            }).ToList();
            list.Sort(delegate(Order a, Order b) { return string.CompareOrdinal(b.DateIso, a.DateIso); });
            return list;
        }

        Panel StatBox(string value, string label)
        {
            Panel p = new Panel();
            p.Size = new Size(190, 64);
            p.BackColor = Ui.Panel;
            Label v = Ui.Lbl(value, 15f, true, Ui.Gold); v.Location = new Point(10, 6);
            Label l = Ui.Lbl(label, 8.5f, false, Ui.Muted); l.Location = new Point(10, 38);
            p.Controls.Add(v); p.Controls.Add(l);
            return p;
        }

        void BuildCaisse(bool admin)
        {
            List<Order> orders = DayOrders();
            List<Order> paid = orders.Where(delegate(Order o) { return o.Status == "paid"; }).ToList();
            List<Order> open = orders.Where(delegate(Order o) { return o.Status == "open"; }).ToList();
            int activeCount = orders.Count(delegate(Order o) { return o.Status != "cancelled"; });
            double totPaid = paid.Sum(delegate(Order o) { return o.Total; });
            double totOpen = open.Sum(delegate(Order o) { return o.Total; });

            FlowLayoutPanel stats = new FlowLayoutPanel();
            stats.Dock = DockStyle.Top;
            stats.Height = 74;
            stats.BackColor = Ui.Bg;
            stats.Controls.Add(StatBox(activeCount.ToString(), I18n.T("Commandes", "الطلبات")));
            stats.Controls.Add(StatBox(Util.Money(totPaid), I18n.T("Total encaissé", "إجمالي التحصيل")));
            stats.Controls.Add(StatBox(Util.Money(totOpen) + "  (" + open.Count + ")", I18n.T("En attente", "قيد الانتظار")));
            Dictionary<string, double> byPay = new Dictionary<string, double>();
            foreach (Order o in paid)
            {
                string k = string.IsNullOrEmpty(o.PaymentName) ? "-" : o.PaymentName;
                if (!byPay.ContainsKey(k)) byPay[k] = 0;
                byPay[k] += o.Total;
            }
            foreach (KeyValuePair<string, double> kv in byPay)
                stats.Controls.Add(StatBox(Util.Money(kv.Value), kv.Key));

            DataGridView g = new DataGridView();
            Ui.StyleGrid(g);
            g.Dock = DockStyle.Fill;

            g.Columns.Add("h", I18n.T("Heure", "الوقت"));
            g.Columns.Add("p", I18n.T("Lieu · Table", "المكان · طاولة"));
            g.Columns.Add("s", I18n.T("Serveur", "النادل"));
            g.Columns.Add("n", I18n.T("Articles", "أصناف"));
            g.Columns.Add("st", I18n.T("Statut", "الحالة"));
            g.Columns.Add("t", I18n.T("Total", "المجموع"));
            DataGridViewButtonColumn act = new DataGridViewButtonColumn();
            act.HeaderText = "";
            act.Text = I18n.T("Actions", "إجراءات");
            act.UseColumnTextForButtonValue = true;
            act.FlatStyle = FlatStyle.Flat;
            g.Columns.Add(act);
            g.Columns["h"].FillWeight = 40;
            g.Columns["t"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            foreach (Order o in orders)
            {
                string place = o.LocationName + (o.Table >= 0 ? " · T" + o.Table : "");
                string statut = (o.Status == "paid") ? (I18n.T("Payé", "مدفوع") + " · " + o.PaymentName)
                              : (o.Status == "cancelled") ? I18n.T("Annulée", "ملغى")
                              : I18n.T("En attente", "قيد الانتظار");
                int arts = o.Items.Sum(delegate(OrderItem i) { return i.Qty; });
                int r = g.Rows.Add(Util.FmtTime(o.DateIso), place, o.ServerName, arts, statut, Util.Money(o.Total), "");
                g.Rows[r].Tag = o.Id;
                DataGridViewCell stCell = g.Rows[r].Cells["st"];
                if (o.Status == "paid") stCell.Style.ForeColor = Ui.Green;
                else if (o.Status == "cancelled") { stCell.Style.ForeColor = Ui.Red; g.Rows[r].DefaultCellStyle.ForeColor = Ui.Muted; }
                else stCell.Style.ForeColor = Ui.Gold;
            }

            g.CellContentClick += delegate(object s, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex < 0) return;
                if (g.Columns[e.ColumnIndex] is DataGridViewButtonColumn)
                {
                    string id = (string)g.Rows[e.RowIndex].Tag;
                    Order o = Store.OrderById(id);
                    if (o != null) ShowOrderActions(o, admin);
                }
            };

            if (orders.Count == 0)
            {
                Label empty = Ui.Lbl(I18n.T("Aucune commande aujourd'hui.", "لا توجد طلبات اليوم"), 11f, false, Ui.Muted);
                empty.Dock = DockStyle.Fill;
                empty.TextAlign = ContentAlignment.MiddleCenter;
                _content.Controls.Add(empty);
            }
            else _content.Controls.Add(g);
            _content.Controls.Add(stats);
        }

        // ---------------- actions sur une commande ----------------
        void ShowOrderActions(Order o, bool admin)
        {
            Form f = new Form();
            f.Text = I18n.T("Actions", "إجراءات") + " — " + o.LocationName + (o.Table >= 0 ? " · T" + o.Table : "");
            f.BackColor = Ui.Panel;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false; f.MinimizeBox = false;
            f.StartPosition = FormStartPosition.CenterParent;
            f.RightToLeft = RightToLeft;
            int y = 16; int w = 336;
            List<Button> btns = new List<Button>();

            if (o.Status == "open")
            {
                Button b1 = Ui.Gold1(I18n.T("Encaisser", "تحصيل"), w, 52);
                b1.Click += delegate { f.Close(); PayDialog(o); };
                btns.Add(b1);
                Button b2 = Ui.Info(I18n.T("Modifier la commande", "تعديل الطلب"), w, 48);
                b2.Click += delegate { f.Close(); EditOrder(o); };
                btns.Add(b2);
            }
            if (o.Status != "cancelled")
            {
                Button b3 = Ui.Ghost(I18n.T("Imprimer le ticket", "طباعة التذكرة"), w, 48);
                b3.Click += delegate
                {
                    f.Close();
                    string err;
                    bool ok = Printing.PrintTicket(o, o.Status == "paid" ? "recu" : "bon", out err);
                    Toast(ok ? I18n.T("Ticket envoyé à l'imprimante", "أُرسلت التذكرة للطابعة") : (I18n.T("Erreur d'impression : ", "خطأ في الطباعة: ") + err));
                };
                btns.Add(b3);
            }
            Button b4 = Ui.Ghost(I18n.T("Voir le détail", "عرض التفاصيل"), w, 48);
            b4.Click += delegate { f.Close(); ViewOrder(o); };
            btns.Add(b4);
            if (admin && o.Status != "cancelled")
            {
                Button b5 = Ui.Warn(I18n.T("Annuler la commande", "إلغاء الطلب"), w, 48);
                b5.Click += delegate
                {
                    f.Close();
                    if (!Ask(I18n.T("Annuler", "إلغاء"), I18n.T("Annuler cette commande ? Elle sera retirée des totaux.", "إلغاء هذا الطلب؟"))) return;
                    o.Status = "cancelled"; o.CancelledAt = Util.NowIso(); o.CancelledBy = Store.Session.Name;
                    Store.Save(); Toast(I18n.T("Commande annulée", "تم إلغاء الطلب")); Go(_page);
                };
                btns.Add(b5);
            }
            if (admin)
            {
                Button b6 = Ui.Danger(I18n.T("Supprimer définitivement", "حذف نهائي"), w, 48);
                b6.Click += delegate
                {
                    f.Close();
                    if (!Ask(I18n.T("Supprimer", "حذف"), I18n.T("Supprimer définitivement cette commande ?", "حذف هذا الطلب نهائيًا؟"))) return;
                    Store.Orders.RemoveAll(delegate(Order x) { return x.Id == o.Id; });
                    Store.Save(); Toast(I18n.T("Commande supprimée", "تم حذف الطلب")); Go(_page);
                };
                btns.Add(b6);
            }
            Button bc = Ui.Ghost(I18n.T("Fermer", "إغلاق"), w, 44);
            bc.Click += delegate { f.Close(); };
            btns.Add(bc);

            foreach (Button b in btns) { b.Location = new Point(16, y); f.Controls.Add(b); y += b.Height + 8; }
            f.ClientSize = new Size(w + 32, y + 8);
            f.ShowDialog(this);
        }

        void PayDialog(Order o)
        {
            if (o.Status != "open") { Toast(I18n.T("Commande non encaissable", "لا يمكن تحصيل هذا الطلب")); return; }
            Form f = new Form();
            f.Text = I18n.T("Encaisser", "تحصيل");
            f.BackColor = Ui.Panel;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false; f.MinimizeBox = false;
            f.StartPosition = FormStartPosition.CenterParent;
            f.ClientSize = new Size(380, 240);
            f.RightToLeft = RightToLeft;

            Label lt = Ui.Lbl(I18n.T("Total", "المجموع") + " : " + Util.Money(o.Total), 15f, true, Ui.Gold);
            lt.Location = new Point(20, 18);
            f.Controls.Add(lt);

            Label lp = Ui.Lbl(I18n.T("Mode de paiement :", "طريقة الدفع:"), 10f, false, Ui.Txt);
            lp.Location = new Point(20, 66);
            f.Controls.Add(lp);

            ComboBox cb = Ui.Cb(340, 12f);
            cb.Location = new Point(20, 92);
            string defId = Store.DefaultPaymentId();
            int sel = 0, idx = 0;
            foreach (Payment p in Store.Payments)
            {
                if (!p.Active) continue;
                cb.Items.Add(p.Name);
                if (p.Id == defId) sel = idx;
                idx++;
            }
            if (cb.Items.Count > 0) cb.SelectedIndex = sel;
            f.Controls.Add(cb);

            Button cancel = Ui.Ghost(I18n.T("Annuler", "إلغاء"), 150, 52);
            cancel.Location = new Point(20, 160);
            cancel.Click += delegate { f.Close(); };
            f.Controls.Add(cancel);

            Button ok = Ui.Gold1(I18n.T("Valider le paiement", "تأكيد الدفع"), 186, 52);
            ok.Location = new Point(174, 160);
            ok.Click += delegate
            {
                if (cb.SelectedIndex < 0) return;
                string payName = (string)cb.Items[cb.SelectedIndex];
                Payment pm = Store.Payments.FirstOrDefault(delegate(Payment p) { return p.Name == payName && p.Active; });
                Order cur = Store.OrderById(o.Id);
                if (cur == null || cur.Status != "open") { f.Close(); Toast(I18n.T("Commande non encaissable", "لا يمكن تحصيل هذا الطلب")); Go(_page); return; }
                cur.Status = "paid";
                cur.PaymentId = (pm != null) ? pm.Id : "";
                cur.PaymentName = payName;
                cur.PaidAt = Util.NowIso();
                Store.Save();
                f.Close();
                Toast(I18n.T("Commande encaissée", "تم التحصيل") + " — " + Util.Money(cur.Total));
                Go(_page);
            };
            f.Controls.Add(ok);
            f.ShowDialog(this);
        }

        void ViewOrder(Order o)
        {
            Form f = new Form();
            f.Text = I18n.T("Commande", "طلب") + " — " + o.LocationName + (o.Table >= 0 ? " · T" + o.Table : "");
            f.BackColor = Ui.Panel;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false; f.MinimizeBox = false;
            f.StartPosition = FormStartPosition.CenterParent;
            f.ClientSize = new Size(460, 430);
            f.RightToLeft = RightToLeft;

            string statut = (o.Status == "paid") ? (I18n.T("Payé", "مدفوع") + " · " + o.PaymentName)
                          : (o.Status == "cancelled") ? I18n.T("Annulée", "ملغى")
                          : I18n.T("En attente de paiement", "قيد الدفع");
            Label info = Ui.Lbl(Util.FmtDateTime(o.DateIso) + " · " + o.ServerName + " · " + statut, 9.5f, false, Ui.Muted);
            info.Location = new Point(16, 12);
            f.Controls.Add(info);

            ListView lv = new ListView();
            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            lv.BackColor = Ui.Panel2; lv.ForeColor = Ui.Txt;
            lv.Font = Ui.F(10.5f, false);
            lv.SetBounds(16, 40, 428, 280);
            lv.Columns.Add(I18n.T("Article", "صنف"), 210);
            lv.Columns.Add(I18n.T("P.U", "سعر"), 70, HorizontalAlignment.Right);
            lv.Columns.Add(I18n.T("Qté", "كمية"), 50, HorizontalAlignment.Center);
            lv.Columns.Add(I18n.T("Total", "المجموع"), 90, HorizontalAlignment.Right);
            foreach (OrderItem it in o.Items)
            {
                ListViewItem li = new ListViewItem(it.Name);
                li.SubItems.Add(Util.Num(it.Price));
                li.SubItems.Add(it.Qty.ToString());
                li.SubItems.Add(Util.Num(it.Price * it.Qty));
                lv.Items.Add(li);
            }
            f.Controls.Add(lv);

            Label tot = Ui.Lbl(I18n.T("Total", "المجموع") + " : " + Util.Money(o.Total), 14f, true, Ui.Gold);
            tot.Location = new Point(16, 330);
            f.Controls.Add(tot);

            Button pr = Ui.Ghost(I18n.T("Imprimer", "طباعة"), 140, 46);
            pr.Location = new Point(160, 368);
            pr.Click += delegate
            {
                string err;
                bool ok2 = Printing.PrintTicket(o, o.Status == "paid" ? "recu" : "bon", out err);
                Toast(ok2 ? I18n.T("Ticket envoyé", "أُرسلت التذكرة") : (I18n.T("Erreur : ", "خطأ: ") + err));
            };
            f.Controls.Add(pr);

            Button cl = Ui.Gold1(I18n.T("Fermer", "إغلاق"), 140, 46);
            cl.Location = new Point(304, 368);
            cl.Click += delegate { f.Close(); };
            f.Controls.Add(cl);

            f.ShowDialog(this);
        }

        void EditOrder(Order o)
        {
            Order cur = Store.OrderById(o.Id);
            if (cur == null || cur.Status != "open")
            {
                Toast(I18n.T("Seules les commandes en attente sont modifiables", "يمكن تعديل الطلبات قيد الانتظار فقط"));
                return;
            }
            _cart.Reset();
            foreach (OrderItem it in cur.Items)
            {
                OrderItem c = new OrderItem();
                c.ProductId = it.ProductId; c.Name = it.Name; c.Price = it.Price; c.Qty = it.Qty;
                _cart.Items.Add(c);
            }
            _cart.LocationId = cur.LocationId;
            _cart.Table = cur.Table;
            _cart.ServerId = cur.ServerId;
            _cart.ServerName = cur.ServerName;
            _cart.PaymentId = cur.PaymentId;
            _cart.EditId = cur.Id;
            _cart.ReturnPage = _page;
            Go("nouvelle");
        }
    }
}
