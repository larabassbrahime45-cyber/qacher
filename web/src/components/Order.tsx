import { useEffect, useMemo, useState } from "react";
import { t } from "../lib/i18n";
import { useStore } from "../lib/store";
import { currentShift, money } from "../lib/util";

function priceFor(productId: string, base: number, locationId: string, prices: Record<string, number> | undefined) {
  if (locationId && prices && typeof prices[productId] === "number") return prices[productId];
  return base;
}

export function OrderPage() {
  const {
    data,
    cart,
    setCart,
    resetCart,
    saveOrder,
    showToast,
    candidateServers,
    defaultPaymentId,
    setPage,
  } = useStore();
  const lang = data.settings.lang;
  const [activeCat, setActiveCat] = useState(data.categories[0]?.id || "");
  const [placeOpen, setPlaceOpen] = useState(!cart.locationId);

  const [selLoc, setSelLoc] = useState(cart.locationId || data.locations[0]?.id || "");
  const [selSrv, setSelSrv] = useState(cart.serverId);

  useEffect(() => {
    if (!cart.paymentId) {
      setCart((c) => ({ ...c, paymentId: defaultPaymentId() }));
    }
  }, [cart.paymentId, defaultPaymentId, setCart]);

  const shift = currentShift(data.settings);
  const loc = data.locations.find((l) => l.id === cart.locationId);

  const products = useMemo(
    () =>
      data.products.filter((p) => {
        if (p.catId !== activeCat || !p.active) return false;
        if (p.avail === "all") return true;
        return p.avail === shift;
      }),
    [activeCat, data.products, shift],
  );

  const total = cart.items.reduce((s, i) => s + i.price * i.qty, 0);

  function addProduct(productId: string) {
    if (!cart.locationId || !loc) {
      setPlaceOpen(true);
      return;
    }
    const p = data.products.find((x) => x.id === productId);
    if (!p) return;
    const unit = priceFor(p.id, p.price, loc.id, loc.prices);
    setCart((c) => {
      const items = [...c.items];
      const ex = items.find((i) => i.productId === productId);
      if (ex) ex.qty += 1;
      else items.push({ productId: p.id, name: p.name, price: unit, qty: 1 });
      return { ...c, items };
    });
  }

  function confirmPlace() {
    const servers = candidateServers(selLoc);
    let serverId = selSrv;
    if (!servers.some((s) => s.id === serverId)) {
      serverId = servers.length === 1 ? servers[0].id : "";
    }
    if (!serverId) {
      showToast(t(lang, "Choisissez un serveur pour ce lieu.", "اختر عاملًا لهذا المكان."));
      return;
    }
    const srv = servers.find((s) => s.id === serverId)!;
    const nextLoc = data.locations.find((l) => l.id === selLoc);
    setCart((c) => {
      const items =
        c.locationId === selLoc
          ? c.items
          : c.items.map((it) => {
              const base = data.products.find((p) => p.id === it.productId)?.price ?? it.price;
              return {
                ...it,
                price: priceFor(it.productId, base, selLoc, nextLoc?.prices),
              };
            });
      return {
        ...c,
        locationId: selLoc,
        serverId: srv.id,
        serverName: srv.name,
        items,
      };
    });
    setPlaceOpen(false);
  }

  function doSave(payNow: boolean) {
    const err = saveOrder(payNow);
    if (err === "empty") showToast(t(lang, "Panier vide", "السلة فارغة"));
    else if (err === "no_place") {
      setPlaceOpen(true);
      showToast(t(lang, "Choisissez une place", "اختر مكانًا"));
    } else if (err === "no_server") showToast(t(lang, "Choisissez un serveur", "اختر عاملًا"));
    else if (err === "no_payment")
      showToast(t(lang, "Choisissez un mode de paiement", "اختر طريقة دفع"));
    else if (!err)
      showToast(
        payNow
          ? t(lang, "Commande encaissée", "تم التحصيل")
          : t(lang, "Commande enregistrée", "تم تسجيل الطلب"),
      );
  }

  const cands = candidateServers(selLoc);

  return (
    <div className="order-layout">
      <div>
        <div className="place-bar">
          <strong>
            {loc
              ? `${loc.name}${cart.serverName ? ` · ${cart.serverName}` : ""}`
              : t(lang, "Aucune place sélectionnée", "لم يتم اختيار مكان")}
          </strong>
          <button
            type="button"
            className="btn-ghost"
            onClick={() => {
              setSelLoc(cart.locationId || data.locations[0]?.id || "");
              setSelSrv(cart.serverId);
              setPlaceOpen(true);
            }}
          >
            {t(lang, "Changer de place", "تغيير المكان")}
          </button>
        </div>

        <div className="cat-row">
          {data.categories.map((c) => (
            <button
              key={c.id}
              type="button"
              className={`cat-btn ${activeCat === c.id ? "btn-active" : ""}`}
              onClick={() => setActiveCat(c.id)}
            >
              {c.name}
            </button>
          ))}
        </div>

        <div className="prod-grid">
          {products.length === 0 ? (
            <div className="empty">{t(lang, "Aucun produit disponible.", "لا توجد منتجات متاحة")}</div>
          ) : (
            products.map((p) => {
              const display = priceFor(p.id, p.price, loc?.id || "", loc?.prices);
              return (
                <button key={p.id} type="button" className="prod-btn" onClick={() => addProduct(p.id)}>
                  <span>{p.name}</span>
                  <span className="price">{money(display, data.settings.currency)}</span>
                </button>
              );
            })
          )}
        </div>
      </div>

      <aside className="cart-panel">
        <div className="cart-head">
          {t(lang, "Commande", "الطلب")}
          {cart.editId ? ` [${t(lang, "Modification", "تعديل")}]` : ""}
        </div>
        <div className="cart-list">
          {cart.items.length === 0 ? (
            <div className="empty" style={{ padding: "1rem" }}>
              {t(lang, "Panier vide. Touchez un produit.", "السلة فارغة")}
            </div>
          ) : (
            cart.items.map((item) => (
              <div className="cart-row" key={item.productId}>
                <div className="meta">
                  <span>{item.name}</span>
                  <small>{money(item.price * item.qty, data.settings.currency)}</small>
                </div>
                <div className="qty-ctrl">
                  <button
                    type="button"
                    onClick={() =>
                      setCart((c) => ({
                        ...c,
                        items: c.items
                          .map((i) =>
                            i.productId === item.productId ? { ...i, qty: i.qty - 1 } : i,
                          )
                          .filter((i) => i.qty > 0),
                      }))
                    }
                  >
                    -
                  </button>
                  <strong>{item.qty}</strong>
                  <button
                    type="button"
                    onClick={() =>
                      setCart((c) => ({
                        ...c,
                        items: c.items.map((i) =>
                          i.productId === item.productId ? { ...i, qty: i.qty + 1 } : i,
                        ),
                      }))
                    }
                  >
                    +
                  </button>
                  <button
                    type="button"
                    className="btn-danger"
                    onClick={() =>
                      setCart((c) => ({
                        ...c,
                        items: c.items.filter((i) => i.productId !== item.productId),
                      }))
                    }
                  >
                    X
                  </button>
                </div>
              </div>
            ))
          )}
        </div>
        <div className="cart-foot">
          <div className="cart-total">{money(total, data.settings.currency)}</div>
          <label style={{ color: "var(--muted)", fontSize: "0.8rem" }}>
            {t(lang, "Mode de paiement (pour encaisser) :", "طريقة الدفع (للتحصيل):")}
            <select
              style={{ width: "100%", marginTop: 4 }}
              value={cart.paymentId || defaultPaymentId()}
              onChange={(e) => setCart((c) => ({ ...c, paymentId: e.target.value }))}
            >
              {data.payments
                .filter((p) => p.active)
                .map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.name}
                  </option>
                ))}
            </select>
          </label>
          <div className="row-actions">
            <button type="button" className="btn-ghost" onClick={() => doSave(false)}>
              {cart.editId
                ? t(lang, "Enregistrer les modifications", "حفظ التعديلات")
                : t(lang, "Enregistrer (payer plus tard)", "تسجيل (الدفع لاحقًا)")}
            </button>
            <button type="button" className="btn-gold" onClick={() => doSave(true)}>
              {t(lang, "Encaisser (payé)", "تحصيل (مدفوع)")}
            </button>
          </div>
          <button
            type="button"
            className="btn-ghost"
            onClick={() => {
              if (cart.editId) {
                const rp = cart.returnPage || "caisse";
                resetCart();
                setPage(rp as "caisse");
              } else setCart((c) => ({ ...c, items: [] }));
            }}
          >
            {cart.editId
              ? t(lang, "Annuler la modification", "إلغاء التعديل")
              : t(lang, "Vider la commande", "إفراغ الطلب")}
          </button>
        </div>
      </aside>

      {placeOpen && (
        <div className="modal-backdrop">
          <div className="modal" style={{ width: "min(520px, 100%)" }}>
            <h2>{t(lang, "Choisir la place", "اختر المكان")}</h2>
            <strong>{t(lang, "Lieu :", "المكان:")}</strong>
            <div className="chip-row">
              {data.locations.map((l) => (
                <button
                  key={l.id}
                  type="button"
                  className={`chip ${selLoc === l.id ? "btn-active" : "btn-ghost"}`}
                  onClick={() => {
                    setSelLoc(l.id);
                    setSelSrv("");
                  }}
                >
                  {l.name}
                </button>
              ))}
            </div>
            <strong>{t(lang, "Employé de cette place :", "عامل هذا المكان:")}</strong>
            <div className="chip-row">
              {cands.length === 0 ? (
                <span style={{ color: "var(--muted)" }}>
                  {t(
                    lang,
                    "Aucun employé pour ce lieu et ce service (page Serveurs).",
                    "لا يوجد عامل لهذا المكان في هذا الدوام — أضفه من صفحة العمّال",
                  )}
                </span>
              ) : (
                cands.map((u) => (
                  <button
                    key={u.id}
                    type="button"
                    className={`chip ${selSrv === u.id ? "btn-active" : "btn-ghost"}`}
                    onClick={() => setSelSrv(u.id)}
                  >
                    {u.name}
                  </button>
                ))
              )}
            </div>
            <div className="row-actions">
              <button
                type="button"
                className="btn-ghost"
                onClick={() => {
                  if (cart.locationId) setPlaceOpen(false);
                  else setPage("caisse");
                }}
              >
                {t(lang, "Annuler", "إلغاء")}
              </button>
              <button type="button" className="btn-gold" onClick={confirmPlace}>
                {t(lang, "Confirmer", "تأكيد")}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
