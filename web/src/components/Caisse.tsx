import { useMemo, useState } from "react";
import { t } from "../lib/i18n";
import { useStore } from "../lib/store";
import type { Order } from "../lib/types";
import { escapeHtml, fmtTime, money, todayKey } from "../lib/util";

export function Caisse() {
  const store = useStore();
  const { data, session, showToast, setPage, setCart, payOrder, cancelOrder, deleteOrder, defaultPaymentId } =
    store;
  const lang = data.settings.lang;
  const admin = session?.role === "admin";
  const [actionOrder, setActionOrder] = useState<Order | null>(null);
  const [payOrderId, setPayOrderId] = useState<string | null>(null);
  const [payId, setPayId] = useState(defaultPaymentId());
  const [viewOrder, setViewOrder] = useState<Order | null>(null);

  const orders = useMemo(() => {
    const today = todayKey(data.settings);
    return data.orders
      .filter((o) => {
        const d = new Date(o.dateISO);
        const off = data.settings.shiftEnd;
        const [h, m] = (off || "01:00").split(":").map(Number);
        const bd = new Date(d.getTime() - ((h || 1) + (m || 0) / 60) * 3600 * 1000);
        const key = `${bd.getFullYear()}-${String(bd.getMonth() + 1).padStart(2, "0")}-${String(bd.getDate()).padStart(2, "0")}`;
        return key === today;
      })
      .sort((a, b) => (a.dateISO < b.dateISO ? 1 : -1));
  }, [data.orders, data.settings]);

  const paid = orders.filter((o) => o.status === "paid");
  const open = orders.filter((o) => o.status === "open");
  const activeCount = orders.filter((o) => o.status !== "cancelled").length;
  const totPaid = paid.reduce((s, o) => s + o.total, 0);
  const totOpen = open.reduce((s, o) => s + o.total, 0);
  const byPay = new Map<string, number>();
  for (const o of paid) {
    const k = o.paymentName || "-";
    byPay.set(k, (byPay.get(k) || 0) + o.total);
  }

  function editOrder(o: Order) {
    setCart({
      items: o.items.map((i) => ({ ...i })),
      locationId: o.locationId,
      serverId: o.serverId,
      serverName: o.serverName,
      paymentId: o.paymentId || defaultPaymentId(),
      editId: o.id,
      returnPage: "caisse",
    });
    setPage("nouvelle");
  }

  function printTicket(o: Order) {
    const win = window.open("", "_blank", "width=320,height=600");
    if (!win) {
      showToast(t(lang, "Autorisez les pop-ups pour imprimer", "اسمح بالنوافذ المنبثقة للطباعة"));
      return;
    }
    const lines = o.items
      .map(
        (i) =>
          `<div>${escapeHtml(String(i.qty))} × ${escapeHtml(i.name)} — ${escapeHtml(money(i.price * i.qty, data.settings.currency))}</div>`,
      )
      .join("");
    const place = escapeHtml(
      `${o.locationName}${o.serverName ? ` · ${o.serverName}` : ""}`,
    );
    const statusLine = escapeHtml(`${o.serverName || ""} · ${o.status}`);
    win.document.write(`<!doctype html><html><head><title>Ticket</title>
      <style>body{font-family:monospace;padding:12px} h1{font-size:16px;text-align:center}</style></head>
      <body><h1>${escapeHtml(data.settings.restaurant)}</h1>
      <div>${place}</div>
      <div>${statusLine}</div><hr/>${lines}<hr/>
      <strong>Total: ${escapeHtml(money(o.total, data.settings.currency))}</strong>
      </body></html>`);
    win.document.close();
    win.focus();
    win.print();
    showToast(t(lang, "Ticket prêt à imprimer", "التذكرة جاهزة للطباعة"));
  }

  return (
    <div>
      <div className="stats">
        <div className="stat">
          <strong>{activeCount}</strong>
          <span>{t(lang, "Commandes", "الطلبات")}</span>
        </div>
        <div className="stat">
          <strong>{money(totPaid, data.settings.currency)}</strong>
          <span>{t(lang, "Total encaissé", "إجمالي التحصيل")}</span>
        </div>
        <div className="stat">
          <strong>
            {money(totOpen, data.settings.currency)} ({open.length})
          </strong>
          <span>{t(lang, "En attente", "قيد الانتظار")}</span>
        </div>
        {[...byPay.entries()].map(([k, v]) => (
          <div className="stat" key={k}>
            <strong>{money(v, data.settings.currency)}</strong>
            <span>{k}</span>
          </div>
        ))}
      </div>

      {orders.length === 0 ? (
        <div className="empty">{t(lang, "Aucune commande aujourd'hui.", "لا توجد طلبات اليوم")}</div>
      ) : (
        <div className="table-wrap">
          <table className="data">
            <thead>
              <tr>
                <th>{t(lang, "Heure", "الوقت")}</th>
                <th>{t(lang, "Lieu", "المكان")}</th>
                <th>{t(lang, "Employé", "العامل")}</th>
                <th>{t(lang, "Articles", "أصناف")}</th>
                <th>{t(lang, "Statut", "الحالة")}</th>
                <th>{t(lang, "Total", "المجموع")}</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {orders.map((o) => {
                const arts = o.items.reduce((s, i) => s + i.qty, 0);
                const statut =
                  o.status === "paid"
                    ? `${t(lang, "Payé", "مدفوع")} · ${o.paymentName}`
                    : o.status === "cancelled"
                      ? t(lang, "Annulée", "ملغى")
                      : t(lang, "En attente", "قيد الانتظار");
                return (
                  <tr key={o.id} className={o.status === "cancelled" ? "muted-row" : undefined}>
                    <td>{fmtTime(o.dateISO)}</td>
                    <td>{o.locationName}</td>
                    <td>{o.serverName}</td>
                    <td>{arts}</td>
                    <td className={`status-${o.status}`}>{statut}</td>
                    <td>{money(o.total, data.settings.currency)}</td>
                    <td>
                      <button type="button" className="btn-ghost" onClick={() => setActionOrder(o)}>
                        {t(lang, "Actions", "إجراءات")}
                      </button>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      {actionOrder && (
        <div className="modal-backdrop" onClick={() => setActionOrder(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h2>
              {t(lang, "Actions", "إجراءات")} — {actionOrder.locationName}
              {actionOrder.serverName ? ` · ${actionOrder.serverName}` : ""}
            </h2>
            <div className="modal-actions">
              {actionOrder.status === "open" && (
                <>
                  <button
                    type="button"
                    className="btn-gold"
                    onClick={() => {
                      setPayId(defaultPaymentId());
                      setPayOrderId(actionOrder.id);
                      setActionOrder(null);
                    }}
                  >
                    {t(lang, "Encaisser", "تحصيل")}
                  </button>
                  <button
                    type="button"
                    className="btn-info"
                    onClick={() => {
                      editOrder(actionOrder);
                      setActionOrder(null);
                    }}
                  >
                    {t(lang, "Modifier la commande", "تعديل الطلب")}
                  </button>
                </>
              )}
              {actionOrder.status !== "cancelled" && (
                <button
                  type="button"
                  className="btn-ghost"
                  onClick={() => {
                    printTicket(actionOrder);
                    setActionOrder(null);
                  }}
                >
                  {t(lang, "Imprimer le ticket", "طباعة التذكرة")}
                </button>
              )}
              <button
                type="button"
                className="btn-ghost"
                onClick={() => {
                  setViewOrder(actionOrder);
                  setActionOrder(null);
                }}
              >
                {t(lang, "Voir le détail", "عرض التفاصيل")}
              </button>
              {admin && actionOrder.status !== "cancelled" && (
                <button
                  type="button"
                  className="btn-warn"
                  onClick={() => {
                    if (
                      confirm(
                        t(
                          lang,
                          "Annuler cette commande ? Elle sera retirée des totaux.",
                          "إلغاء هذا الطلب؟",
                        ),
                      )
                    ) {
                      cancelOrder(actionOrder.id);
                      showToast(t(lang, "Commande annulée", "تم إلغاء الطلب"));
                    }
                    setActionOrder(null);
                  }}
                >
                  {t(lang, "Annuler la commande", "إلغاء الطلب")}
                </button>
              )}
              {admin && (
                <button
                  type="button"
                  className="btn-danger"
                  onClick={() => {
                    if (
                      confirm(
                        t(lang, "Supprimer définitivement cette commande ?", "حذف هذا الطلب نهائيًا؟"),
                      )
                    ) {
                      deleteOrder(actionOrder.id);
                      showToast(t(lang, "Commande supprimée", "تم حذف الطلب"));
                    }
                    setActionOrder(null);
                  }}
                >
                  {t(lang, "Supprimer définitivement", "حذف نهائي")}
                </button>
              )}
              <button type="button" className="btn-ghost" onClick={() => setActionOrder(null)}>
                {t(lang, "Fermer", "إغلاق")}
              </button>
            </div>
          </div>
        </div>
      )}

      {payOrderId && (
        <div className="modal-backdrop" onClick={() => setPayOrderId(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h2>{t(lang, "Encaisser", "تحصيل")}</h2>
            <p>
              {t(lang, "Total", "المجموع")} :{" "}
              <strong style={{ color: "var(--gold)" }}>
                {money(
                  data.orders.find((o) => o.id === payOrderId)?.total || 0,
                  data.settings.currency,
                )}
              </strong>
            </p>
            <label className="form-grid">
              {t(lang, "Mode de paiement :", "طريقة الدفع:")}
              <select value={payId} onChange={(e) => setPayId(e.target.value)}>
                {data.payments
                  .filter((p) => p.active)
                  .map((p) => (
                    <option key={p.id} value={p.id}>
                      {p.name}
                    </option>
                  ))}
              </select>
            </label>
            <div className="row-actions" style={{ marginTop: "0.8rem" }}>
              <button type="button" className="btn-ghost" onClick={() => setPayOrderId(null)}>
                {t(lang, "Annuler", "إلغاء")}
              </button>
              <button
                type="button"
                className="btn-gold"
                onClick={() => {
                  const err = payOrder(payOrderId, payId);
                  if (!err) showToast(t(lang, "Commande encaissée", "تم التحصيل"));
                  setPayOrderId(null);
                }}
              >
                {t(lang, "Confirmer", "تأكيد")}
              </button>
            </div>
          </div>
        </div>
      )}

      {viewOrder && (
        <div className="modal-backdrop" onClick={() => setViewOrder(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h2>{t(lang, "Détail", "التفاصيل")}</h2>
            {viewOrder.items.map((i, idx) => (
              <div className="report-kv" key={idx}>
                <span>
                  {i.qty} × {i.name}
                </span>
                <span>{money(i.price * i.qty, data.settings.currency)}</span>
              </div>
            ))}
            <div className="report-kv">
              <strong>{t(lang, "Total", "المجموع")}</strong>
              <strong>{money(viewOrder.total, data.settings.currency)}</strong>
            </div>
            <button
              type="button"
              className="btn-ghost"
              style={{ width: "100%", marginTop: "0.8rem" }}
              onClick={() => setViewOrder(null)}
            >
              {t(lang, "Fermer", "إغلاق")}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
