// =====================================================================
//  ADALYA natif — Écran de connexion (tactile : gros boutons + pavé PIN).
// =====================================================================
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Adalya
{
    public class LoginForm : Form
    {
        string _selectedUserId = "";
        TextBox _pin;
        Label _err;
        FlowLayoutPanel _usersRow;
        Label _title;
        Label _sub;
        Button _langBtn;

        public LoginForm()
        {
            Text = "Adalya 2 — Connexion";
            BackColor = Ui.Bg;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(560, 640);
            try { Icon = new Icon(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icon.ico")); } catch { }
            Build();
        }

        void Build()
        {
            Controls.Clear();
            RightToLeft = (I18n.Lang == "ar") ? RightToLeft.Yes : RightToLeft.No;

            _langBtn = Ui.Ghost(I18n.Lang == "ar" ? "Français" : "العربية", 110, 34);
            _langBtn.Location = new Point(ClientSize.Width - 126, 10);
            _langBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _langBtn.Click += delegate
            {
                I18n.Lang = (I18n.Lang == "ar") ? "fr" : "ar";
                Store.Cfg.Lang = I18n.Lang; Store.Save();
                Build();
            };
            Controls.Add(_langBtn);

            _title = Ui.Lbl("ADALYA", 30f, true, Ui.Gold);
            _title.Font = new Font("Times New Roman", 30f, FontStyle.Bold);
            _title.Location = new Point(0, 26);
            Controls.Add(_title);
            _title.Left = (ClientSize.Width - _title.Width) / 2;

            _sub = Ui.Lbl("RESTAURANT - CAFÉ", 10f, false, Ui.Muted);
            _sub.Location = new Point(0, 76);
            Controls.Add(_sub);
            _sub.Left = (ClientSize.Width - _sub.Width) / 2;

            Label lu = Ui.Lbl(I18n.T("Choisissez votre profil :", "اختر ملفك:"), 11f, true, Ui.Txt);
            lu.Location = new Point(24, 112);
            Controls.Add(lu);

            _usersRow = new FlowLayoutPanel();
            _usersRow.Location = new Point(20, 140);
            _usersRow.Size = new Size(ClientSize.Width - 40, 128);
            _usersRow.BackColor = Ui.Bg;
            _usersRow.AutoScroll = true;
            Controls.Add(_usersRow);
            RenderUserButtons();

            Label lp = Ui.Lbl(I18n.T("Mot de passe (PIN) :", "كلمة السر:"), 11f, true, Ui.Txt);
            lp.Location = new Point(24, 278);
            Controls.Add(lp);

            _pin = new TextBox();
            _pin.PasswordChar = '*';
            _pin.Font = Ui.F(20f, true);
            _pin.TextAlign = HorizontalAlignment.Center;
            _pin.BackColor = Color.FromArgb(8, 14, 26); _pin.ForeColor = Ui.Gold;
            _pin.BorderStyle = BorderStyle.FixedSingle;
            _pin.SetBounds(24, 306, ClientSize.Width - 48, 42);
            _pin.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) DoLogin(); };
            Controls.Add(_pin);

            _err = Ui.Lbl(" ", 10f, false, Ui.Red);
            _err.Location = new Point(24, 352);
            Controls.Add(_err);

            // pavé numérique intégré
            string[] keys = new string[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "<" };
            int x0 = 110, y0 = 378, bw = 108, bh = 46, gap = 8;
            for (int i = 0; i < keys.Length; i++)
            {
                string k = keys[i];
                Button b = Ui.Btn(k, Ui.Panel2, Ui.Txt, bw, bh, 14f, true);
                b.Left = x0 + (i % 3) * (bw + gap);
                b.Top = y0 + (i / 3) * (bh + gap);
                b.Click += delegate
                {
                    if (k == "C") _pin.Text = "";
                    else if (k == "<") { if (_pin.Text.Length > 0) _pin.Text = _pin.Text.Substring(0, _pin.Text.Length - 1); }
                    else if (_pin.Text.Length < 6) _pin.Text = _pin.Text + k;
                };
                Controls.Add(b);
            }

            Button ok = Ui.Gold1(I18n.T("Se connecter", "دخول"), ClientSize.Width - 48, 52);
            ok.Location = new Point(24, 578);
            ok.Click += delegate { DoLogin(); };
            Controls.Add(ok);
        }

        void RenderUserButtons()
        {
            _usersRow.Controls.Clear();
            foreach (User u in Store.Users)
            {
                // Connexion : UNIQUEMENT admin et caissier (les serveurs ne se connectent pas)
                if (u.Role != "admin" && u.Role != "caissier") continue;
                string role = (u.Role == "admin") ? I18n.T("Administrateur", "مدير") : I18n.T("Caissier", "أمين الصندوق");
                Button b = Ui.Btn(u.Name + Environment.NewLine + role, Ui.Panel2, Ui.Txt, 200, 56, 10f, false);
                if (u.Id == _selectedUserId) { b.BackColor = Ui.Gold; b.ForeColor = Ui.Ink; }
                string uid = u.Id;
                b.Click += delegate { _selectedUserId = uid; _err.Text = " "; RenderUserButtons(); _pin.Focus(); };
                _usersRow.Controls.Add(b);
            }
        }

        void DoLogin()
        {
            if (_selectedUserId.Length == 0) { _err.Text = I18n.T("Choisissez un profil.", "اختر ملفًا"); return; }
            User u = Store.UserById(_selectedUserId);
            if (u == null || u.Pin != _pin.Text.Trim())
            {
                _err.Text = I18n.T("Mot de passe incorrect.", "كلمة السر غير صحيحة");
                _pin.Text = "";
                return;
            }
            Store.Session = u;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
