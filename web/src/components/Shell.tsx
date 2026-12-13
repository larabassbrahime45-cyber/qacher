import { useEffect, useState } from "react";
import { shiftLabel, t } from "../lib/i18n";
import { useStore } from "../lib/store";
import type { PageKey } from "../lib/types";
import { currentShift } from "../lib/util";
import { Lieux, Paiements, Parametres, Produits, Serveurs } from "./Admin";
import { Caisse } from "./Caisse";
import { OrderPage } from "./Order";
import { Reports } from "./Reports";

export function Shell() {
  const { data, session, page, setPage, setLang, logout, toast } = useStore();
  const lang = data.settings.lang;
  const [clock, setClock] = useState("");

  useEffect(() => {
    const tick = () => {
      const d = new Date();
      setClock(
        `${String(d.getDate()).padStart(2, "0")}/${String(d.getMonth() + 1).padStart(2, "0")} ${String(d.getHours()).padStart(2, "0")}:${String(d.getMinutes()).padStart(2, "0")}`,
      );
    };
    tick();
    const id = window.setInterval(tick, 1000);
    return () => window.clearInterval(id);
  }, []);

  if (!session) return null;

  const nav: { key: PageKey; label: string }[] =
    session.role === "admin"
      ? [
          { key: "caisse", label: t(lang, "Caisse", "الصندوق") },
          { key: "nouvelle", label: t(lang, "Nouvelle Commande", "طلب جديد") },
          { key: "rapports", label: t(lang, "Rapports", "التقارير") },
          { key: "produits", label: t(lang, "Produits", "المنتجات") },
          { key: "paiements", label: t(lang, "Paiements", "طرق الدفع") },
          { key: "serveurs", label: t(lang, "Employés", "العمّال") },
          { key: "lieux", label: t(lang, "Lieux & Prix", "الأماكن والأسعار") },
          { key: "parametres", label: t(lang, "Paramètres", "الإعدادات") },
        ]
      : [
          { key: "caisse", label: t(lang, "Caisse", "الصندوق") },
          { key: "nouvelle", label: t(lang, "Nouvelle Commande", "طلب جديد") },
        ];

  const titles: Record<PageKey, string> = {
    caisse: t(lang, "Caisse", "الصندوق"),
    nouvelle: t(lang, "Nouvelle Commande", "طلب جديد"),
    rapports: t(lang, "Rapports", "التقارير"),
    produits: t(lang, "Produits", "المنتجات"),
    paiements: t(lang, "Modes de Paiement", "طرق الدفع"),
    serveurs: t(lang, "Employés", "العمّال"),
    lieux: t(lang, "Lieux & Prix", "الأماكن والأسعار"),
    parametres: t(lang, "Paramètres", "الإعدادات"),
  };

  return (
    <div className="shell" dir={lang === "ar" ? "rtl" : "ltr"}>
      <header className="shell-head">
        <h1>{titles[page]}</h1>
        <div className="head-meta">
          <button
            type="button"
            className="btn-ghost"
            onClick={() => setLang(lang === "ar" ? "fr" : "ar")}
          >
            {lang === "ar" ? "Français" : "العربية"}
          </button>
          <span className="shift">{shiftLabel(lang, currentShift(data.settings))}</span>
          <span>{clock}</span>
        </div>
      </header>

      <aside className="shell-side">
        <p className="side-brand">ADALYA</p>
        <p className="side-sub">RESTAURANT-CAFÉ</p>
        {nav.map((item) => (
          <button
            key={item.key}
            type="button"
            className={`nav-btn ${page === item.key ? "btn-active" : "btn-ghost"}`}
            onClick={() => setPage(item.key)}
          >
            {item.label}
          </button>
        ))}
        <div className="side-foot">
          <div>
            <p className="who">{session.name}</p>
            <p className="role">
              {session.role === "admin"
                ? t(lang, "Administrateur", "مدير")
                : t(lang, "Caissier", "أمين الصندوق")}
            </p>
          </div>
          <button type="button" className="btn-ghost" onClick={logout}>
            {t(lang, "Déconnexion", "خروج")}
          </button>
        </div>
      </aside>

      <main className="shell-main">
        {page === "caisse" && <Caisse />}
        {page === "nouvelle" && <OrderPage />}
        {page === "rapports" && <Reports />}
        {page === "produits" && <Produits />}
        {page === "paiements" && <Paiements />}
        {page === "serveurs" && <Serveurs />}
        {page === "lieux" && <Lieux />}
        {page === "parametres" && <Parametres />}
      </main>

      {toast ? <div className="toast">{toast}</div> : null}
    </div>
  );
}
