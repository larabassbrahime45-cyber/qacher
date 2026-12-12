// =====================================================================
//  ADALYA natif — Point d'entrée.
//  Application 100% native Windows (WinForms), aucun navigateur.
// =====================================================================
using System;
using System.Threading;
using System.Windows.Forms;

namespace Adalya
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // Instance unique
            bool created;
            Mutex mx = new Mutex(true, "AdalyaNatifPOS", out created);
            if (!created) return;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try { Store.Init(); }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur de démarrage : " + ex.Message, "Adalya",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            while (true)
            {
                using (LoginForm lf = new LoginForm())
                {
                    if (lf.ShowDialog() != DialogResult.OK) break;   // X = quitter
                }
                bool logout = false;
                using (MainForm mf = new MainForm())
                {
                    mf.ShowDialog();
                    logout = mf.LogoutRequested;
                }
                Store.Session = null;
                if (!logout) break;   // fermeture fenêtre = quitter
            }

            GC.KeepAlive(mx);
        }
    }
}
