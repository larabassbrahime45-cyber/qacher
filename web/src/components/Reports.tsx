import { useMemo, useState } from "react";
import { t } from "../lib/i18n";
import { useStore } from "../lib/store";
import { dayKeyOf, money, monthKeyOf, todayKey, thisMonthKey } from "../lib/util";

export function Reports() {
  const { data } = useStore();
  const lang = data.settings.lang;
  const [mode, setMode] = useState<"day" | "month">("day");
  const [day, setDay] = useState(todayKey(data.settings));
  const [month, setMonth] = useState(thisMonthKey(data.settings));
  const [shift, setShift] = useState<"all" | "matin" | "soir">("all");
  const [server, setServer] = useState("all");

  const report = useMemo(() => {
    const period = mode === "day" ? day : month;
    let list = data.orders.filter((o) => {
      if (o.status === "cancelled") return false;
      const key = mode === "day" ? dayKeyOf(o.dateISO, data.settings) : monthKeyOf(o.dateISO, data.settings);
      return key === period;
    });
    if (shift !== "all") list = list.filter((o) => o.shift === shift);
    if (server !== "all") list = list.filter((o) => o.serverName === server);

    const paid = list.filter((o) => o.status === "paid");
    const open = list.filter((o) => o.status === "open");
    const total = paid.reduce((s, o) => s + o.total, 0);
    const matin = paid.filter((o) => o.shift === "matin").reduce((s, o) => s + o.total, 0);
    const soir = paid.filter((o) => o.shift === "soir").reduce((s, o) => s + o.total, 0);

    const byPay = new Map<string, number>();
    const byServer = new Map<string, number>();
    const byLoc = new Map<string, number>();
    const byProduct = new Map<string, { qty: number; total: number }>();

    for (const o of paid) {
      byPay.set(o.paymentName || "-", (byPay.get(o.paymentName || "-") || 0) + o.total);
      byServer.set(o.serverName || "-", (byServer.get(o.serverName || "-") || 0) + o.total);
      byLoc.set(o.locationName || "-", (byLoc.get(o.locationName || "-") || 0) + o.total);
      for (const it of o.items) {
        const cur = byProduct.get(it.name) || { qty: 0, total: 0 };
        cur.qty += it.qty;
        cur.total += it.price * it.qty;
        byProduct.set(it.name, cur);
      }
    }

    return {
      count: paid.length,
      total,
      matin,
      soir,
      openCount: open.length,
      openTotal: open.reduce((s, o) => s + o.total, 0),
      byPay: [...byPay.entries()].sort((a, b) => b[1] - a[1]),
      byServer: [...byServer.entries()].sort((a, b) => b[1] - a[1]),
      byLoc: [...byLoc.entries()].sort((a, b) => b[1] - a[1]),
      byProduct: [...byProduct.entries()].sort((a, b) => b[1].total - a[1].total),
      byOpen: open.map((o) => [
        `${o.locationName}${o.serverName ? " · " + o.serverName : ""}`,
        money(o.total, data.settings.currency),
      ]),
    };
  }, [data.orders, data.settings, day, month, mode, server, shift]);

  function Section({ title, rows }: { title: string; rows: [string, string][] }) {
    return (
      <div className="report-card">
        <h3>{title}</h3>
        {rows.length === 0 ? (
          <div style={{ color: "var(--muted)" }}>—</div>
        ) : (
          rows.map(([k, v], i) => (
            <div className="report-kv" key={i}>
              <span>{k}</span>
              <span>{v}</span>
            </div>
          ))
        )}
      </div>
    );
  }

  return (
    <div>
      <div className="report-filters">
        <label>
          {t(lang, "Période", "الفترة")}
          <select value={mode} onChange={(e) => setMode(e.target.value as "day" | "month")}>
            <option value="day">{t(lang, "Journalier", "يومي")}</option>
            <option value="month">{t(lang, "Mensuel", "شهري")}</option>
          </select>
        </label>
        {mode === "day" ? (
          <label>
            {t(lang, "Jour", "اليوم")}
            <input type="date" value={day} onChange={(e) => setDay(e.target.value)} />
          </label>
        ) : (
          <label>
            {t(lang, "Mois", "الشهر")}
            <input
              type="month"
              value={month}
              onChange={(e) => setMonth(e.target.value)}
            />
          </label>
        )}
        <label>
          {t(lang, "Service", "الدوام")}
          <select value={shift} onChange={(e) => setShift(e.target.value as typeof shift)}>
            <option value="all">{t(lang, "Tous les services", "كل الدوامات")}</option>
            <option value="matin">{t(lang, "Matin (7h-16h)", "صباحي")}</option>
            <option value="soir">{t(lang, "Soir (16h-1h)", "مسائي")}</option>
          </select>
        </label>
        <label>
          {t(lang, "Serveur", "النادل")}
          <select value={server} onChange={(e) => setServer(e.target.value)}>
            <option value="all">{t(lang, "Tous les serveurs", "كل النُّدُل")}</option>
            {data.users
              .filter((u) => u.role === "serveur")
              .map((u) => (
                <option key={u.id} value={u.name}>
                  {u.name}
                </option>
              ))}
          </select>
        </label>
      </div>

      <div className="report-box">
        <div className="report-card">
          <h3>{t(lang, "Résumé", "الملخص")}</h3>
          <div className="report-kv">
            <span>{t(lang, "Commandes payées", "طلبات مدفوعة")}</span>
            <span>{report.count}</span>
          </div>
          <div className="report-kv">
            <span>{t(lang, "Total", "المجموع")}</span>
            <span>{money(report.total, data.settings.currency)}</span>
          </div>
          <div className="report-kv">
            <span>{t(lang, "Matin", "صباحي")}</span>
            <span>{money(report.matin, data.settings.currency)}</span>
          </div>
          <div className="report-kv">
            <span>{t(lang, "Soir", "مسائي")}</span>
            <span>{money(report.soir, data.settings.currency)}</span>
          </div>
          <div className="report-kv">
            <span>{t(lang, "En attente", "قيد الانتظار")}</span>
            <span>
              {report.openCount} · {money(report.openTotal, data.settings.currency)}
            </span>
          </div>
        </div>

        <Section
          title={t(lang, "Par paiement", "حسب الدفع")}
          rows={report.byPay.map(([k, v]) => [k, money(v, data.settings.currency)])}
        />
        <Section
          title={t(lang, "Par serveur", "حسب النادل")}
          rows={report.byServer.map(([k, v]) => [k, money(v, data.settings.currency)])}
        />
        <Section
          title={t(lang, "Par lieu", "حسب المكان")}
          rows={report.byLoc.map(([k, v]) => [k, money(v, data.settings.currency)])}
        />
        <Section
          title={t(lang, "Par produit", "حسب المنتج")}
          rows={report.byProduct.map(([k, v]) => [
            `${k} × ${v.qty}`,
            money(v.total, data.settings.currency),
          ])}
        />
        <Section title={t(lang, "En attente", "قيد الانتظار")} rows={report.byOpen as [string, string][]} />
      </div>
    </div>
  );
}
