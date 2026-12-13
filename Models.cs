// =====================================================================
//  ADALYA natif — Modèles + persistance (fichiers JSON) + règles métier.
//  Les noms de champs JSON sont IDENTIQUES à la version web :
//  une "Sauvegarde complète" de l'ancienne app se restaure ici tel quel.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;

namespace Adalya
{
    // ---------------- Modèles ----------------
    public class User
    {
        public string Id = "";
        public string Name = "";
        public string Role = "serveur";     // admin | serveur
        public string Pin = "";
        public string Shift = "";           // matin | soir | ""
        public List<string> LocationIds = new List<string>();
    }

    public class Category { public string Id = ""; public string Name = ""; }

    public class Product
    {
        public string Id = "";
        public string Code = "";
        public string Name = "";
        public double Price = 0;
        public string CatId = "";
        public bool Active = true;
        public string Avail = "all";        // all | matin | soir
    }

    public class Payment { public string Id = ""; public string Name = ""; public bool Active = true; }

    public class Location
    {
        public string Id = "";
        public string Name = "";
        /// <summary>Prix par produit (id → prix) définis par le propriétaire pour ce lieu.</summary>
        public Dictionary<string, double> Prices = new Dictionary<string, double>();
    }

    public class OrderItem
    {
        public string ProductId = "";
        public string Name = "";
        public double Price = 0;
        public int Qty = 1;
    }

    public class Order
    {
        public string Id = "";
        public string DateIso = "";         // UTC ISO
        public string LocationId = "";
        public string LocationName = "";
        public int Table = -1;              // -1 = sans table
        public string ServerId = "";
        public string ServerName = "";
        public string Shift = "";
        public List<OrderItem> Items = new List<OrderItem>();
        public double Total = 0;
        public string PaymentId = "";
        public string PaymentName = "";
        public string Status = "open";      // open | paid | cancelled
        public string PaidAt = "";
        public string CancelledAt = "";
        public string CancelledBy = "";
    }

    public class Settings
    {
        public string Restaurant = "Adalya";
        public string Currency = "MRU";
        public string ShiftMatin = "07:00";
        public string ShiftSoir = "16:00";
        public string ShiftEnd = "01:00";
        public string PrinterName = "";
        public string Lang = "fr";
        public int CopiesBon = 1;    // nb de tickets imprimés pour le bon de commande (1 ou 2)
        public int CopiesRecu = 1;   // nb de tickets imprimés pour le reçu (1 ou 2)

        // E-mail / SMTP — envoi des rapports (manuel + auto à la clôture)
        public bool EmailEnabled = false;
        public bool EmailAutoClose = true;   // envoyer automatiquement à la clôture du jour
        public string EmailTo = "larabass.brahime.zawi@gmail.com";
        public string EmailFrom = "larabass.brahime.zawi@gmail.com";
        public string SmtpHost = "smtp.gmail.com";
        public int SmtpPort = 587;
        public bool SmtpSsl = true;
        public string SmtpUser = "larabass.brahime.zawi@gmail.com";
        public string SmtpPass = "";
    }

    // ---------------- Traduction ----------------
    public static class I18n
    {
        public static string Lang = "fr";
        public static string T(string fr, string ar)
        {
            if (Lang == "ar" && !string.IsNullOrEmpty(ar)) return ar;
            return fr;
        }
    }

    // ---------------- Utilitaires ----------------
    public static class Util
    {
        static Random _rnd = new Random();

        public static string NewId()
        {
            long ms = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
            return ms.ToString("x", CultureInfo.InvariantCulture) + _rnd.Next(100000, 999999).ToString(CultureInfo.InvariantCulture);
        }

        public static string NowIso()
        {
            return DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
        }

