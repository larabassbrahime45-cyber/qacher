// =====================================================================
//  ADALYA natif — Pages d'administration :
//  Produits (+catégories, XML), Paiements, Serveurs, Lieux, Paramètres.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Adalya
{
    public partial class MainForm
    {
        // ---------- petites aides formulaires ----------
        Form MkDialog(string title, int w, int h)
        {
            Form f = new Form();
            f.Text = title;
            f.BackColor = Ui.Panel;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false; f.MinimizeBox = false;
            f.StartPosition = FormStartPosition.CenterParent;
            f.ClientSize = new Size(w, h);
            f.RightToLeft = RightToLeft;
            return f;
        }

        TextBox AddTextRow(Form f, string label, string value, int y, bool withOsk)
        {
            Label l = Ui.Lbl(label, 9.5f, false, Ui.Muted);
            l.Location = new Point(16, y);
            f.Controls.Add(l);
            TextBox t = Ui.Tb(value, f.ClientSize.Width - 32 - (withOsk ? 66 : 0), 11f);
            t.Location = new Point(16, y + 20);
            f.Controls.Add(t);
            if (withOsk)
            {
                Button b = Ui.Ghost("ABC", 58, t.Height + 2);
                b.Location = new Point(f.ClientSize.Width - 74, y + 19);
                b.Click += delegate { Ui.OpenWindowsKeyboard(); t.Focus(); };
                f.Controls.Add(b);
            }
            return t;
        }

        TextBox AddNumRow(Form f, string label, string value, int y, bool allowDot)
        {
            Label l = Ui.Lbl(label, 9.5f, false, Ui.Muted);
            l.Location = new Point(16, y);
            f.Controls.Add(l);
            TextBox t = Ui.Tb(value, f.ClientSize.Width - 32 - 66, 11f);
            t.Location = new Point(16, y + 20);
            f.Controls.Add(t);
            Button b = Ui.Ghost("123", 58, t.Height + 2);
            b.Location = new Point(f.ClientSize.Width - 74, y + 19);
            b.Click += delegate
            {
                string v = NumPadDialog.Ask(f, label, t.Text, allowDot);
                if (v != null) t.Text = v;
            };
            f.Controls.Add(b);
            return t;
        }

        void AddDialogButtons(Form f, Action onSave)
        {
            Button cancel = Ui.Ghost(I18n.T("Annuler", "إلغاء"), 140, 48);
            cancel.Location = new Point(16, f.ClientSize.Height - 62);
            cancel.Click += delegate { f.Close(); };
            f.Controls.Add(cancel);
            Button ok = Ui.Gold1(I18n.T("Enregistrer", "حفظ"), 170, 48);
            ok.Location = new Point(f.ClientSize.Width - 186, f.ClientSize.Height - 62);
            ok.Click += delegate { onSave(); };
            f.Controls.Add(ok);
        }

        // =====================================================
        //  PRODUITS
        // =====================================================
        ListBox _catList;
        DataGridView _prodGrid;

        void BuildProduits()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top; bar.Height = 56; bar.BackColor = Ui.Panel;
            int x = 10;
            Button b1 = Ui.Gold1("+ " + I18n.T("Produit", "منتج"), 130, 40); b1.Location = new Point(x, 8); x += 138;
            b1.Click += delegate { EditProductDialog(null); };
            bar.Controls.Add(b1);
            Button b2 = Ui.Ghost("+ " + I18n.T("Catégorie", "فئة"), 130, 40); b2.Location = new Point(x, 8); x += 138;
            b2.Click += delegate { EditCategoryDialog(null); };
            bar.Controls.Add(b2);
            Button b3 = Ui.Ghost(I18n.T("Renommer cat.", "إعادة تسمية"), 130, 40); b3.Location = new Point(x, 8); x += 138;
            b3.Click += delegate
            {
                Category c = SelectedCategory();
                if (c != null) EditCategoryDialog(c);
            };
            bar.Controls.Add(b3);
            Button b4 = Ui.Danger(I18n.T("Suppr. cat.", "حذف الفئة"), 110, 40); b4.Location = new Point(x, 8); x += 118;
            b4.Click += delegate
            {
                Category c = SelectedCategory();
                if (c == null) return;
                int n = Store.Products.Count(delegate(Product p) { return p.CatId == c.Id; });
                if (!Ask(I18n.T("Supprimer", "حذف"), I18n.T("Supprimer cette catégorie ?", "حذف هذه الفئة؟") + (n > 0 ? "\n" + n + " " + I18n.T("produit(s) seront aussi supprimés.", "منتجات ستُحذف أيضًا") : ""))) return;
                Store.Products.RemoveAll(delegate(Product p) { return p.CatId == c.Id; });
                Store.Categories.RemoveAll(delegate(Category cc) { return cc.Id == c.Id; });
                Store.Save(); Go("produits");
            };
            bar.Controls.Add(b4);
            Button b5 = Ui.Ghost(I18n.T("Exporter XML", "تصدير XML"), 130, 40); b5.Location = new Point(x, 8); x += 138;
            b5.Click += delegate
            {
                using (SaveFileDialog dlg = new SaveFileDialog())
                {
                    dlg.Filter = "XML|*.xml";
                    dlg.FileName = "menu-adalya-" + Util.TodayKey() + ".xml";
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    File.WriteAllText(dlg.FileName, Store.MenuXml(), Encoding.UTF8);
                    Toast(I18n.T("Menu exporté en XML", "تم تصدير القائمة"));
                }
            };
            bar.Controls.Add(b5);
            Button b6 = Ui.Ghost(I18n.T("Importer XML", "استيراد XML"), 130, 40); b6.Location = new Point(x, 8);
            b6.Click += delegate
            {
                using (OpenFileDialog dlg = new OpenFileDialog())
                {
                    dlg.Filter = "XML|*.xml";
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    if (!Ask(I18n.T("Importer", "استيراد"), I18n.T("Remplacer le menu actuel par ce fichier ?", "استبدال القائمة الحالية؟"))) return;
                    int count; List<string> bad; string err;
                    if (Store.ImportMenuXml(File.ReadAllText(dlg.FileName, Encoding.UTF8), out count, out bad, out err))
                    {
                        Toast(I18n.T("Menu importé", "تم الاستيراد") + " (" + count + ")");
                        if (bad.Count > 0)
                            MessageBox.Show(this, I18n.T("Prix illisible (mis à 0) pour :\n", "سعر غير صالح لـ:\n") + string.Join(", ", bad.ToArray()), "Adalya");
                        Go("produits");
                    }
                    else MessageBox.Show(this, err, "Adalya");
                }
            };
            bar.Controls.Add(b6);

            _catList = new ListBox();
            _catList.Dock = DockStyle.Left;
            _catList.Width = 220;
            _catList.BackColor = Ui.Panel; _catList.ForeColor = Ui.Txt;
            _catList.Font = Ui.F(11f, false);
            _catList.BorderStyle = BorderStyle.None;
            _catList.ItemHeight = 34;
            _catList.DrawMode = DrawMode.OwnerDrawFixed;
            _catList.DrawItem += delegate(object s, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                bool seld = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
                e.Graphics.FillRectangle(new SolidBrush(seld ? Ui.Gold : Ui.Panel), e.Bounds);
                string txt = _catList.Items[e.Index].ToString();
                TextRenderer.DrawText(e.Graphics, txt, Ui.F(10.5f, seld), e.Bounds, seld ? Color.Black : Ui.Txt,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            };
            foreach (Category c in Store.Categories) _catList.Items.Add(c.Name);
            if (_catList.Items.Count > 0) _catList.SelectedIndex = 0;
            _catList.SelectedIndexChanged += delegate { RenderProductGrid(); };

            _prodGrid = new DataGridView();
            Ui.StyleGrid(_prodGrid);
            _prodGrid.Dock = DockStyle.Fill;
            _prodGrid.Columns.Add("n", I18n.T("Produit", "المنتج"));
            _prodGrid.Columns.Add("p", I18n.T("Prix", "السعر"));
            _prodGrid.Columns.Add("a", I18n.T("Disponibilité", "التوفر"));
            _prodGrid.Columns.Add("s", I18n.T("Statut", "الحالة"));
            DataGridViewButtonColumn cbE = new DataGridViewButtonColumn();
            cbE.Text = I18n.T("Modifier", "تعديل"); cbE.UseColumnTextForButtonValue = true; cbE.FlatStyle = FlatStyle.Flat;
            _prodGrid.Columns.Add(cbE);
            DataGridViewButtonColumn cbD = new DataGridViewButtonColumn();
            cbD.Text = I18n.T("Suppr", "حذف"); cbD.UseColumnTextForButtonValue = true; cbD.FlatStyle = FlatStyle.Flat;
            _prodGrid.Columns.Add(cbD);
            _prodGrid.Columns["p"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            _prodGrid.CellContentClick += delegate(object s, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex < 0) return;
                string pid = (string)_prodGrid.Rows[e.RowIndex].Tag;
                Product p = Store.ProductById(pid);
                if (p == null) return;
                if (e.ColumnIndex == 4) EditProductDialog(p);
                else if (e.ColumnIndex == 5)
                {
                    if (!Ask(I18n.T("Supprimer", "حذف"), I18n.T("Supprimer ce produit ?", "حذف هذا المنتج؟"))) return;
                    Store.Products.RemoveAll(delegate(Product px) { return px.Id == pid; });
                    Store.Save(); RenderProductGrid();
                }
            };

            _content.Controls.Add(_prodGrid);
            _content.Controls.Add(_catList);
            _content.Controls.Add(bar);
            RenderProductGrid();
        }

        Category SelectedCategory()
        {
            if (_catList == null || _catList.SelectedIndex < 0 || _catList.SelectedIndex >= Store.Categories.Count) return null;
            return Store.Categories[_catList.SelectedIndex];
        }

        void RenderProductGrid()
        {
            if (_prodGrid == null) return;
            _prodGrid.Rows.Clear();
            Category c = SelectedCategory();
            if (c == null) return;
            foreach (Product p in Store.Products)
            {
                if (p.CatId != c.Id) continue;
                string av = (p.Avail == "matin") ? I18n.T("Matin seul", "صباحًا فقط")
                          : (p.Avail == "soir") ? I18n.T("Soir seul", "مساءً فقط")
                          : I18n.T("Toute la journée", "طوال اليوم");
                string st = p.Active ? I18n.T("Actif", "مفعل") : I18n.T("Inactif", "معطل");
                int r = _prodGrid.Rows.Add(p.Name, Util.Money(p.Price), av, st, "", "");
                _prodGrid.Rows[r].Tag = p.Id;
                if (!p.Active) _prodGrid.Rows[r].DefaultCellStyle.ForeColor = Ui.Muted;
            }
        }

        void EditProductDialog(Product p)
        {
            bool isNew = (p == null);
            Form f = MkDialog(isNew ? I18n.T("Nouveau produit", "منتج جديد") : I18n.T("Modifier produit", "تعديل منتج"), 420, 430);
            TextBox tName = AddTextRow(f, I18n.T("Nom", "الاسم"), isNew ? "" : p.Name, 12, true);
            TextBox tPrice = AddNumRow(f, I18n.T("Prix", "السعر") + " (" + Store.Cfg.Currency + ")", isNew ? "" : Util.Num(p.Price).Replace(" ", ""), 74, true);

            Label lc = Ui.Lbl(I18n.T("Catégorie", "الفئة"), 9.5f, false, Ui.Muted);
            lc.Location = new Point(16, 136); f.Controls.Add(lc);
            ComboBox cbCat = Ui.Cb(f.ClientSize.Width - 32, 11f);
            cbCat.Location = new Point(16, 156);
            int selCat = 0, i2 = 0;
            foreach (Category c in Store.Categories)
            {
                cbCat.Items.Add(c.Name);
                if (!isNew && c.Id == p.CatId) selCat = i2;
                if (isNew && SelectedCategory() != null && c.Id == SelectedCategory().Id) selCat = i2;
                i2++;
            }
            if (cbCat.Items.Count > 0) cbCat.SelectedIndex = selCat;
            f.Controls.Add(cbCat);

            Label la = Ui.Lbl(I18n.T("Disponibilité", "التوفر"), 9.5f, false, Ui.Muted);
            la.Location = new Point(16, 198); f.Controls.Add(la);
            ComboBox cbAv = Ui.Cb(f.ClientSize.Width - 32, 11f);
            cbAv.Location = new Point(16, 218);
            cbAv.Items.Add(I18n.T("Toute la journée", "طوال اليوم"));
            cbAv.Items.Add(I18n.T("Matin seul (7h-16h)", "صباحًا فقط"));
            cbAv.Items.Add(I18n.T("Soir seul (16h-1h)", "مساءً فقط"));
            cbAv.SelectedIndex = isNew ? 0 : (p.Avail == "matin" ? 1 : p.Avail == "soir" ? 2 : 0);
            f.Controls.Add(cbAv);

            Label ls = Ui.Lbl(I18n.T("Statut", "الحالة"), 9.5f, false, Ui.Muted);
            ls.Location = new Point(16, 260); f.Controls.Add(ls);
            ComboBox cbSt = Ui.Cb(f.ClientSize.Width - 32, 11f);
            cbSt.Location = new Point(16, 280);
            cbSt.Items.Add(I18n.T("Actif", "مفعل"));
            cbSt.Items.Add(I18n.T("Inactif", "معطل"));
            cbSt.SelectedIndex = (isNew || p.Active) ? 0 : 1;
            f.Controls.Add(cbSt);

            AddDialogButtons(f, delegate
            {
                string name = tName.Text.Trim();
                if (name.Length == 0) { MessageBox.Show(f, I18n.T("Nom requis", "الاسم مطلوب"), "Adalya"); return; }
                double price = Util.ParsePrice(tPrice.Text);
                if (price < 0) { MessageBox.Show(f, I18n.T("Prix invalide", "سعر غير صالح"), "Adalya"); return; }
                Category cat = (cbCat.SelectedIndex >= 0 && cbCat.SelectedIndex < Store.Categories.Count) ? Store.Categories[cbCat.SelectedIndex] : null;
                Product target = isNew ? new Product() : p;
                if (isNew) { target.Id = "p" + Util.NewId(); Store.Products.Add(target); }
                target.Name = name;
                target.Price = price;
                if (cat != null) target.CatId = cat.Id;
                target.Avail = (cbAv.SelectedIndex == 1) ? "matin" : (cbAv.SelectedIndex == 2) ? "soir" : "all";
                target.Active = (cbSt.SelectedIndex == 0);
                Store.Save();
                f.Close();
                Toast(I18n.T("Produit enregistré", "تم حفظ المنتج"));
                Go("produits");
            });
            f.ShowDialog(this);
        }

        void EditCategoryDialog(Category c)
        {
            bool isNew = (c == null);
            Form f = MkDialog(isNew ? I18n.T("Nouvelle catégorie", "فئة جديدة") : I18n.T("Renommer catégorie", "إعادة تسمية"), 400, 180);
            TextBox tName = AddTextRow(f, I18n.T("Nom", "الاسم"), isNew ? "" : c.Name, 12, true);
            AddDialogButtons(f, delegate
            {
                string name = tName.Text.Trim();
                if (name.Length == 0) { MessageBox.Show(f, I18n.T("Nom requis", "الاسم مطلوب"), "Adalya"); return; }
                if (isNew) { Category cc = new Category(); cc.Id = "c" + Util.NewId(); cc.Name = name; Store.Categories.Add(cc); }
                else c.Name = name;
                Store.Save(); f.Close(); Go("produits");
            });
            f.ShowDialog(this);
        }

        // =====================================================
        //  PAIEMENTS
        // =====================================================
        void BuildPaiements()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top; bar.Height = 56; bar.BackColor = Ui.Panel;
            Button add = Ui.Gold1("+ " + I18n.T("Mode", "طريقة"), 130, 40);
            add.Location = new Point(10, 8);
            add.Click += delegate { EditPaymentDialog(null); };
            bar.Controls.Add(add);

            DataGridView g = new DataGridView();
            Ui.StyleGrid(g);
            g.Dock = DockStyle.Fill;
            g.Columns.Add("n", I18n.T("Nom", "الاسم"));
            g.Columns.Add("s", I18n.T("Statut", "الحالة"));
            DataGridViewButtonColumn e1 = new DataGridViewButtonColumn();
            e1.Text = I18n.T("Modifier", "تعديل"); e1.UseColumnTextForButtonValue = true; e1.FlatStyle = FlatStyle.Flat;
            g.Columns.Add(e1);
            DataGridViewButtonColumn e2 = new DataGridViewButtonColumn();
            e2.Text = I18n.T("Suppr", "حذف"); e2.UseColumnTextForButtonValue = true; e2.FlatStyle = FlatStyle.Flat;
            g.Columns.Add(e2);

            foreach (Payment p in Store.Payments)
            {
                int r = g.Rows.Add(p.Name, p.Active ? I18n.T("Actif", "مفعل") : I18n.T("Inactif", "معطل"), "", "");
                g.Rows[r].Tag = p.Id;
            }
            g.CellContentClick += delegate(object s, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex < 0) return;
                string pid = (string)g.Rows[e.RowIndex].Tag;
                Payment p = Store.PaymentById(pid);
                if (p == null) return;
                if (e.ColumnIndex == 2) EditPaymentDialog(p);
                else if (e.ColumnIndex == 3)
                {
                    if (!Ask(I18n.T("Supprimer", "حذف"), I18n.T("Supprimer ce mode ?", "حذف هذه الطريقة؟"))) return;
                    Store.Payments.RemoveAll(delegate(Payment x) { return x.Id == pid; });
                    Store.Save(); Go("paiements");
                }
            };
            _content.Controls.Add(g);
            _content.Controls.Add(bar);
        }

        void EditPaymentDialog(Payment p)
        {
            bool isNew = (p == null);
            Form f = MkDialog(isNew ? I18n.T("Nouveau mode", "طريقة جديدة") : I18n.T("Modifier mode", "تعديل"), 400, 250);
            TextBox tName = AddTextRow(f, I18n.T("Nom", "الاسم"), isNew ? "" : p.Name, 12, true);
            Label ls = Ui.Lbl(I18n.T("Statut", "الحالة"), 9.5f, false, Ui.Muted);
            ls.Location = new Point(16, 74); f.Controls.Add(ls);
            ComboBox cb = Ui.Cb(f.ClientSize.Width - 32, 11f);
            cb.Location = new Point(16, 94);
            cb.Items.Add(I18n.T("Actif", "مفعل")); cb.Items.Add(I18n.T("Inactif", "معطل"));
            cb.SelectedIndex = (isNew || p.Active) ? 0 : 1;
            f.Controls.Add(cb);
            AddDialogButtons(f, delegate
            {
                string name = tName.Text.Trim();
                if (name.Length == 0) { MessageBox.Show(f, I18n.T("Nom requis", "الاسم مطلوب"), "Adalya"); return; }
                Payment target = isNew ? new Payment() : p;
                if (isNew) { target.Id = Util.NewId(); Store.Payments.Add(target); }
                target.Name = name; target.Active = (cb.SelectedIndex == 0);
                Store.Save(); f.Close(); Go("paiements");
            });
            f.ShowDialog(this);
        }

        // =====================================================
        //  SERVEURS
        // =====================================================
        void BuildServeurs()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top; bar.Height = 56; bar.BackColor = Ui.Panel;
            Button add = Ui.Gold1("+ " + I18n.T("Serveur", "نادل"), 130, 40);
            add.Location = new Point(10, 8);
            add.Click += delegate { EditServerDialog(null); };
            bar.Controls.Add(add);

            DataGridView g = new DataGridView();
            Ui.StyleGrid(g);
            g.Dock = DockStyle.Fill;
            g.Columns.Add("n", I18n.T("Nom", "الاسم"));
            g.Columns.Add("sh", I18n.T("Service", "الدوام"));
            g.Columns.Add("lo", I18n.T("Lieux (places)", "الأماكن"));
            DataGridViewButtonColumn e1 = new DataGridViewButtonColumn();
            e1.Text = I18n.T("Modifier", "تعديل"); e1.UseColumnTextForButtonValue = true; e1.FlatStyle = FlatStyle.Flat;
            g.Columns.Add(e1);
            DataGridViewButtonColumn e2 = new DataGridViewButtonColumn();
            e2.Text = I18n.T("Suppr", "حذف"); e2.UseColumnTextForButtonValue = true; e2.FlatStyle = FlatStyle.Flat;
            g.Columns.Add(e2);

            foreach (User u in Store.Users)
            {
                if (u.Role != "serveur") continue;
                string sh = (u.Shift == "matin") ? I18n.T("Matin (7h-16h)", "صباحي") : (u.Shift == "soir") ? I18n.T("Soir (16h-1h)", "مسائي") : I18n.T("Toute la journée", "طوال اليوم");
                List<string> ln = new List<string>();
                foreach (string lid in u.LocationIds)
                {
                    Location l = Store.LocationById(lid);
                    if (l != null) ln.Add(l.Name);
                }
                int r = g.Rows.Add(u.Name, sh, string.Join(", ", ln.ToArray()), "", "");
                g.Rows[r].Tag = u.Id;
            }
            g.CellContentClick += delegate(object s, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex < 0) return;
                string uid = (string)g.Rows[e.RowIndex].Tag;
                User u = Store.UserById(uid);
                if (u == null) return;
                if (e.ColumnIndex == 3) EditServerDialog(u);
                else if (e.ColumnIndex == 4)
                {
                    if (!Ask(I18n.T("Supprimer", "حذف"), I18n.T("Supprimer ce serveur ?", "حذف هذا النادل؟"))) return;
                    Store.Users.RemoveAll(delegate(User x) { return x.Id == uid; });
                    Store.Save(); Go("serveurs");
                }
            };
            _content.Controls.Add(g);
            _content.Controls.Add(bar);
        }

        void EditServerDialog(User u)
        {
            // Serveur = simple fiche : nom + service + lieux (AUCUNE connexion, pas de PIN)
            bool isNew = (u == null);
            Form f = MkDialog(isNew ? I18n.T("Nouveau serveur", "نادل جديد") : I18n.T("Modifier serveur", "تعديل نادل"), 430, 410);
            TextBox tName = AddTextRow(f, I18n.T("Nom", "الاسم"), isNew ? "" : u.Name, 12, true);

            Label lsh = Ui.Lbl(I18n.T("Service", "الدوام"), 9.5f, false, Ui.Muted);
            lsh.Location = new Point(16, 74); f.Controls.Add(lsh);
            ComboBox cbSh = Ui.Cb(f.ClientSize.Width - 32, 11f);
            cbSh.Location = new Point(16, 94);
            cbSh.Items.Add(I18n.T("Matin (7h-16h)", "صباحي (7-16)"));
            cbSh.Items.Add(I18n.T("Soir (16h-1h)", "مسائي (16-1)"));
            cbSh.Items.Add(I18n.T("Toute la journée", "طوال اليوم"));
            cbSh.SelectedIndex = isNew ? 0 : (u.Shift == "soir" ? 1 : (u.Shift == "matin" ? 0 : 2));
            f.Controls.Add(cbSh);

            Label llo = Ui.Lbl(I18n.T("Lieux (places) assignés", "الأماكن"), 9.5f, false, Ui.Muted);
            llo.Location = new Point(16, 136); f.Controls.Add(llo);
            CheckedListBox clb = new CheckedListBox();
            clb.SetBounds(16, 156, f.ClientSize.Width - 32, 150);
            clb.BackColor = Ui.Panel2; clb.ForeColor = Ui.Txt;
            clb.Font = Ui.F(10.5f, false);
            clb.CheckOnClick = true;
            clb.BorderStyle = BorderStyle.FixedSingle;
            foreach (Location l in Store.Locations)
            {
                bool check = (!isNew && u.LocationIds.Contains(l.Id));
                clb.Items.Add(l.Name, check);
            }
            f.Controls.Add(clb);

            AddDialogButtons(f, delegate
            {
                string name = tName.Text.Trim();
                if (name.Length == 0) { MessageBox.Show(f, I18n.T("Nom requis", "الاسم مطلوب"), "Adalya"); return; }
                User target = isNew ? new User() : u;
                if (isNew) { target.Id = Util.NewId(); target.Role = "serveur"; Store.Users.Add(target); }
                target.Name = name;
                target.Pin = "";
                target.Shift = (cbSh.SelectedIndex == 1) ? "soir" : (cbSh.SelectedIndex == 2) ? "all" : "matin";
                target.LocationIds = new List<string>();
                for (int i = 0; i < clb.Items.Count; i++)
                    if (clb.GetItemChecked(i) && i < Store.Locations.Count)
                        target.LocationIds.Add(Store.Locations[i].Id);
                Store.Save(); f.Close(); Go("serveurs");
            });
            f.ShowDialog(this);
        }

        // =====================================================
        //  LIEUX & PRIX
        // =====================================================
        void BuildLieux()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top; bar.Height = 56; bar.BackColor = Ui.Panel;
            Button add = Ui.Gold1("+ " + I18n.T("Lieu", "مكان"), 130, 40);
            add.Location = new Point(10, 8);
            add.Click += delegate { EditLocationDialog(null); };
            bar.Controls.Add(add);

            DataGridView g = new DataGridView();
            Ui.StyleGrid(g);
            g.Dock = DockStyle.Fill;
            g.Columns.Add("n", I18n.T("Nom", "الاسم"));
            g.Columns.Add("t", I18n.T("Prix personnalisés", "أسعار مخصصة"));
            g.Columns.Add("s", I18n.T("Employés", "العمّال"));
            DataGridViewButtonColumn e1 = new DataGridViewButtonColumn();
            e1.Text = I18n.T("Modifier / Prix", "تعديل / أسعار"); e1.UseColumnTextForButtonValue = true; e1.FlatStyle = FlatStyle.Flat;
            g.Columns.Add(e1);
            DataGridViewButtonColumn e2 = new DataGridViewButtonColumn();
            e2.Text = I18n.T("Suppr", "حذف"); e2.UseColumnTextForButtonValue = true; e2.FlatStyle = FlatStyle.Flat;
            g.Columns.Add(e2);

            foreach (Location l in Store.Locations)
            {
                List<string> srv = new List<string>();
                foreach (User u in Store.Users)
                    if (u.Role == "serveur" && u.LocationIds.Contains(l.Id)) srv.Add(u.Name);
                int nPrices = (l.Prices == null) ? 0 : l.Prices.Count;
                int r = g.Rows.Add(l.Name, nPrices, string.Join(", ", srv.ToArray()), "", "");
                g.Rows[r].Tag = l.Id;
            }
            g.CellContentClick += delegate(object s, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex < 0) return;
                string lid = (string)g.Rows[e.RowIndex].Tag;
                Location l = Store.LocationById(lid);
                if (l == null) return;
                if (e.ColumnIndex == 3) EditLocationDialog(l);
                else if (e.ColumnIndex == 4)
                {
                    if (!Ask(I18n.T("Supprimer", "حذف"), I18n.T("Supprimer ce lieu ?", "حذف هذا المكان؟"))) return;
                    Store.Locations.RemoveAll(delegate(Location x) { return x.Id == lid; });
                    foreach (User u in Store.Users) u.LocationIds.Remove(lid);
                    Store.Save(); Go("lieux");
                }
            };
            _content.Controls.Add(g);
            _content.Controls.Add(bar);
        }

        void EditLocationDialog(Location l)
        {
            bool isNew = (l == null);
            Form f = MkDialog(isNew ? I18n.T("Nouveau lieu", "مكان جديد") : I18n.T("Modifier lieu / prix", "تعديل مكان / أسعار"), 520, 520);
            TextBox tName = AddTextRow(f, I18n.T("Nom du lieu", "اسم المكان"), isNew ? "" : l.Name, 12, true);

            Label tip = Ui.Lbl(I18n.T("Prix pour ce lieu (vide = prix catalogue)", "أسعار هذا المكان (فارغ = سعر القائمة)"), 9f, false, Ui.Muted);
            tip.Location = new Point(16, 74);
            f.Controls.Add(tip);

            Panel scroll = new Panel();
            scroll.SetBounds(16, 96, f.ClientSize.Width - 32, 340);
            scroll.AutoScroll = true;
            scroll.BackColor = Ui.Bg;
            f.Controls.Add(scroll);

            Dictionary<string, TextBox> boxes = new Dictionary<string, TextBox>();
            int y = 4;
            foreach (Product p in Store.Products)
            {
                Label pn = Ui.Lbl(p.Name + " (" + Util.Money(p.Price) + ")", 9f, false, Ui.Txt);
                pn.Location = new Point(4, y + 6);
                scroll.Controls.Add(pn);
                string cur = "";
                if (!isNew && l.Prices != null && l.Prices.ContainsKey(p.Id))
                    cur = l.Prices[p.Id].ToString(CultureInfo.InvariantCulture);
                TextBox tb = Ui.Tb(cur, 100, 10f);
                tb.Location = new Point(300, y);
                scroll.Controls.Add(tb);
                boxes[p.Id] = tb;
                y += 36;
            }

            AddDialogButtons(f, delegate
            {
                string name = tName.Text.Trim();
                if (name.Length == 0) { MessageBox.Show(f, I18n.T("Nom requis", "الاسم مطلوب"), "Adalya"); return; }
                Location target = isNew ? new Location() : l;
                if (isNew) { target.Id = Util.NewId(); target.Prices = new Dictionary<string, double>(); Store.Locations.Add(target); }
                if (target.Prices == null) target.Prices = new Dictionary<string, double>();
                target.Name = name;
                target.Prices.Clear();
                foreach (KeyValuePair<string, TextBox> kv in boxes)
                {
                    string raw = kv.Value.Text.Trim();
                    if (raw.Length == 0) continue;
                    double pr = Util.ParsePrice(raw);
                    if (pr >= 0) target.Prices[kv.Key] = pr;
                }
                Store.Save(); f.Close(); Go("lieux");
            });
            f.ShowDialog(this);
        }

        // =====================================================
        //  PARAMÈTRES
        // =====================================================
        void BuildParametres()
        {
            Panel scroll = new Panel();
            scroll.Dock = DockStyle.Fill;
            scroll.AutoScroll = true;
            scroll.BackColor = Ui.Bg;
            _content.Controls.Add(scroll);

            int y = 4;

            // --- établissement ---
            y = SectionTitle(scroll, I18n.T("Établissement", "المؤسسة"), y);
            Label l1 = Ui.Lbl(I18n.T("Nom :", "الاسم:"), 9.5f, false, Ui.Muted); l1.Location = new Point(12, y + 4); scroll.Controls.Add(l1);
            TextBox tResto = Ui.Tb(Store.Cfg.Restaurant, 220, 11f); tResto.Location = new Point(150, y); scroll.Controls.Add(tResto);
            Label l2 = Ui.Lbl(I18n.T("Devise :", "العملة:"), 9.5f, false, Ui.Muted); l2.Location = new Point(400, y + 4); scroll.Controls.Add(l2);
            TextBox tCur = Ui.Tb(Store.Cfg.Currency, 90, 11f); tCur.Location = new Point(480, y); scroll.Controls.Add(tCur);
            y += 44;

            // --- horaires ---
            y = SectionTitle(scroll, I18n.T("Horaires des services", "أوقات الدوام"), y);
            Label h1 = Ui.Lbl(I18n.T("Début matin :", "بداية الصباح:"), 9.5f, false, Ui.Muted); h1.Location = new Point(12, y + 4); scroll.Controls.Add(h1);
            TextBox tM = Ui.Tb(Store.Cfg.ShiftMatin, 70, 11f); tM.Location = new Point(150, y); scroll.Controls.Add(tM);
            Label h2 = Ui.Lbl(I18n.T("Début soir :", "بداية المساء:"), 9.5f, false, Ui.Muted); h2.Location = new Point(250, y + 4); scroll.Controls.Add(h2);
            TextBox tS = Ui.Tb(Store.Cfg.ShiftSoir, 70, 11f); tS.Location = new Point(360, y); scroll.Controls.Add(tS);
            Label h3 = Ui.Lbl(I18n.T("Fin de journée :", "نهاية اليوم:"), 9.5f, false, Ui.Muted); h3.Location = new Point(460, y + 4); scroll.Controls.Add(h3);
            TextBox tE = Ui.Tb(Store.Cfg.ShiftEnd, 70, 11f); tE.Location = new Point(590, y); scroll.Controls.Add(tE);
            y += 44;

            // --- comptes de connexion : admin + caissier ---
            y = SectionTitle(scroll, I18n.T("Comptes de connexion (Admin & Caissier)", "حسابات الدخول"), y);
            User admin = Store.Users.FirstOrDefault(delegate(User u) { return u.Role == "admin"; });
            User caiss = Store.Users.FirstOrDefault(delegate(User u) { return u.Role == "caissier"; });

            Label a1 = Ui.Lbl(I18n.T("Admin — Nom :", "المدير — الاسم:"), 9.5f, false, Ui.Muted); a1.Location = new Point(12, y + 4); scroll.Controls.Add(a1);
            TextBox tAdmName = Ui.Tb(admin != null ? admin.Name : "admin", 200, 11f); tAdmName.Location = new Point(150, y); scroll.Controls.Add(tAdmName);
            Label a2 = Ui.Lbl("PIN :", 9.5f, false, Ui.Muted); a2.Location = new Point(380, y + 4); scroll.Controls.Add(a2);
            TextBox tAdmPin = Ui.Tb(admin != null ? admin.Pin : "", 90, 11f); tAdmPin.Location = new Point(430, y); scroll.Controls.Add(tAdmPin);
            y += 40;

            Label c1 = Ui.Lbl(I18n.T("Caissier — Nom :", "أمين الصندوق — الاسم:"), 9.5f, false, Ui.Muted); c1.Location = new Point(12, y + 4); scroll.Controls.Add(c1);
            TextBox tCaiName = Ui.Tb(caiss != null ? caiss.Name : "Caissier", 200, 11f); tCaiName.Location = new Point(150, y); scroll.Controls.Add(tCaiName);
            Label c2 = Ui.Lbl("PIN :", 9.5f, false, Ui.Muted); c2.Location = new Point(380, y + 4); scroll.Controls.Add(c2);
            TextBox tCaiPin = Ui.Tb(caiss != null ? caiss.Pin : "", 90, 11f); tCaiPin.Location = new Point(430, y); scroll.Controls.Add(tCaiPin);
            y += 44;

            Button bSaveAll = Ui.Gold1(I18n.T("Enregistrer les paramètres", "حفظ الإعدادات"), 260, 46);
            bSaveAll.Location = new Point(12, y);
            bSaveAll.Click += delegate
            {
                Store.Cfg.Restaurant = tResto.Text.Trim().Length > 0 ? tResto.Text.Trim() : "Adalya";
                Store.Cfg.Currency = tCur.Text.Trim().Length > 0 ? tCur.Text.Trim() : "MRU";
                Store.Cfg.ShiftMatin = tM.Text.Trim();
                Store.Cfg.ShiftSoir = tS.Text.Trim();
                Store.Cfg.ShiftEnd = tE.Text.Trim();
                string admPin = tAdmPin.Text.Trim();
                string caiPin = tCaiPin.Text.Trim();
                if (admPin.Length >= 4 && admPin.Length <= 6 && caiPin.Length >= 4 && caiPin.Length <= 6 && admPin == caiPin)
                {
                    MessageBox.Show(this, I18n.T("Admin et Caissier ne peuvent pas avoir le même PIN", "لا يمكن أن يتطابق الرمزان"), "Adalya");
                }
                else
                {
                    if (admin != null)
                    {
                        if (tAdmName.Text.Trim().Length > 0) admin.Name = tAdmName.Text.Trim();
                        if (admPin.Length >= 4 && admPin.Length <= 6) admin.Pin = admPin;
                    }
                    if (caiss != null)
                    {
                        if (tCaiName.Text.Trim().Length > 0) caiss.Name = tCaiName.Text.Trim();
                        if (caiPin.Length >= 4 && caiPin.Length <= 6) caiss.Pin = caiPin;
                    }
                }
                Store.Save();
                Toast(I18n.T("Paramètres enregistrés", "تم حفظ الإعدادات"));
                TickClock();
            };
            scroll.Controls.Add(bSaveAll);
            y += 66;

            // --- imprimante ---
            y = SectionTitle(scroll, I18n.T("Imprimante ticket (Rongta USB)", "طابعة التذاكر (Rongta USB)"), y);
            ComboBox cbPr = Ui.Cb(360, 11f);
            cbPr.Location = new Point(12, y);
            cbPr.Items.Add(I18n.T("(Auto : Rongta / ticket USB)", "(تلقائي: Rongta / تذاكر USB)"));
            int selPr = 0, ip = 1;
            string autoPick = Printing.FindTicketPrinter();
            List<string> ticketPrinters = Printing.ListTicketPrinters();
            foreach (string pr in ticketPrinters)
            {
                cbPr.Items.Add(pr);
                if (!string.IsNullOrEmpty(Store.Cfg.PrinterName) && pr == Store.Cfg.PrinterName) selPr = ip;
                else if (selPr == 0 && string.IsNullOrEmpty(Store.Cfg.PrinterName)
                    && autoPick != null && pr == autoPick) selPr = ip;
                ip++;
            }
            if (cbPr.Items.Count > 0) cbPr.SelectedIndex = Math.Min(selPr, cbPr.Items.Count - 1);
            scroll.Controls.Add(cbPr);

            if (ticketPrinters.Count == 0)
            {
                Label noPr = Ui.Lbl(I18n.T("Aucune imprimante détectée — installez le pilote Rongta puis rouvrez Paramètres.", "لا طابعة ظاهرة — ثبّت درايفر Rongta ثم أعد فتح الإعدادات."), 8.5f, false, Ui.Red);
                noPr.Location = new Point(12, y + 36);
                noPr.AutoSize = true;
                scroll.Controls.Add(noPr);
                y += 28;
            }
            else if (!string.IsNullOrEmpty(autoPick))
            {
                Label hintPr = Ui.Lbl(I18n.T("Détectée : ", "المكتشفة: ") + autoPick, 8.5f, false, Ui.Muted);
                hintPr.Location = new Point(12, y + 36);
                hintPr.AutoSize = true;
                scroll.Controls.Add(hintPr);
                y += 22;
            }

            Button bPrSave = Ui.Gold1(I18n.T("Enregistrer", "حفظ"), 130, 40);
            bPrSave.Location = new Point(384, y - 2);
            bPrSave.Click += delegate
            {
                if (cbPr.SelectedIndex <= 0)
                    Store.Cfg.PrinterName = ""; // Auto → FindTicketPrinter (Rongta)
                else
                    Store.Cfg.PrinterName = (string)cbPr.Items[cbPr.SelectedIndex];
                Store.Save();
                Toast(I18n.T("Imprimante enregistrée", "تم حفظ الطابعة")
                    + (string.IsNullOrEmpty(Store.Cfg.PrinterName)
                        ? (" — Auto: " + (Printing.FindTicketPrinter() ?? "?"))
                        : (" — " + Store.Cfg.PrinterName)));
            };
            scroll.Controls.Add(bPrSave);

            Button bPrTest = Ui.Ghost(I18n.T("Test d'impression", "اختبار الطباعة"), 160, 40);
            bPrTest.Location = new Point(522, y - 2);
            bPrTest.Click += delegate
            {
                // enregistrer le choix affiché avant le test
                if (cbPr.SelectedIndex <= 0) Store.Cfg.PrinterName = "";
                else Store.Cfg.PrinterName = (string)cbPr.Items[cbPr.SelectedIndex];
                Store.Save();
                string err;
                bool ok = Printing.TestPrint(out err);
                Toast(ok ? I18n.T("Ticket test envoyé", "أُرسلت تذكرة الاختبار") : (I18n.T("ÉCHEC : ", "فشل: ") + err));
            };
            scroll.Controls.Add(bPrTest);
            y += 52;

            // nombre de tickets par impression (1 ou 2) — modifiable selon les jours
            Label lcb = Ui.Lbl(I18n.T("Bon de commande :", "طلب:"), 9.5f, false, Ui.Muted);
            lcb.Location = new Point(12, y + 4); scroll.Controls.Add(lcb);
            ComboBox cbCopB = Ui.Cb(120, 11f);
            cbCopB.Items.Add(I18n.T("1 ticket", "تذكرة واحدة"));
            cbCopB.Items.Add(I18n.T("2 tickets", "تذكرتان"));
            cbCopB.SelectedIndex = (Store.Cfg.CopiesBon >= 2) ? 1 : 0;
            cbCopB.Location = new Point(160, y);
            cbCopB.SelectedIndexChanged += delegate
            {
                Store.Cfg.CopiesBon = cbCopB.SelectedIndex + 1; Store.Save();
                Toast(I18n.T("Bon de commande : ", "طلب: ") + (cbCopB.SelectedIndex + 1) + " ticket(s)");
            };
            scroll.Controls.Add(cbCopB);

            Label lcr = Ui.Lbl(I18n.T("Reçu :", "إيصال:"), 9.5f, false, Ui.Muted);
            lcr.Location = new Point(310, y + 4); scroll.Controls.Add(lcr);
            ComboBox cbCopR = Ui.Cb(120, 11f);
            cbCopR.Items.Add(I18n.T("1 ticket", "تذكرة واحدة"));
            cbCopR.Items.Add(I18n.T("2 tickets", "تذكرتان"));
            cbCopR.SelectedIndex = (Store.Cfg.CopiesRecu >= 2) ? 1 : 0;
            cbCopR.Location = new Point(380, y);
            cbCopR.SelectedIndexChanged += delegate
            {
                Store.Cfg.CopiesRecu = cbCopR.SelectedIndex + 1; Store.Save();
                Toast(I18n.T("Reçu : ", "إيصال: ") + (cbCopR.SelectedIndex + 1) + " ticket(s)");
            };
            scroll.Controls.Add(cbCopR);
            y += 44;

            Label prNote = Ui.Lbl(I18n.T("Tiroir-caisse : activer « ouvrir le tiroir à l'impression » dans le pilote de l'imprimante.", "درج النقود: فعّل الفتح عند الطباعة في تعريف الطابعة"), 8.5f, false, Ui.Muted);
            prNote.Location = new Point(12, y);
            scroll.Controls.Add(prNote);
            y += 34;

            // --- e-mail / SMTP ---
            y = SectionTitle(scroll, I18n.T("E-mail des rapports", "بريد التقارير"), y);
            CheckBox chkMail = new CheckBox();
            chkMail.Text = I18n.T("Activer l'envoi par e-mail", "تفعيل الإرسال بالبريد");
            chkMail.AutoSize = true;
            chkMail.ForeColor = Ui.Txt;
            chkMail.BackColor = Ui.Bg;
            chkMail.Checked = Store.Cfg.EmailEnabled;
            chkMail.Location = new Point(12, y + 2);
            scroll.Controls.Add(chkMail);
            CheckBox chkAuto = new CheckBox();
            chkAuto.Text = I18n.T("Envoyer automatiquement à la clôture", "إرسال تلقائي عند الإقفال");
            chkAuto.AutoSize = true;
            chkAuto.ForeColor = Ui.Txt;
            chkAuto.BackColor = Ui.Bg;
            chkAuto.Checked = Store.Cfg.EmailAutoClose;
            chkAuto.Location = new Point(280, y + 2);
            scroll.Controls.Add(chkAuto);
            y += 36;

            Label emTo = Ui.Lbl(I18n.T("Destinataire(s) :", "المستلم(ون):"), 9.5f, false, Ui.Muted); emTo.Location = new Point(12, y + 4); scroll.Controls.Add(emTo);
            TextBox tMailTo = Ui.Tb(Store.Cfg.EmailTo, 420, 11f); tMailTo.Location = new Point(150, y); scroll.Controls.Add(tMailTo);
            y += 40;
            Label emFrom = Ui.Lbl(I18n.T("Expéditeur :", "المرسل:"), 9.5f, false, Ui.Muted); emFrom.Location = new Point(12, y + 4); scroll.Controls.Add(emFrom);
            TextBox tMailFrom = Ui.Tb(Store.Cfg.EmailFrom, 420, 11f); tMailFrom.Location = new Point(150, y); scroll.Controls.Add(tMailFrom);
            y += 40;
            Label emHost = Ui.Lbl(I18n.T("Serveur SMTP :", "خادم SMTP:"), 9.5f, false, Ui.Muted); emHost.Location = new Point(12, y + 4); scroll.Controls.Add(emHost);
            TextBox tSmtpHost = Ui.Tb(Store.Cfg.SmtpHost, 220, 11f); tSmtpHost.Location = new Point(150, y); scroll.Controls.Add(tSmtpHost);
            Label emPort = Ui.Lbl(I18n.T("Port :", "المنفذ:"), 9.5f, false, Ui.Muted); emPort.Location = new Point(390, y + 4); scroll.Controls.Add(emPort);
            TextBox tSmtpPort = Ui.Tb(Store.Cfg.SmtpPort.ToString(CultureInfo.InvariantCulture), 70, 11f); tSmtpPort.Location = new Point(450, y); scroll.Controls.Add(tSmtpPort);
            CheckBox chkSsl = new CheckBox();
            chkSsl.Text = "SSL/TLS";
            chkSsl.AutoSize = true;
            chkSsl.ForeColor = Ui.Txt;
            chkSsl.BackColor = Ui.Bg;
            chkSsl.Checked = Store.Cfg.SmtpSsl;
            chkSsl.Location = new Point(540, y + 2);
            scroll.Controls.Add(chkSsl);
            y += 40;
            Label emUser = Ui.Lbl(I18n.T("Utilisateur :", "المستخدم:"), 9.5f, false, Ui.Muted); emUser.Location = new Point(12, y + 4); scroll.Controls.Add(emUser);
            TextBox tSmtpUser = Ui.Tb(Store.Cfg.SmtpUser, 220, 11f); tSmtpUser.Location = new Point(150, y); scroll.Controls.Add(tSmtpUser);
            Label emPass = Ui.Lbl(I18n.T("Mot de passe :", "كلمة المرور:"), 9.5f, false, Ui.Muted); emPass.Location = new Point(390, y + 4); scroll.Controls.Add(emPass);
            TextBox tSmtpPass = Ui.Tb(Store.Cfg.SmtpPass, 160, 11f); tSmtpPass.Location = new Point(500, y); tSmtpPass.UseSystemPasswordChar = true; scroll.Controls.Add(tSmtpPass);
            y += 44;

            Button bMailSave = Ui.Gold1(I18n.T("Enregistrer e-mail", "حفظ البريد"), 180, 40);
            bMailSave.Location = new Point(12, y);
            bMailSave.Click += delegate
            {
                Store.Cfg.EmailEnabled = chkMail.Checked;
                Store.Cfg.EmailAutoClose = chkAuto.Checked;
                Store.Cfg.EmailTo = tMailTo.Text.Trim();
                Store.Cfg.EmailFrom = tMailFrom.Text.Trim();
                Store.Cfg.SmtpHost = tSmtpHost.Text.Trim();
                int port;
                if (!int.TryParse(tSmtpPort.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out port) || port <= 0) port = 587;
                Store.Cfg.SmtpPort = port;
                Store.Cfg.SmtpSsl = chkSsl.Checked;
                Store.Cfg.SmtpUser = tSmtpUser.Text.Trim();
                Store.Cfg.SmtpPass = tSmtpPass.Text;
                Store.Save();
                Toast(I18n.T("E-mail enregistré", "تم حفظ البريد"));
            };
            scroll.Controls.Add(bMailSave);

            Button bMailTest = Ui.Ghost(I18n.T("Tester l'envoi", "اختبار الإرسال"), 160, 40);
            bMailTest.Location = new Point(204, y);
            bMailTest.Click += delegate
            {
                // sauver d'abord les champs affichés
                Store.Cfg.EmailEnabled = true;
                chkMail.Checked = true;
                Store.Cfg.EmailAutoClose = chkAuto.Checked;
                Store.Cfg.EmailTo = tMailTo.Text.Trim();
                Store.Cfg.EmailFrom = tMailFrom.Text.Trim();
                Store.Cfg.SmtpHost = tSmtpHost.Text.Trim();
                int portT;
                if (!int.TryParse(tSmtpPort.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out portT) || portT <= 0) portT = 587;
                Store.Cfg.SmtpPort = portT;
                Store.Cfg.SmtpSsl = chkSsl.Checked;
                Store.Cfg.SmtpUser = tSmtpUser.Text.Trim();
                Store.Cfg.SmtpPass = tSmtpPass.Text;
                Store.Save();
                string err;
                bool ok = EmailReports.SendDailyReport(Util.TodayKey(), out err);
                if (ok) Toast(I18n.T("E-mail envoyé", "تم إرسال البريد"));
                else MessageBox.Show(this, err, "Adalya");
            };
            scroll.Controls.Add(bMailTest);
            y += 52;

            Label mailHint = Ui.Lbl(I18n.T("Gmail : créez un « mot de passe d'application » (compte Google → Sécurité) et collez-le ici — pas le mot de passe normal.", "Gmail: أنشئ «كلمة مرور تطبيق» من حساب Google ← الأمان والصقها هنا — وليس كلمة المرور العادية."), 8.5f, false, Ui.Muted);
            mailHint.Location = new Point(12, y);
            scroll.Controls.Add(mailHint);
            y += 34;

            // --- données ---
            y = SectionTitle(scroll, I18n.T("Données & Sauvegarde", "البيانات والنسخ"), y);
            Button bBackup = Ui.Ghost(I18n.T("Sauvegarde complète", "نسخة كاملة"), 190, 44);
            bBackup.Location = new Point(12, y);
            bBackup.Click += delegate
            {
                using (SaveFileDialog dlg = new SaveFileDialog())
                {
                    dlg.Filter = "JSON|*.json";
                    dlg.FileName = "sauvegarde-adalya-" + Util.TodayKey() + ".json";
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    File.WriteAllText(dlg.FileName, Store.BackupJson(), Encoding.UTF8);
                    Toast(I18n.T("Sauvegarde enregistrée", "تم الحفظ"));
                }
            };
            scroll.Controls.Add(bBackup);

            Button bRestore = Ui.Ghost(I18n.T("Restaurer", "استعادة"), 150, 44);
            bRestore.Location = new Point(210, y);
            bRestore.Click += delegate
            {
                using (OpenFileDialog dlg = new OpenFileDialog())
                {
                    dlg.Filter = "JSON|*.json";
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    if (!Ask(I18n.T("Restaurer", "استعادة"), I18n.T("Toutes les données actuelles seront remplacées. Continuer ?", "سيتم استبدال كل البيانات. متابعة؟"))) return;
                    string err;
                    if (Store.RestoreJson(File.ReadAllText(dlg.FileName, Encoding.UTF8), out err))
                    {
                        MessageBox.Show(this, I18n.T("Sauvegarde restaurée. L'application va se reconnecter.", "تمت الاستعادة"), "Adalya");
                        LogoutRequested = true; Close();
                    }
                    else MessageBox.Show(this, err, "Adalya");
                }
            };
            scroll.Controls.Add(bRestore);

            Button bClose = Ui.Danger(I18n.T("Clôturer / vider les ventes du jour", "إقفال اليوم"), 280, 44);
            bClose.Location = new Point(368, y);
            bClose.Click += delegate
            {
                if (!Ask(I18n.T("Clôturer", "إقفال"), I18n.T("Supprimer les commandes d'aujourd'hui ? Exportez le rapport avant.", "حذف طلبات اليوم؟"))) return;
                string today = Util.TodayKey();
                string mailNote = "";
                if (Store.Cfg.EmailEnabled && Store.Cfg.EmailAutoClose && EmailReports.IsConfigured())
                {
                    string errMail;
                    if (EmailReports.SendDailyReport(today, out errMail))
                        mailNote = " — " + I18n.T("rapport envoyé par e-mail", "تم إرسال التقرير بالبريد");
                    else
                        mailNote = " — " + I18n.T("e-mail non envoyé : ", "لم يُرسل البريد: ") + errMail;
                }
                Store.Orders.RemoveAll(delegate(Order o) { return Util.DayKeyOf(o.DateIso) == today; });
                Store.Save();
                Toast(I18n.T("Journée clôturée", "تم إقفال اليوم") + mailNote);
                Go("parametres");
            };
            scroll.Controls.Add(bClose);
            y += 60;

            Label dataDir = Ui.Lbl(I18n.T("Dossier des données : ", "مجلد البيانات: ") + Store.DataDir, 8.5f, false, Ui.Muted);
            dataDir.Location = new Point(12, y);
            scroll.Controls.Add(dataDir);
        }

        int SectionTitle(Panel parent, string title, int y)
        {
            Label l = Ui.Lbl(title, 12.5f, true, Ui.Gold);
            l.Location = new Point(4, y);
            parent.Controls.Add(l);
            return y + 32;
        }
    }
}
