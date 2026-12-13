import { useEffect, useMemo, useState } from "react";
import { shiftLabel, t } from "../lib/i18n";
import { useStore } from "../lib/store";
import type { PageKey } from "../lib/types";
import { currentShift } from "../lib/util";
import { Lieux, Paiements, Parametres, Produits, Serveurs } from "./Admin";
import { Caisse } from "./Caisse";
import { OrderPage } from "./Order";
import { Reports } from "./Reports";

const ADMIN_ONLY: PageKey[] = [
  "rapports",
  "produits",
  "paiements",
  "serveurs",
  "lieux",
  "parametres",
];

export function Shell() {
  const { data, session, page, setPage, setLang, logout, toast } = useStore();
  const lang = data.settings.lang;
  const [clock, setClock] = useState("");

  const isAdmin = session?.role === "admin";
  const safePage: PageKey = useMemo(() => {
    if (!session) return "caisse";
    if (session.role !== "admin" && ADMIN_ONLY.includes(page)) return "caisse";
    return page;
  }, [page, session]);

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

  useEffect(() => {
    if (!session) return;
    if (safePage !== page) setPage(safePage);
  }, [page, safePage, session, setPage]);

  if (!session) return null;

  const nav: { key: PageKey; label: string }[] = isAdmin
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
        <h1>{titles[safePage]}</h1>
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
            className={`nav-btn ${safePage === item.key ? "btn-active" : "btn-ghost"}`}
            onClick={() => {
              if (!isAdmin && ADMIN_ONLY.includes(item.key)) return;
              setPage(item.key);
            }}
          >
            {item.label}
          </button>
        ))}
        <div className="side-foot">
          <div>
            <p className="who">{session.name}</p>
            <p className="role">
              {isAdmin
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
        {safePage === "caisse" && <Caisse />}
        {safePage === "nouvelle" && <OrderPage />}
        {safePage === "rapports" && isAdmin ? <Reports /> : null}
        {safePage === "produits" && isAdmin ? <Produits /> : null}
        {safePage === "paiements" && isAdmin ? <Paiements /> : null}
        {safePage === "serveurs" && isAdmin ? <Serveurs /> : null}
        {safePage === "lieux" && isAdmin ? <Lieux /> : null}
        {safePage === "parametres" && isAdmin ? <Parametres /> : null}
      </main>

      {toast ? <div className="toast">{toast}</div> : null}
    </div>
  );
}