        public static DateTime ParseIsoLocal(string iso)
        {
            if (string.IsNullOrEmpty(iso)) return DateTime.Now;
            try
            {
                DateTime dt = DateTime.Parse(iso, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
                return dt.ToLocalTime();
            }
            catch { return DateTime.Now; }
        }

        public static double HM(string s, double def)
        {
            try
            {
                if (string.IsNullOrEmpty(s)) return def;
                string[] p = s.Split(':');
                int h = 0, m = 0;
                int.TryParse(p[0], out h);
                if (p.Length > 1) int.TryParse(p[1], out m);
                return h + m / 60.0;
            }
            catch { return def; }
        }

        // Journée commerciale : on retire shiftEnd (ex 01:00) avant de prendre la date.
        public static DateTime BusinessDate(DateTime local)
        {
            double off = HM(Store.Cfg.ShiftEnd, 1.0);
            return local.AddHours(-off);
        }

        public static string DayKeyOf(string iso) { return BusinessDate(ParseIsoLocal(iso)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        public static string MonthKeyOf(string iso) { return BusinessDate(ParseIsoLocal(iso)).ToString("yyyy-MM", CultureInfo.InvariantCulture); }
        public static string TodayKey() { return BusinessDate(DateTime.Now).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        public static string ThisMonthKey() { return BusinessDate(DateTime.Now).ToString("yyyy-MM", CultureInfo.InvariantCulture); }

        public static string CurrentShift()
        {
            double h = DateTime.Now.Hour + DateTime.Now.Minute / 60.0;
            double m = HM(Store.Cfg.ShiftMatin, 7.0);
            double s = HM(Store.Cfg.ShiftSoir, 16.0);
            if (h >= m && h < s) return "matin";
            return "soir";
        }

        public static string ShiftLabel(string sh)
        {
            if (sh == "matin") return I18n.T("Service Matin (7h-16h)", "دوام صباحي (7-16)");
            return I18n.T("Service Soir (16h-1h)", "دوام مسائي (16-1)");
        }

        // Montant : séparateur de milliers = espace normale (pas d'espace spéciale)
        public static string Num(double n)
        {
            double r = Math.Round(n * 100.0) / 100.0;
            string s;
            if (r == Math.Floor(r)) s = ((long)r).ToString("#,0", CultureInfo.InvariantCulture);
            else s = r.ToString("#,0.00", CultureInfo.InvariantCulture);
            return s.Replace(",", " ");
        }
        public static string Money(double n) { return Num(n) + " " + Store.Cfg.Currency; }

        public static string FmtDateTime(string iso)
        {
            DateTime d = ParseIsoLocal(iso);
            return d.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        }
        public static string FmtTime(string iso)
        {
            return ParseIsoLocal(iso).ToString("HH:mm", CultureInfo.InvariantCulture);
        }

        public static double ParsePrice(string s)
        {
            if (s == null) return -1;
            s = s.Trim().Replace(" ", "").Replace(" ", "").Replace(" ", "").Replace(",", ".");
            double d;
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return -1;
            if (d < 0) return -1;
            return d;
        }
    }

    // ---------------- Persistance ----------------
    public static class Store
    {
        public static string DataDir = "";
        public static List<User> Users = new List<User>();
        public static List<Category> Categories = new List<Category>();
        public static List<Product> Products = new List<Product>();
        public static List<Payment> Payments = new List<Payment>();
        public static List<Location> Locations = new List<Location>();
        public static List<Order> Orders = new List<Order>();
        public static Settings Cfg = new Settings();
        public static User Session = null;

        public static void Init()
        {
            // dossier "data" à côté de l'exe (ex. C:\Adalya2\data) — séparé de l'ancienne app.
            // Fallback : %AppData%\AdalyaNatif2 (pas AdalyaNatif, pour ne pas mélanger les données).
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string local = Path.Combine(exeDir, "data");
            try
            {
                if (!Directory.Exists(local)) Directory.CreateDirectory(local);
                string probe = Path.Combine(local, "_probe.tmp");
                File.WriteAllText(probe, "x");
                File.Delete(probe);
                DataDir = local;
            }
            catch
            {
                string app = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AdalyaNatif2");
                if (!Directory.Exists(app)) Directory.CreateDirectory(app);
                DataDir = app;
            }
            Load();
            if (Users.Count == 0) Seed();
            Migrate();
            I18n.Lang = (Cfg.Lang == "ar") ? "ar" : "fr";
        }

        // Migration : le principe de connexion = admin + caissier UNIQUEMENT.
        // Les serveurs deviennent de simples fiches (lieu + service), sans connexion.
        static void Migrate()
        {
            bool hasCaissier = Users.Any(delegate(User u) { return u.Role == "caissier"; });
            if (!hasCaissier)
            {
                User c = new User();
                c.Id = Util.NewId();
                c.Name = "Caissier";
                c.Role = "caissier";
                c.Pin = "1111";
                // éviter un PIN identique à un compte de connexion existant
                while (Users.Any(delegate(User u) { return (u.Role == "admin" || u.Role == "caissier") && u.Pin == c.Pin; }))
                    c.Pin = c.Pin + "1";
                Users.Add(c);
                Save();
            }
        }

        static string FileOf(string name) { return Path.Combine(DataDir, name + ".json"); }

        static string ReadFile(string name)
        {
            try
            {
                string f = FileOf(name);
                if (!File.Exists(f)) return null;
                return File.ReadAllText(f, Encoding.UTF8);
            }
            catch { return null; }
        }

        static void WriteFile(string name, object data)
        {
            string tmp = FileOf(name) + ".tmp";
            string dst = FileOf(name);
            File.WriteAllText(tmp, MiniJson.Write(data), Encoding.UTF8);
            if (File.Exists(dst)) File.Delete(dst);
            File.Move(tmp, dst);
        }

        // ---------- helpers dictionnaire ----------
        public static string GS(Dictionary<string, object> d, string k, string def)
        {
            object v; if (d != null && d.TryGetValue(k, out v) && v != null) return v.ToString(); return def;
        }
        public static double GD(Dictionary<string, object> d, string k, double def)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null)
            {
                if (v is double) return (double)v;
                double r; if (double.TryParse(v.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out r)) return r;
            }
            return def;
        }
        public static int GInt(Dictionary<string, object> d, string k, int def)
        {
            double r = GD(d, k, double.NaN);
            if (double.IsNaN(r)) return def;
            return (int)Math.Round(r);
        }
        public static bool GB(Dictionary<string, object> d, string k, bool def)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null)
            {
                if (v is bool) return (bool)v;
                string s = v.ToString().ToLowerInvariant();
                if (s == "true" || s == "1") return true;
                if (s == "false" || s == "0") return false;
            }
            return def;
        }
        public static List<object> GL(Dictionary<string, object> d, string k)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v is List<object>) return (List<object>)v;
            return new List<object>();
        }

        // ---------- chargement ----------
        public static void Load()
        {
            Users = LoadUsers(ParseArr(ReadFile("users")));
            Categories = LoadCategories(ParseArr(ReadFile("categories")));
            Products = LoadProducts(ParseArr(ReadFile("products")));
            Payments = LoadPayments(ParseArr(ReadFile("payments")));
            Locations = LoadLocations(ParseArr(ReadFile("locations")));
            Orders = LoadOrders(ParseArr(ReadFile("orders")));
            Cfg = LoadSettings(ParseObj(ReadFile("settings")));
        }

        static List<object> ParseArr(string json)
        {
            if (json == null) return new List<object>();
            try { object o = MiniJson.Parse(json); if (o is List<object>) return (List<object>)o; } catch { }
            return new List<object>();
        }
        static Dictionary<string, object> ParseObj(string json)
        {
            if (json == null) return null;
            try { object o = MiniJson.Parse(json); if (o is Dictionary<string, object>) return (Dictionary<string, object>)o; } catch { }
            return null;
        }

        public static List<User> LoadUsers(List<object> arr)
        {
            List<User> list = new List<User>();
            foreach (object it in arr)
            {
                Dictionary<string, object> d = it as Dictionary<string, object>; if (d == null) continue;
                User u = new User();
                u.Id = GS(d, "id", Util.NewId());
                u.Name = GS(d, "name", "");
                u.Role = GS(d, "role", "serveur");
                u.Pin = GS(d, "pin", "");
                u.Shift = GS(d, "shift", "");
                foreach (object lo in GL(d, "locationIds")) if (lo != null) u.LocationIds.Add(lo.ToString());
                list.Add(u);
            }
            return list;
        }

        public static List<Category> LoadCategories(List<object> arr)
        {
            List<Category> list = new List<Category>();
            foreach (object it in arr)
            {
                Dictionary<string, object> d = it as Dictionary<string, object>; if (d == null) continue;
                Category c = new Category();
                c.Id = GS(d, "id", Util.NewId());
                c.Name = GS(d, "name", "");
                list.Add(c);
            }
            return list;
        }

        public static List<Product> LoadProducts(List<object> arr)
        {
            List<Product> list = new List<Product>();
            foreach (object it in arr)
            {
                Dictionary<string, object> d = it as Dictionary<string, object>; if (d == null) continue;
                Product p = new Product();
                p.Id = GS(d, "id", Util.NewId());
                p.Code = GS(d, "code", "");
                p.Name = GS(d, "name", "");
                p.Price = GD(d, "price", 0);
                p.CatId = GS(d, "catId", "");
                p.Active = GB(d, "active", true);
                string av = GS(d, "avail", "all");
                p.Avail = (av == "matin" || av == "soir") ? av : "all";
                list.Add(p);
            }
            return list;
        }

        public static List<Payment> LoadPayments(List<object> arr)
        {
            List<Payment> list = new List<Payment>();
            foreach (object it in arr)
            {
                Dictionary<string, object> d = it as Dictionary<string, object>; if (d == null) continue;
                Payment p = new Payment();
                p.Id = GS(d, "id", Util.NewId());
                p.Name = GS(d, "name", "");
                p.Active = GB(d, "active", true);
                list.Add(p);
            }
            return list;
        }

        public static List<Location> LoadLocations(List<object> arr)
        {
            List<Location> list = new List<Location>();
            foreach (object it in arr)
            {
                Dictionary<string, object> d = it as Dictionary<string, object>; if (d == null) continue;
                Location l = new Location();
                l.Id = GS(d, "id", Util.NewId());
                l.Name = GS(d, "name", "");
                l.Prices = new Dictionary<string, double>();
                object pv;
                if (d.TryGetValue("prices", out pv) && pv is Dictionary<string, object>)
                {
                    foreach (KeyValuePair<string, object> kv in (Dictionary<string, object>)pv)
                    {
                        if (kv.Key == null) continue;
                        double pr = 0;
                        if (kv.Value is double) pr = (double)kv.Value;
                        else if (kv.Value != null)
                            double.TryParse(kv.Value.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out pr);
                        if (pr >= 0) l.Prices[kv.Key] = pr;
                    }
                }
                list.Add(l);
            }
            return list;
        }

        public static List<Order> LoadOrders(List<object> arr)
        {
            List<Order> list = new List<Order>();
            foreach (object it in arr)
            {
                Dictionary<string, object> d = it as Dictionary<string, object>; if (d == null) continue;
                Order o = new Order();
                o.Id = GS(d, "id", Util.NewId());
                o.DateIso = GS(d, "dateISO", Util.NowIso());
                o.LocationId = GS(d, "locationId", "");
                o.LocationName = GS(d, "locationName", "");
                o.Table = GInt(d, "table", -1);
                o.ServerId = GS(d, "serverId", "");
                o.ServerName = GS(d, "serverName", "");
                o.Shift = GS(d, "shift", "");
                o.Total = GD(d, "total", 0);
                o.PaymentId = GS(d, "paymentId", "");
                o.PaymentName = GS(d, "paymentName", "");
                o.Status = GS(d, "status", "open");
                if (o.Status != "open" && o.Status != "paid" && o.Status != "cancelled") o.Status = "open";
                o.PaidAt = GS(d, "paidAt", "");
                o.CancelledAt = GS(d, "cancelledAt", "");
                o.CancelledBy = GS(d, "cancelledBy", "");
                foreach (object io in GL(d, "items"))
                {
                    Dictionary<string, object> di = io as Dictionary<string, object>; if (di == null) continue;
                    OrderItem oi = new OrderItem();
                    oi.ProductId = GS(di, "productId", "");
                    oi.Name = GS(di, "name", "");
                    oi.Price = GD(di, "price", 0);
                    oi.Qty = GInt(di, "qty", 1);
                    o.Items.Add(oi);
                }
                list.Add(o);
            }
            return list;
        }

        public static Settings LoadSettings(Dictionary<string, object> d)
        {
            Settings s = new Settings();
            if (d != null)
            {
                s.Restaurant = GS(d, "restaurant", "Adalya");
                s.Currency = GS(d, "currency", "MRU");
                s.ShiftMatin = GS(d, "shiftMatin", "07:00");
                s.ShiftSoir = GS(d, "shiftSoir", "16:00");
                s.ShiftEnd = GS(d, "shiftEnd", "01:00");
                s.PrinterName = GS(d, "printerName", "");
                s.Lang = GS(d, "lang", "fr");
                s.CopiesBon = GInt(d, "copiesBon", 1);
                s.CopiesRecu = GInt(d, "copiesRecu", 1);
                if (s.CopiesBon < 1) s.CopiesBon = 1; if (s.CopiesBon > 2) s.CopiesBon = 2;
                if (s.CopiesRecu < 1) s.CopiesRecu = 1; if (s.CopiesRecu > 2) s.CopiesRecu = 2;
                s.EmailEnabled = GB(d, "emailEnabled", false);
                s.EmailAutoClose = GB(d, "emailAutoClose", true);
                s.EmailTo = GS(d, "emailTo", "larabass.brahime.zawi@gmail.com");
                s.EmailFrom = GS(d, "emailFrom", "larabass.brahime.zawi@gmail.com");
                s.SmtpHost = GS(d, "smtpHost", "smtp.gmail.com");
                s.SmtpPort = GInt(d, "smtpPort", 587);
                s.SmtpSsl = GB(d, "smtpSsl", true);
                s.SmtpUser = GS(d, "smtpUser", "larabass.brahime.zawi@gmail.com");
                s.SmtpPass = GS(d, "smtpPass", "");
            }
            return s;
        }

        // ---------- conversion en dictionnaires (mêmes clés que la version web) ----------
        public static Dictionary<string, object> D(User u)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["id"] = u.Id; d["name"] = u.Name; d["role"] = u.Role; d["pin"] = u.Pin; d["shift"] = u.Shift;
            List<object> ls = new List<object>(); foreach (string x in u.LocationIds) ls.Add(x);
            d["locationIds"] = ls;
            return d;
        }
        public static Dictionary<string, object> D(Category c)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["id"] = c.Id; d["name"] = c.Name; return d;
        }
        public static Dictionary<string, object> D(Product p)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["id"] = p.Id; d["code"] = p.Code; d["name"] = p.Name; d["price"] = p.Price;
            d["catId"] = p.CatId; d["active"] = p.Active; d["avail"] = p.Avail; return d;
        }
        public static Dictionary<string, object> D(Payment p)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["id"] = p.Id; d["name"] = p.Name; d["active"] = p.Active; return d;
        }
        public static Dictionary<string, object> D(Location l)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["id"] = l.Id; d["name"] = l.Name;
            Dictionary<string, object> prices = new Dictionary<string, object>();
            if (l.Prices != null)
                foreach (KeyValuePair<string, double> kv in l.Prices) prices[kv.Key] = kv.Value;
            d["prices"] = prices;
            return d;
        }
        public static Dictionary<string, object> D(Order o)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["id"] = o.Id; d["dateISO"] = o.DateIso;
            d["locationId"] = o.LocationId; d["locationName"] = o.LocationName;
            if (o.Table >= 0) d["table"] = o.Table; else d["table"] = null;
            d["serverId"] = o.ServerId; d["serverName"] = o.ServerName; d["shift"] = o.Shift;
            List<object> items = new List<object>();
            foreach (OrderItem i in o.Items)
            {
                Dictionary<string, object> di = new Dictionary<string, object>();
                di["productId"] = i.ProductId; di["name"] = i.Name; di["price"] = i.Price; di["qty"] = i.Qty;
                items.Add(di);
            }
            d["items"] = items;
            d["total"] = o.Total;
            d["paymentId"] = o.PaymentId; d["paymentName"] = o.PaymentName;
            d["status"] = o.Status;
            d["paidAt"] = string.IsNullOrEmpty(o.PaidAt) ? null : (object)o.PaidAt;
            if (!string.IsNullOrEmpty(o.CancelledAt)) d["cancelledAt"] = o.CancelledAt;
            if (!string.IsNullOrEmpty(o.CancelledBy)) d["cancelledBy"] = o.CancelledBy;
            return d;
        }
        public static Dictionary<string, object> D(Settings s)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["restaurant"] = s.Restaurant; d["currency"] = s.Currency;
            d["shiftMatin"] = s.ShiftMatin; d["shiftSoir"] = s.ShiftSoir; d["shiftEnd"] = s.ShiftEnd;
            d["printerName"] = s.PrinterName; d["lang"] = s.Lang;
            d["copiesBon"] = s.CopiesBon; d["copiesRecu"] = s.CopiesRecu;
            d["emailEnabled"] = s.EmailEnabled;
            d["emailAutoClose"] = s.EmailAutoClose;
            d["emailTo"] = s.EmailTo;
            d["emailFrom"] = s.EmailFrom;
            d["smtpHost"] = s.SmtpHost;
            d["smtpPort"] = s.SmtpPort;
            d["smtpSsl"] = s.SmtpSsl;
            d["smtpUser"] = s.SmtpUser;
            d["smtpPass"] = s.SmtpPass;
            return d;
        }

        static List<object> Arr<T>(List<T> src, Func<T, Dictionary<string, object>> f)
        {
            List<object> a = new List<object>();
            foreach (T x in src) a.Add(f(x));
            return a;
        }

        public static bool Save()
        {
            try
            {
                WriteFile("users", Arr(Users, delegate(User x) { return D(x); }));
                WriteFile("categories", Arr(Categories, delegate(Category x) { return D(x); }));
                WriteFile("products", Arr(Products, delegate(Product x) { return D(x); }));
                WriteFile("payments", Arr(Payments, delegate(Payment x) { return D(x); }));
                WriteFile("locations", Arr(Locations, delegate(Location x) { return D(x); }));
                WriteFile("orders", Arr(Orders, delegate(Order x) { return D(x); }));
                WriteFile("settings", D(Cfg));
                return true;
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(
                    I18n.T("ERREUR de sauvegarde des données :", "خطأ في حفظ البيانات:") + "\n" + ex.Message,
                    "Adalya", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Error);
                return false;
            }
        }

        // ---------- première ouverture ----------
        public static void Seed()
        {
            Categories = new List<Category>();
            Products = new List<Product>();
            string[][] cats = new string[][] {
                new string[]{"c1","Cafés Chauds"}, new string[]{"c2","Boissons Froides"},
                new string[]{"c3","Jus Frais & Milkshakes"}, new string[]{"c4","Petit-Déjeuner"},
                new string[]{"c5","Sandwichs · Tacos · Pizza"}, new string[]{"c6","Les Poulets"},
                new string[]{"c7","Desserts"}, new string[]{"c8","Narguilé · Chicha"}
            };
            foreach (string[] c in cats) { Category cc = new Category(); cc.Id = c[0]; cc.Name = c[1]; Categories.Add(cc); }

            object[][] prods = new object[][] {
                new object[]{"101","Espresso",60.0,"c1"}, new object[]{"102","Nos-Nos",60.0,"c1"},
                new object[]{"103","Café au Lait",60.0,"c1"}, new object[]{"104","Cappuccino",70.0,"c1"},
                new object[]{"105","Séparé",60.0,"c1"}, new object[]{"106","Lipton au Lait",60.0,"c1"},
                new object[]{"107","Lipton Citron",60.0,"c1"}, new object[]{"108","Thé",60.0,"c1"},
                new object[]{"201","Eau Minérale",20.0,"c2"}, new object[]{"202","Coca-Cola",50.0,"c2"},
                new object[]{"203","Sprite",50.0,"c2"}, new object[]{"204","Hawai",50.0,"c2"},
                new object[]{"205","Double Seven",50.0,"c2"}, new object[]{"206","Zrik",50.0,"c2"},
                new object[]{"301","Jus d'Avocat",150.0,"c3"}, new object[]{"302","Jus d'Orange",150.0,"c3"},
                new object[]{"303","Cocktail de Fruits",150.0,"c3"}, new object[]{"304","Mojito",150.0,"c3"},
                new object[]{"305","Milkshake Fraise",150.0,"c3"}, new object[]{"306","Milkshake Banane",150.0,"c3"},
                new object[]{"307","Milkshake Chocolat",150.0,"c3"}, new object[]{"308","Milkshake Mangue",150.0,"c3"},
                new object[]{"401","Petit-Déjeuner Classique",160.0,"c4"}, new object[]{"402","Petit-Déjeuner Adalya",260.0,"c4"},
                new object[]{"501","Sandwich Poulet",120.0,"c5"}, new object[]{"502","Sandwich Viande",120.0,"c5"},
                new object[]{"503","Sandwich Poulet Spécial",150.0,"c5"}, new object[]{"504","Sandwich Viande Spécial",150.0,"c5"},
                new object[]{"505","Tacos Poulet",150.0,"c5"}, new object[]{"506","Tacos Viande",150.0,"c5"},
                new object[]{"507","Pizza Poulet",200.0,"c5"}, new object[]{"508","Pizza Viande",200.0,"c5"},
                new object[]{"509","Pizza Margarita",150.0,"c5"},
                new object[]{"601","1/4 Poulet",150.0,"c6"}, new object[]{"602","1/2 Poulet",250.0,"c6"},
                new object[]{"603","Poulet Entier",500.0,"c6"},
                new object[]{"701","Crêpe Nutella",50.0,"c7"}, new object[]{"702","Crêpe Banane",100.0,"c7"},
                new object[]{"801","Chicha Pomme",100.0,"c8"}, new object[]{"802","Chicha Mangue",100.0,"c8"},
                new object[]{"803","Chicha Miamor",100.0,"c8"}, new object[]{"804","Chicha Ma Love",100.0,"c8"},
                new object[]{"805","Chicha Hawai",100.0,"c8"}, new object[]{"806","Chicha Cheikh Moni",100.0,"c8"},
                new object[]{"807","Chicha Lady Clair",100.0,"c8"}, new object[]{"808","Chicha Max (menthe)",100.0,"c8"},
                new object[]{"809","Chicha Mix Pomme-Menthe",100.0,"c8"}, new object[]{"810","Chicha Double Melon",100.0,"c8"}
            };
            foreach (object[] p in prods)
            {
                Product pp = new Product();
                pp.Id = "p" + (string)p[0]; pp.Code = (string)p[0]; pp.Name = (string)p[1];
                pp.Price = (double)p[2]; pp.CatId = (string)p[3];
                Products.Add(pp);
            }

            Payments = new List<Payment>();
            string[] pays = new string[] { "Espèces", "Bankily", "Masrvi", "Sedad" };
            foreach (string pn in pays) { Payment pm = new Payment(); pm.Id = Util.NewId(); pm.Name = pn; Payments.Add(pm); }

            Locations = new List<Location>();
            Location l1 = new Location(); l1.Id = Util.NewId(); l1.Name = "VIP"; Locations.Add(l1);
            Location l2 = new Location(); l2.Id = Util.NewId(); l2.Name = "Terrasse"; Locations.Add(l2);
            Location l3 = new Location(); l3.Id = Util.NewId(); l3.Name = "Intérieur"; Locations.Add(l3);

            Users = new List<User>();
            // Connexion : deux comptes seulement (admin + caissier)
            User admin = new User(); admin.Id = Util.NewId(); admin.Name = "admin"; admin.Role = "admin"; admin.Pin = "1234"; Users.Add(admin);
            User caiss = new User(); caiss.Id = Util.NewId(); caiss.Name = "Caissier"; caiss.Role = "caissier"; caiss.Pin = "1111"; Users.Add(caiss);
            // Serveurs : simples fiches (pas de connexion) — lieu(x) + service
            User s1 = new User(); s1.Id = Util.NewId(); s1.Name = "Serveur Matin"; s1.Role = "serveur"; s1.Shift = "matin";
            s1.LocationIds.Add(l1.Id); s1.LocationIds.Add(l2.Id); Users.Add(s1);
            User s2 = new User(); s2.Id = Util.NewId(); s2.Name = "Serveur Soir"; s2.Role = "serveur"; s2.Shift = "soir";
            s2.LocationIds.Add(l2.Id); s2.LocationIds.Add(l3.Id); Users.Add(s2);

            Orders = new List<Order>();
            Cfg = new Settings();
            Save();
        }

        // ---------- sauvegarde / restauration (format identique au web) ----------
        public static string BackupJson()
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["_app"] = "adalya"; d["_date"] = Util.NowIso(); d["_lang"] = I18n.Lang;
            d["categories"] = Arr(Categories, delegate(Category x) { return D(x); });
            d["products"] = Arr(Products, delegate(Product x) { return D(x); });
            d["payments"] = Arr(Payments, delegate(Payment x) { return D(x); });
            d["locations"] = Arr(Locations, delegate(Location x) { return D(x); });
            d["users"] = Arr(Users, delegate(User x) { return D(x); });
            d["orders"] = Arr(Orders, delegate(Order x) { return D(x); });
            d["settings"] = D(Cfg);
            return MiniJson.Write(d);
        }

        public static bool RestoreJson(string json, out string error)
        {
            error = "";
            try
            {
                object o = MiniJson.Parse(json);
                Dictionary<string, object> d = o as Dictionary<string, object>;
                if (d == null || GS(d, "_app", "") != "adalya") { error = I18n.T("Fichier non reconnu", "ملف غير معروف"); return false; }
                object v;
                if (d.TryGetValue("users", out v) && v is List<object>) Users = LoadUsers((List<object>)v);
                if (d.TryGetValue("categories", out v) && v is List<object>) Categories = LoadCategories((List<object>)v);
                if (d.TryGetValue("products", out v) && v is List<object>) Products = LoadProducts((List<object>)v);
                if (d.TryGetValue("payments", out v) && v is List<object>) Payments = LoadPayments((List<object>)v);
                if (d.TryGetValue("locations", out v) && v is List<object>) Locations = LoadLocations((List<object>)v);
                if (d.TryGetValue("orders", out v) && v is List<object>) Orders = LoadOrders((List<object>)v);
                if (d.TryGetValue("settings", out v) && v is Dictionary<string, object>) Cfg = LoadSettings((Dictionary<string, object>)v);
                string lg = GS(d, "_lang", "");
                if (lg == "ar" || lg == "fr") { I18n.Lang = lg; Cfg.Lang = lg; }
                Save();
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        // ---------- export / import XML du menu ----------
        public static string MenuXml()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n");
            sb.Append("<menu name=\"").Append(Xml(Cfg.Restaurant)).Append("\" currency=\"").Append(Xml(Cfg.Currency)).Append("\">\r\n");
            int ci = 0;
            foreach (Category c in Categories)
            {
                ci++;
                sb.Append("  <category id=\"").Append(ci).Append("\" name=\"").Append(Xml(c.Name)).Append("\">\r\n");
                foreach (Product p in Products)
                {
                    if (p.CatId != c.Id) continue;
                    sb.Append("    <product id=\"").Append(Xml(p.Code)).Append("\" name=\"").Append(Xml(p.Name))
                      .Append("\" price=\"").Append(p.Price.ToString(CultureInfo.InvariantCulture))
                      .Append("\" avail=\"").Append(p.Avail)
                      .Append("\" active=\"").Append(p.Active ? "1" : "0").Append("\"/>\r\n");
                }
                sb.Append("  </category>\r\n");
            }
            sb.Append("</menu>\r\n");
            return sb.ToString();
        }

        static string Xml(string s)
        {
            if (s == null) return "";
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        public static bool ImportMenuXml(string xml, out int count, out List<string> badPrices, out string error)
        {
            count = 0; badPrices = new List<string>(); error = "";
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlNodeList catNodes = doc.GetElementsByTagName("category");
                if (catNodes.Count == 0) { error = I18n.T("Aucune catégorie trouvée", "لا توجد فئات"); return false; }
                List<Category> cats = new List<Category>();
                List<Product> prods = new List<Product>();
                int i = 0;
                foreach (XmlNode cn in catNodes)
                {
                    i++;
                    Category c = new Category();
                    c.Id = "c" + Util.NewId() + i.ToString(CultureInfo.InvariantCulture);
                    c.Name = AttrOf(cn, "name", "Catégorie " + i);
                    cats.Add(c);
                    foreach (XmlNode pn in cn.ChildNodes)
                    {
                        if (pn.Name != "product") continue;
                        Product p = new Product();
                        p.Id = "p" + Util.NewId();
                        p.Code = AttrOf(pn, "id", "");
                        p.Name = AttrOf(pn, "name", "Produit");
                        double pr = Util.ParsePrice(AttrOf(pn, "price", ""));
                        if (pr < 0) { pr = 0; badPrices.Add(p.Name); }
                        p.Price = pr;
                        p.CatId = c.Id;
                        string av = AttrOf(pn, "avail", "all");
                        p.Avail = (av == "matin" || av == "soir") ? av : "all";
                        p.Active = AttrOf(pn, "active", "1") != "0";
                        prods.Add(p);
                    }
                }
                Categories = cats; Products = prods; count = prods.Count;
                Save();
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        static string AttrOf(XmlNode n, string name, string def)
        {
            if (n == null || n.Attributes == null) return def;
            XmlAttribute a = n.Attributes[name];
            if (a == null || a.Value == null || a.Value.Length == 0) return def;
            return a.Value;
        }

        // ---------- accès pratiques ----------
        public static Product ProductById(string id) { return Products.FirstOrDefault(delegate(Product p) { return p.Id == id; }); }
        public static Location LocationById(string id) { return Locations.FirstOrDefault(delegate(Location l) { return l.Id == id; }); }

        public static double PriceAt(Product p, string locationId)
        {
            if (p == null) return 0;
            Location loc = LocationById(locationId);
            if (loc != null && loc.Prices != null && loc.Prices.ContainsKey(p.Id))
                return loc.Prices[p.Id];
            return p.Price;
        }
        public static Payment PaymentById(string id) { return Payments.FirstOrDefault(delegate(Payment p) { return p.Id == id; }); }
        public static Order OrderById(string id) { return Orders.FirstOrDefault(delegate(Order o) { return o.Id == id; }); }
        public static User UserById(string id) { return Users.FirstOrDefault(delegate(User u) { return u.Id == id; }); }

        public static string DefaultPaymentId()
        {
            foreach (Payment p in Payments)
                if (p.Active && p.Name.Trim().ToLowerInvariant().StartsWith("esp")) return p.Id;
            foreach (Payment p in Payments) if (p.Active) return p.Id;
            return "";
        }
    }
}
