// =====================================================================
//  ADALYA natif — Page "Nouvelle Commande" (tactile).
//  Lieu obligatoire, table optionnelle. Bon imprimé à la création,
//  reçu imprimé si encaissement immédiat.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Adalya
{
    public partial class MainForm
    {
        string _activeCat = "";
        Label _placeInfo;
        FlowLayoutPanel _prodFlow;
        FlowLayoutPanel _catFlow;
        Panel _cartList;
        Label _cartTotal;
        ComboBox _paySel;

        bool ProductAvailableNow(Product p)
        {
            if (!p.Active) return false;
            if (p.Avail == "all") return true;
            return p.Avail == Util.CurrentShift();
        }

        void BuildOrderPage()
        {
            if (string.IsNullOrEmpty(_cart.LocationId)) PlaceDialog();

            // ---- panneau panier (droite) : en-tête (haut) + liste (remplit) + pied (bas) ----
            Panel cartPanel = new Panel();
            cartPanel.Dock = DockStyle.Right;
            cartPanel.Width = 350;
            cartPanel.BackColor = Ui.Panel;

            Panel cartHead = new Panel();
            cartHead.Dock = DockStyle.Top;
            cartHead.Height = 40;
            cartHead.BackColor = Ui.Panel;
            Label ch = Ui.Lbl(I18n.T("Commande", "الطلب") + (string.IsNullOrEmpty(_cart.EditId) ? "" : "  [" + I18n.T("Modification", "تعديل") + "]"), 12f, true, string.IsNullOrEmpty(_cart.EditId) ? Ui.Txt : Ui.Gold);
            ch.Location = new Point(12, 10);
            cartHead.Controls.Add(ch);

            _cartList = new Panel();
            _cartList.Dock = DockStyle.Fill;
            _cartList.AutoScroll = true;
            _cartList.BackColor = Ui.Panel;
            _cartList.Padding = new Padding(8, 0, 8, 0);

            Panel foot = new Panel();
            foot.Height = 224;
            foot.Dock = DockStyle.Bottom;
            foot.BackColor = Ui.Panel;

            _cartTotal = Ui.Lbl(Util.Money(0), 16f, true, Ui.Gold);
            _cartTotal.Location = new Point(10, 6);
            foot.Controls.Add(_cartTotal);

            Label lp = Ui.Lbl(I18n.T("Mode de paiement (pour encaisser) :", "طريقة الدفع (للتحصيل):"), 8.5f, false, Ui.Muted);
            lp.Location = new Point(10, 40);
            foot.Controls.Add(lp);

            _paySel = Ui.Cb(328, 11f);
            _paySel.Location = new Point(10, 60);
            string defId = string.IsNullOrEmpty(_cart.PaymentId) ? Store.DefaultPaymentId() : _cart.PaymentId;
            int idx = 0, sel = 0;
            foreach (Payment p in Store.Payments)
            {
                if (!p.Active) continue;
                _paySel.Items.Add(p.Name);
                if (p.Id == defId) sel = idx;
                idx++;
            }
            if (_paySel.Items.Count > 0) _paySel.SelectedIndex = sel;
            foot.Controls.Add(_paySel);

            Button bSave = Ui.Ghost(string.IsNullOrEmpty(_cart.EditId) ? I18n.T("Enregistrer (payer plus tard)", "تسجيل (الدفع لاحقًا)") : I18n.T("Enregistrer les modifications", "حفظ التعديلات"), 160, 62);
            bSave.Location = new Point(10, 96);
            bSave.Click += delegate { SaveOrder(false); };
            foot.Controls.Add(bSave);

            Button bPay = Ui.Gold1(I18n.T("Encaisser (payé)", "تحصيل (مدفوع)"), 160, 62);
            bPay.Location = new Point(178, 96);
            bPay.Click += delegate { SaveOrder(true); };
            foot.Controls.Add(bPay);

            Button bCancel = Ui.Ghost(string.IsNullOrEmpty(_cart.EditId) ? I18n.T("Vider la commande", "إفراغ الطلب") : I18n.T("Annuler la modification", "إلغاء التعديل"), 328, 42);
            bCancel.Location = new Point(10, 168);
            bCancel.Click += delegate
            {
                if (!string.IsNullOrEmpty(_cart.EditId))
                {
                    string rp = string.IsNullOrEmpty(_cart.ReturnPage) ? "caisse" : _cart.ReturnPage;
                    _cart.Reset();
                    Go(rp);
                }
                else { _cart.Items.Clear(); RenderCart(); }
            };
            foot.Controls.Add(bCancel);

            cartPanel.Controls.Add(_cartList);   // Fill en premier
            cartPanel.Controls.Add(foot);        // puis Bottom
            cartPanel.Controls.Add(cartHead);    // puis Top

            // ---- colonne gauche ----
            Panel left = new Panel();
            left.Dock = DockStyle.Fill;
            left.BackColor = Ui.Bg;
            left.Padding = new Padding(0, 0, 8, 0);

            Panel placeBar = new Panel();
            placeBar.Dock = DockStyle.Top;
            placeBar.Height = 56;
            placeBar.BackColor = Ui.Panel;

            _placeInfo = Ui.Lbl("", 11f, true, Ui.Gold);
            _placeInfo.Location = new Point(12, 16);
            placeBar.Controls.Add(_placeInfo);

            Button bPlace = Ui.Ghost(I18n.T("Changer de place", "تغيير المكان"), 160, 38);
            bPlace.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            bPlace.Location = new Point(placeBar.Width - 176, 9);
            placeBar.Resize += delegate { bPlace.Location = new Point(placeBar.Width - 176, 9); };
            bPlace.Click += delegate { PlaceDialog(); RenderPlaceInfo(); };
            placeBar.Controls.Add(bPlace);

            _catFlow = new FlowLayoutPanel();
            _catFlow.Dock = DockStyle.Top;
            _catFlow.AutoSize = true;                       // toutes les catégories visibles (retour à la ligne auto)
            _catFlow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            _catFlow.BackColor = Ui.Bg;
            _catFlow.Padding = new Padding(0, 8, 0, 4);

            _prodFlow = new FlowLayoutPanel();
            _prodFlow.Dock = DockStyle.Fill;
            _prodFlow.AutoScroll = true;
            _prodFlow.BackColor = Ui.Bg;
            _prodFlow.Padding = new Padding(0, 6, 0, 0);

            left.Controls.Add(_prodFlow);
            left.Controls.Add(_catFlow);
            left.Controls.Add(placeBar);

            _content.Controls.Add(left);
            _content.Controls.Add(cartPanel);

            if (string.IsNullOrEmpty(_activeCat) && Store.Categories.Count > 0)
                _activeCat = Store.Categories[0].Id;

            RenderPlaceInfo();
            RenderCats();
            RenderProducts();
            RenderCart();
        }

        void RenderPlaceInfo()
        {
            if (_placeInfo == null) return;
            Location loc = Store.LocationById(_cart.LocationId);
            if (loc == null) { _placeInfo.Text = I18n.T("Aucune place sélectionnée", "لم يتم اختيار مكان"); _placeInfo.ForeColor = Ui.Muted; return; }
            string tbl = (_cart.Table >= 0) ? (I18n.T("Table", "طاولة") + " " + _cart.Table) : I18n.T("Sans table", "بدون طاولة");
            string srv = (_cart.ServerName.Length > 0) ? ("   ·  " + I18n.T("Serveur", "النادل") + " : " + _cart.ServerName) : "";
            _placeInfo.Text = loc.Name + " · " + tbl + srv;
            _placeInfo.ForeColor = Ui.Gold;
        }

        // Serveurs candidats = UNIQUEMENT ceux affectés à CE lieu (jamais ceux des autres lieux)
        // ET dont le service correspond au moment PRÉSENT :
        //   matin  -> serveurs "matin"  + serveurs "toute la journée"
        //   soir   -> serveurs "soir"   + serveurs "toute la journée"
        List<User> CandidateServers(string locationId)
        {
            string shift = Util.CurrentShift();
            return Store.Users.Where(delegate(User u)
            {
                if (u.Role != "serveur") return false;
                if (!u.LocationIds.Contains(locationId)) return false;
                return u.Shift == shift || u.Shift == "all" || u.Shift == "";
            }).ToList();
        }

        void RenderCats()
        {
            _catFlow.Controls.Clear();
            foreach (Category c in Store.Categories)
            {
                bool active = (c.Id == _activeCat);
                // catégories BLANCHES (demande utilisateur), active = or
                Button b = Ui.Btn(c.Name, active ? Ui.Gold : Color.White, Color.Black, 150, 38, 9.5f, true);
                string cid = c.Id;
                b.Click += delegate { _activeCat = cid; RenderCats(); RenderProducts(); };
                _catFlow.Controls.Add(b);
            }
        }

        void RenderProducts()
        {
            _prodFlow.Controls.Clear();
            List<Product> list = Store.Products.Where(delegate(Product p)
            {
                return p.CatId == _activeCat && ProductAvailableNow(p);
            }).ToList();
            if (list.Count == 0)
            {
                Label l = Ui.Lbl(I18n.T("Aucun produit disponible.", "لا توجد منتجات متاحة"), 10.5f, false, Ui.Muted);
                _prodFlow.Controls.Add(l);
                return;
            }
            foreach (Product p in list)
            {
                Button b = Ui.Btn(p.Name + Environment.NewLine + Util.Money(p.Price), Ui.Panel, Ui.Txt, 150, 72, 9.5f, false);
                b.ForeColor = Ui.Txt;
                string pid = p.Id;
                b.Click += delegate { AddToCart(pid); };
                _prodFlow.Controls.Add(b);
            }
        }

        void AddToCart(string productId)
        {
            if (string.IsNullOrEmpty(_cart.LocationId)) { PlaceDialog(); RenderPlaceInfo(); if (string.IsNullOrEmpty(_cart.LocationId)) return; }
            Product p = Store.ProductById(productId);
            if (p == null) return;
            OrderItem ex = _cart.Items.FirstOrDefault(delegate(OrderItem i) { return i.ProductId == productId; });
            if (ex != null) ex.Qty++;
            else
            {
                OrderItem it = new OrderItem();
                it.ProductId = p.Id; it.Name = p.Name; it.Price = p.Price; it.Qty = 1;
                _cart.Items.Add(it);
            }
            RenderCart();
        }

        double CartTotal()
        {
            double t = 0;
            foreach (OrderItem i in _cart.Items) t += i.Price * i.Qty;
            return t;
        }

        void RenderCart()
        {
            if (_cartList == null) return;
            _cartList.Controls.Clear();
            int y = 0;
            foreach (OrderItem it in _cart.Items)
            {
                OrderItem item = it;
                Panel row = new Panel();
                row.SetBounds(0, y, _cartList.Width - 20, 46);
                row.BackColor = Ui.Panel2;

                Label nm = Ui.Lbl(item.Name, 9f, false, Ui.Txt);
                nm.AutoSize = false; nm.SetBounds(6, 4, 140, 18);
                row.Controls.Add(nm);
                Label pr = Ui.Lbl(Util.Num(item.Price * item.Qty), 9f, true, Ui.Gold);
                pr.AutoSize = false; pr.SetBounds(6, 24, 140, 18);
                row.Controls.Add(pr);

                Button minus = Ui.Btn("-", Ui.Panel, Ui.Txt, 38, 38, 13f, true);
                minus.Location = new Point(152, 4);
                minus.Click += delegate
                {
                    item.Qty--;
                    if (item.Qty <= 0) _cart.Items.Remove(item);
                    RenderCart();
                };
                row.Controls.Add(minus);

                Label q = Ui.Lbl(item.Qty.ToString(), 11f, true, Ui.Txt);
                q.AutoSize = false; q.SetBounds(192, 10, 32, 24);
                q.TextAlign = ContentAlignment.MiddleCenter;
                row.Controls.Add(q);

                Button plus = Ui.Btn("+", Ui.Panel, Ui.Txt, 38, 38, 13f, true);
                plus.Location = new Point(226, 4);
                plus.Click += delegate { item.Qty++; RenderCart(); };
                row.Controls.Add(plus);

                Button del = Ui.Btn("X", Ui.Red, Color.White, 34, 38, 10f, true);
                del.Location = new Point(270, 4);
                del.Click += delegate { _cart.Items.Remove(item); RenderCart(); };
                row.Controls.Add(del);

                _cartList.Controls.Add(row);
                y += 50;
            }
            if (_cart.Items.Count == 0)
            {
                Label empty = Ui.Lbl(I18n.T("Panier vide. Touchez un produit.", "السلة فارغة"), 9.5f, false, Ui.Muted);
                empty.Location = new Point(8, 8);
                _cartList.Controls.Add(empty);
            }
            if (_cartTotal != null) _cartTotal.Text = Util.Money(CartTotal());
        }

        // ---------------- choix de la place ----------------
        void PlaceDialog()
        {
            Form f = new Form();
            f.Text = I18n.T("Choisir la place", "اختر المكان");
            f.BackColor = Ui.Panel;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false; f.MinimizeBox = false;
            f.StartPosition = FormStartPosition.CenterParent;
            f.ClientSize = new Size(560, 470);
            f.RightToLeft = RightToLeft;

            // lieux du serveur d'abord
            List<Location> mine = Store.Locations;
            if (Store.Session.Role == "serveur" && Store.Session.LocationIds.Count > 0)
            {
                List<Location> filt = Store.Locations.Where(delegate(Location l)
                { return Store.Session.LocationIds.Contains(l.Id); }).ToList();
                if (filt.Count > 0) mine = filt;
            }

            string selLoc = string.IsNullOrEmpty(_cart.LocationId) ? (mine.Count > 0 ? mine[0].Id : "") : _cart.LocationId;
            int selTable = _cart.Table;
            string selSrv = _cart.ServerId;

            Label ll = Ui.Lbl(I18n.T("Lieu :", "المكان:"), 10.5f, true, Ui.Txt);
            ll.Location = new Point(16, 12);
            f.Controls.Add(ll);

            FlowLayoutPanel locFlow = new FlowLayoutPanel();
            locFlow.SetBounds(16, 36, 528, 62);
            locFlow.BackColor = Ui.Panel;
            f.Controls.Add(locFlow);

            Label lt = Ui.Lbl(I18n.T("Table (optionnel) :", "الطاولة (اختياري):"), 10.5f, true, Ui.Txt);
            lt.Location = new Point(16, 104);
            f.Controls.Add(lt);

            FlowLayoutPanel tblFlow = new FlowLayoutPanel();
            tblFlow.SetBounds(16, 128, 528, 168);
            tblFlow.AutoScroll = true;
            tblFlow.BackColor = Ui.Panel;
            f.Controls.Add(tblFlow);

            Label lsrv = Ui.Lbl(I18n.T("Serveur de cette place :", "نادل هذا المكان:"), 10.5f, true, Ui.Txt);
            lsrv.Location = new Point(16, 302);
            f.Controls.Add(lsrv);

            FlowLayoutPanel srvFlow = new FlowLayoutPanel();
            srvFlow.SetBounds(16, 326, 528, 66);
            srvFlow.AutoScroll = true;
            srvFlow.BackColor = Ui.Panel;
            f.Controls.Add(srvFlow);

            Action renderTables = null;
            Action renderLocs = null;
            Action renderSrv = null;

            renderTables = delegate
            {
                tblFlow.Controls.Clear();
                Location loc = Store.Locations.FirstOrDefault(delegate(Location x) { return x.Id == selLoc; });
                Button none = Ui.Btn(I18n.T("Sans table", "بدون طاولة"), selTable < 0 ? Ui.Gold : Ui.Panel2, selTable < 0 ? Color.Black : Ui.Txt, 118, 52, 9.5f, true);
                none.Click += delegate { selTable = -1; renderTables(); };
                tblFlow.Controls.Add(none);
                if (loc != null)
                {
                    for (int t = 1; t <= loc.Tables; t++)
                    {
                        int tt = t;
                        Button b = Ui.Btn(t.ToString(), selTable == t ? Ui.Gold : Ui.Panel2, selTable == t ? Color.Black : Ui.Txt, 58, 52, 12f, true);
                        b.Click += delegate { selTable = tt; renderTables(); };
                        tblFlow.Controls.Add(b);
                    }
                }
            };

            renderSrv = delegate
            {
                srvFlow.Controls.Clear();
                List<User> cands = CandidateServers(selLoc);
                // si le serveur choisi n'est plus candidat -> reset ; un seul candidat -> auto
                bool still = cands.Any(delegate(User u) { return u.Id == selSrv; });
                if (!still) selSrv = (cands.Count == 1) ? cands[0].Id : "";
                if (cands.Count == 0)
                {
                    Label none = Ui.Lbl(I18n.T("Aucun serveur pour ce lieu et ce service (page Serveurs).", "لا يوجد نادل لهذا المكان في هذا الدوام"), 9.5f, false, Ui.Muted);
                    srvFlow.Controls.Add(none);
                    return;
                }
                foreach (User u in cands)
                {
                    string uid = u.Id;
                    bool act = (uid == selSrv);
                    Button b = Ui.Btn(u.Name, act ? Ui.Gold : Ui.Panel2, act ? Color.Black : Ui.Txt, 126, 54, 9.5f, true);
                    b.Click += delegate { selSrv = uid; renderSrv(); };
                    srvFlow.Controls.Add(b);
                }
            };

            renderLocs = delegate
            {
                locFlow.Controls.Clear();
                foreach (Location l in mine)
                {
                    string lid = l.Id;
                    bool act = (lid == selLoc);
                    Button b = Ui.Btn(l.Name, act ? Ui.Gold : Ui.Panel2, act ? Color.Black : Ui.Txt, 122, 50, 10f, true);
                    b.Click += delegate { selLoc = lid; selTable = -1; renderLocs(); renderTables(); renderSrv(); };
                    locFlow.Controls.Add(b);
                }
            };

            renderLocs(); renderTables(); renderSrv();

            Button cancel = Ui.Ghost(I18n.T("Annuler", "إلغاء"), 150, 52);
            cancel.Location = new Point(16, 404);
            cancel.Click += delegate { f.Close(); };
            f.Controls.Add(cancel);

            Button ok = Ui.Gold1(I18n.T("Confirmer", "تأكيد"), 200, 52);
            ok.Location = new Point(344, 404);
            ok.Click += delegate
            {
                if (string.IsNullOrEmpty(selLoc)) { MessageBox.Show(f, I18n.T("Choisissez un lieu", "اختر المكان"), "Adalya"); return; }
                List<User> cands = CandidateServers(selLoc);
                if (cands.Count > 0 && string.IsNullOrEmpty(selSrv))
                { MessageBox.Show(f, I18n.T("Choisissez le serveur de cette place", "اختر النادل"), "Adalya"); return; }
                _cart.LocationId = selLoc;
                _cart.Table = selTable;
                User srv = Store.UserById(selSrv);
                _cart.ServerId = (srv != null) ? srv.Id : "";
                _cart.ServerName = (srv != null) ? srv.Name : "";
                f.Close();
            };
            f.Controls.Add(ok);

            f.ShowDialog(this);
        }

        // ---------------- enregistrement ----------------
        void SaveOrder(bool encaisser)
        {
            if (_cart.Items.Count == 0) { Toast(I18n.T("Panier vide", "السلة فارغة")); return; }
            if (string.IsNullOrEmpty(_cart.LocationId)) { Toast(I18n.T("Choisissez d'abord la place", "اختر المكان أولًا")); PlaceDialog(); return; }

            Location loc = Store.LocationById(_cart.LocationId);
            string payId = "", payName = "";
            if (encaisser)
            {
                if (_paySel == null || _paySel.SelectedIndex < 0) { Toast(I18n.T("Choisissez un mode de paiement", "اختر طريقة الدفع")); return; }
                payName = (string)_paySel.Items[_paySel.SelectedIndex];
                Payment pm = Store.Payments.FirstOrDefault(delegate(Payment p) { return p.Name == payName && p.Active; });
                payId = (pm != null) ? pm.Id : "";
            }

            string nowIso = Util.NowIso();

            if (!string.IsNullOrEmpty(_cart.EditId))
            {
                // ----- modification -----
                Order ord = Store.OrderById(_cart.EditId);
                if (ord == null || ord.Status != "open")
                {
                    Toast(I18n.T("Commande non modifiable (déjà encaissée ou annulée)", "لا يمكن تعديل الطلب"));
                    string rpx = string.IsNullOrEmpty(_cart.ReturnPage) ? "caisse" : _cart.ReturnPage;
                    _cart.Reset(); Go(rpx); return;
                }
                ord.LocationId = _cart.LocationId;
                if (loc != null) ord.LocationName = loc.Name;   // garder l'ancien nom si lieu supprimé
                ord.Table = _cart.Table;
                if (_cart.ServerName.Length > 0) { ord.ServerId = _cart.ServerId; ord.ServerName = _cart.ServerName; }
                ord.Items = new List<OrderItem>();
                foreach (OrderItem i in _cart.Items)
                {
                    OrderItem c = new OrderItem();
                    c.ProductId = i.ProductId; c.Name = i.Name; c.Price = i.Price; c.Qty = i.Qty;
                    ord.Items.Add(c);
                }
                ord.Total = CartTotal();
                if (encaisser) { ord.Status = "paid"; ord.PaymentId = payId; ord.PaymentName = payName; ord.PaidAt = nowIso; }
                if (!Store.Save()) return;
                Toast((encaisser ? I18n.T("Commande encaissée", "تم التحصيل") : I18n.T("Commande modifiée", "تم تعديل الطلب")) + " — " + Util.Money(ord.Total));
                string errE; Printing.PrintTicket(ord, encaisser ? "recu" : "bon", out errE);
                string rp = string.IsNullOrEmpty(_cart.ReturnPage) ? "caisse" : _cart.ReturnPage;
                _cart.Reset(); Go(rp);
                return;
            }

            // ----- création -----
            Order o = new Order();
            o.Id = Util.NewId();
            o.DateIso = nowIso;
            o.LocationId = _cart.LocationId;
            o.LocationName = (loc != null) ? loc.Name : "";
            o.Table = _cart.Table;
            // le serveur vient du choix de la place ; à défaut, le compte connecté (caissier)
            o.ServerId = (_cart.ServerName.Length > 0) ? _cart.ServerId : Store.Session.Id;
            o.ServerName = (_cart.ServerName.Length > 0) ? _cart.ServerName : Store.Session.Name;
            o.Shift = Util.CurrentShift();
            foreach (OrderItem i in _cart.Items)
            {
                OrderItem c = new OrderItem();
                c.ProductId = i.ProductId; c.Name = i.Name; c.Price = i.Price; c.Qty = i.Qty;
                o.Items.Add(c);
            }
            o.Total = CartTotal();
            if (encaisser) { o.Status = "paid"; o.PaymentId = payId; o.PaymentName = payName; o.PaidAt = nowIso; }
            Store.Orders.Add(o);
            if (!Store.Save()) { Store.Orders.Remove(o); return; }
            Toast((encaisser ? I18n.T("Commande encaissée", "تم التحصيل") : I18n.T("Commande enregistrée", "تم تسجيل الطلب")) + " — " + Util.Money(o.Total));
            string err; Printing.PrintTicket(o, encaisser ? "recu" : "bon", out err);
            _cart.Reset();
            Go("nouvelle");
        }
    }
}
