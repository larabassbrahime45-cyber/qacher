// =====================================================================
//  ADALYA natif — Thème sombre/or + aides UI + pavé numérique tactile.
// =====================================================================
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Adalya
{
    public static class Ui
    {
        public static Color Bg = Color.FromArgb(17, 17, 17);
        public static Color Panel = Color.FromArgb(28, 28, 28);
        public static Color Panel2 = Color.FromArgb(36, 36, 36);
        public static Color Line = Color.FromArgb(64, 64, 64);
        public static Color Gold = Color.FromArgb(245, 197, 24);
        public static Color Txt = Color.FromArgb(242, 242, 242);
        public static Color Muted = Color.FromArgb(154, 154, 154);
        public static Color Green = Color.FromArgb(46, 204, 113);
        public static Color Red = Color.FromArgb(231, 76, 60);
        public static Color Blue = Color.FromArgb(52, 120, 190);
        public static Color Orange = Color.FromArgb(180, 120, 30);

        public const string FontName = "Tahoma";   // présent sur Win7, gère l'arabe

        public static Font F(float size, bool bold)
        {
            return new Font(FontName, size, bold ? FontStyle.Bold : FontStyle.Regular);
        }

        public static Button Btn(string text, Color bg, Color fg, int w, int h, float size, bool bold)
        {
            Button b = new Button();
            b.Text = text;
            b.BackColor = bg; b.ForeColor = fg;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Line;
            b.FlatAppearance.BorderSize = 1;
            b.Font = F(size, bold);
            b.Width = w; b.Height = h;
            b.UseVisualStyleBackColor = false;
            b.TabStop = false;
            return b;
        }

        public static Button Gold1(string text, int w, int h) { Button b = Btn(text, Gold, Color.Black, w, h, 11f, true); b.FlatAppearance.BorderColor = Gold; return b; }
        public static Button Ghost(string text, int w, int h) { return Btn(text, Panel2, Txt, w, h, 10.5f, false); }
        public static Button Danger(string text, int w, int h) { Button b = Btn(text, Red, Color.White, w, h, 10.5f, true); b.FlatAppearance.BorderColor = Red; return b; }
        public static Button Info(string text, int w, int h) { Button b = Btn(text, Blue, Color.White, w, h, 10.5f, true); b.FlatAppearance.BorderColor = Blue; return b; }
        public static Button Warn(string text, int w, int h) { Button b = Btn(text, Orange, Color.White, w, h, 10.5f, true); b.FlatAppearance.BorderColor = Orange; return b; }

        public static Label Lbl(string text, float size, bool bold, Color fg)
        {
            Label l = new Label();
            l.Text = text; l.Font = F(size, bold); l.ForeColor = fg; l.BackColor = Color.Transparent;
            l.AutoSize = true;
            return l;
        }

        public static TextBox Tb(string text, int w, float size)
        {
            TextBox t = new TextBox();
            t.Text = text; t.Width = w; t.Font = F(size, false);
            t.BackColor = Color.Black; t.ForeColor = Txt; t.BorderStyle = BorderStyle.FixedSingle;
            return t;
        }

        public static ComboBox Cb(int w, float size)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.Width = w; c.Font = F(size, false);
            c.BackColor = Panel2; c.ForeColor = Txt;
            c.FlatStyle = FlatStyle.Flat;
            return c;
        }

        public static void StyleGrid(DataGridView g)
        {
            g.BackgroundColor = Panel;
            g.BorderStyle = BorderStyle.None;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersDefaultCellStyle.BackColor = Panel2;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
            g.ColumnHeadersDefaultCellStyle.Font = F(9.5f, true);
            g.ColumnHeadersHeight = 34;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.DefaultCellStyle.BackColor = Panel;
            g.DefaultCellStyle.ForeColor = Txt;
            g.DefaultCellStyle.SelectionBackColor = Panel2;
            g.DefaultCellStyle.SelectionForeColor = Txt;
            g.DefaultCellStyle.Font = F(10.5f, false);
            g.RowTemplate.Height = 42;
            g.GridColor = Line;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.RowHeadersVisible = false;
            g.ReadOnly = true;
            g.MultiSelect = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        }

        // Lance le clavier visuel de Windows (pour champs texte, PC tactile)
        public static void OpenWindowsKeyboard()
        {
            try { System.Diagnostics.Process.Start("osk.exe"); }
            catch
            {
                try
                {
                    string p = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "osk.exe");
                    System.Diagnostics.Process.Start(p);
                }
                catch { }
            }
        }
    }

    // ---------------- Pavé numérique tactile ----------------
    public class NumPadDialog : Form
    {
        TextBox _display;
        bool _allowDot;

        public string Value { get { return _display.Text; } }

        public NumPadDialog(string title, string initial, bool allowDot)
        {
            _allowDot = allowDot;
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Ui.Panel;
            ClientSize = new Size(292, 428);
            RightToLeft = (I18n.Lang == "ar") ? RightToLeft.Yes : RightToLeft.No;

            _display = new TextBox();
            _display.ReadOnly = true;
            _display.Font = Ui.F(20f, true);
            _display.TextAlign = HorizontalAlignment.Center;
            _display.BackColor = Color.Black; _display.ForeColor = Ui.Gold;
            _display.BorderStyle = BorderStyle.FixedSingle;
            _display.SetBounds(16, 14, 260, 40);
            _display.Text = initial == null ? "" : initial;
            Controls.Add(_display);

            string[] keys = new string[] { "7", "8", "9", "4", "5", "6", "1", "2", "3" };
            int x0 = 16, y0 = 70, bw = 82, bh = 62, gap = 7;
            for (int i = 0; i < keys.Length; i++)
            {
                Button b = Ui.Btn(keys[i], Ui.Panel2, Ui.Txt, bw, bh, 16f, true);
                b.Left = x0 + (i % 3) * (bw + gap);
                b.Top = y0 + (i / 3) * (bh + gap);
                string k = keys[i];
                b.Click += delegate { Append(k); };
                Controls.Add(b);
            }
            Button bDot = Ui.Btn(allowDot ? "." : " ", Ui.Panel2, Ui.Txt, bw, bh, 16f, true);
            bDot.Left = x0; bDot.Top = y0 + 3 * (bh + gap);
            bDot.Enabled = allowDot;
            bDot.Click += delegate { Append("."); };
            Controls.Add(bDot);

            Button b0 = Ui.Btn("0", Ui.Panel2, Ui.Txt, bw, bh, 16f, true);
            b0.Left = x0 + (bw + gap); b0.Top = y0 + 3 * (bh + gap);
            b0.Click += delegate { Append("0"); };
            Controls.Add(b0);

            Button bBack = Ui.Btn("<", Ui.Panel2, Ui.Txt, bw, bh, 16f, true);
            bBack.Left = x0 + 2 * (bw + gap); bBack.Top = y0 + 3 * (bh + gap);
            bBack.Click += delegate { if (_display.Text.Length > 0) _display.Text = _display.Text.Substring(0, _display.Text.Length - 1); };
            Controls.Add(bBack);

            Button bCancel = Ui.Ghost(I18n.T("Annuler", "إلغاء"), 128, 52);
            bCancel.Left = 16; bCancel.Top = y0 + 4 * (bh + gap) + 6;
            bCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(bCancel);

            Button bOk = Ui.Gold1("OK", 128, 52);
            bOk.Left = 16 + 132; bOk.Top = y0 + 4 * (bh + gap) + 6;
            bOk.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            Controls.Add(bOk);
        }

        void Append(string k)
        {
            if (k == "." && (!_allowDot || _display.Text.IndexOf('.') >= 0)) return;
            if (_display.Text.Length >= 10) return;
            _display.Text = _display.Text + k;
        }

        // Renvoie null si annulé
        public static string Ask(IWin32Window owner, string title, string initial, bool allowDot)
        {
            using (NumPadDialog d = new NumPadDialog(title, initial, allowDot))
            {
                if (d.ShowDialog(owner) == DialogResult.OK) return d.Value;
                return null;
            }
        }
    }
}
