import { useRef, useState } from "react";
import { t } from "../lib/i18n";
import { useStore } from "../lib/store";
import type { Category, Location, Payment, Product, User } from "../lib/types";
import { money, newId, parsePrice } from "../lib/util";

export function Produits() {
  const { data, saveData, showToast } = useStore();
  const lang = data.settings.lang;
  const [catId, setCatId] = useState(data.categories[0]?.id || "");
  const [editing, setEditing] = useState<Product | null>(null);
  const [catEdit, setCatEdit] = useState<Category | null>(null);

  const products = data.products.filter((p) => !catId || p.catId === catId);

  function saveProduct(p: Product) {
    const list = data.products.some((x) => x.id === p.id)
      ? data.products.map((x) => (x.id === p.id ? p : x))
      : [...data.products, p];
    saveData({ ...data, products: list });
    setEditing(null);
    showToast(t(lang, "Produit enregistré", "تم حفظ المنتج"));
  }

  function saveCat(c: Category) {
    const list = data.categories.some((x) => x.id === c.id)
      ? data.categories.map((x) => (x.id === c.id ? c : x))
      : [...data.categories, c];
    saveData({ ...data, categories: list });
    setCatEdit(null);
    setCatId(c.id);
    showToast(t(lang, "Catégorie enregistrée", "تم حفظ الفئة"));
  }

  return (
    <div>
      <div className="toolbar">
        <button
          type="button"
          className="btn-gold"
          onClick={() =>
            setEditing({
              id: newId(),
              code: "",
              name: "",
              price: 0,
              catId: catId || data.categories[0]?.id || "",
              active: true,
              avail: "all",
            })
          }
        >
          + {t(lang, "Produit", "منتج")}
        </button>
        <button
          type="button"
          className="btn-ghost"
          onClick={() => setCatEdit({ id: newId(), name: "" })}
        >
          + {t(lang, "Catégorie", "فئة")}
        </button>
      </div>
      <div className="cat-row">
        <button
          type="button"
          className={`cat-btn ${!catId ? "btn-active" : ""}`}
          onClick={() => setCatId("")}
        >
          {t(lang, "Toutes", "الكل")}
        </button>
        {data.categories.map((c) => (
          <button
            key={c.id}
            type="button"
            className={`cat-btn ${catId === c.id ? "btn-active" : ""}`}
            onClick={() => setCatId(c.id)}
            onDoubleClick={() => setCatEdit(c)}
          >
            {c.name}
          </button>
        ))}
      </div>
      <div className="table-wrap">
        <table className="data">
          <thead>
            <tr>
              <th>{t(lang, "Code", "رمز")}</th>
              <th>{t(lang, "Nom", "الاسم")}</th>
              <th>{t(lang, "Prix", "السعر")}</th>
              <th>{t(lang, "Dispo", "التوفر")}</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {products.map((p) => (
              <tr key={p.id} className={p.active ? undefined : "muted-row"}>
                <td>{p.code}</td>
                <td>{p.name}</td>
                <td>{money(p.price, data.settings.currency)}</td>
                <td>{p.avail}</td>
                <td>
                  <button type="button" className="btn-ghost" onClick={() => setEditing(p)}>
                    {t(lang, "Modifier", "تعديل")}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {editing && (
        <ProductDialog
          product={editing}
          categories={data.categories}
          lang={lang}
          onClose={() => setEditing(null)}
          onSave={saveProduct}
          onDelete={() => {
            saveData({ ...data, products: data.products.filter((x) => x.id !== editing.id) });
            setEditing(null);
            showToast(t(lang, "Produit supprimé", "تم حذف المنتج"));
          }}
        />
      )}
      {catEdit && (
        <div className="modal-backdrop" onClick={() => setCatEdit(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h2>{t(lang, "Catégorie", "فئة")}</h2>
            <div className="form-grid">
              <label>
                {t(lang, "Nom", "الاسم")}
                <input
                  value={catEdit.name}
                  onChange={(e) => setCatEdit({ ...catEdit, name: e.target.value })}
                />
              </label>
            </div>
            <div className="row-actions" style={{ marginTop: "0.8rem" }}>
              <button type="button" className="btn-ghost" onClick={() => setCatEdit(null)}>
                {t(lang, "Annuler", "إلغاء")}
              </button>
              <button
                type="button"
                className="btn-gold"
                onClick={() => catEdit.name.trim() && saveCat({ ...catEdit, name: catEdit.name.trim() })}
              >
                {t(lang, "Enregistrer", "حفظ")}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

function ProductDialog({
  product,
  categories,
  lang,
  onClose,
  onSave,
  onDelete,
}: {
  product: Product;
  categories: Category[];
  lang: "fr" | "ar";
  onClose: () => void;
  onSave: (p: Product) => void;
  onDelete: () => void;
}) {
  const [p, setP] = useState(product);
  const [price, setPrice] = useState(String(product.price));
  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div className="modal" onClick={(e) => e.stopPropagation()}>
        <h2>{t(lang, "Produit", "منتج")}</h2>
        <div className="form-grid">
          <label>
            {t(lang, "Code", "رمز")}
            <input value={p.code} onChange={(e) => setP({ ...p, code: e.target.value })} />
          </label>
          <label>
            {t(lang, "Nom", "الاسم")}
            <input value={p.name} onChange={(e) => setP({ ...p, name: e.target.value })} />
          </label>
          <label>
            {t(lang, "Prix", "السعر")}
            <input value={price} onChange={(e) => setPrice(e.target.value)} />
          </label>
          <label>
            {t(lang, "Catégorie", "فئة")}
            <select value={p.catId} onChange={(e) => setP({ ...p, catId: e.target.value })}>
              {categories.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.name}
                </option>
              ))}
            </select>
          </label>
          <label>
            {t(lang, "Disponibilité", "التوفر")}
            <select
              value={p.avail}
              onChange={(e) => setP({ ...p, avail: e.target.value as Product["avail"] })}
            >
              <option value="all">{t(lang, "Toute la journée", "طوال اليوم")}</option>
              <option value="matin">{t(lang, "Matin", "صباحي")}</option>
              <option value="soir">{t(lang, "Soir", "مسائي")}</option>
            </select>
          </label>
          <label style={{ display: "flex", alignItems: "center", gap: 8 }}>
            <input
              type="checkbox"
              checked={p.active}
              onChange={(e) => setP({ ...p, active: e.target.checked })}
            />
            {t(lang, "Actif", "نشط")}
          </label>
        </div>
        <div className="row-actions" style={{ marginTop: "0.8rem" }}>
          <button type="button" className="btn-danger" onClick={onDelete}>
            {t(lang, "Supprimer", "حذف")}
          </button>
          <button
            type="button"
            className="btn-gold"
            onClick={() => {
              const pr = parsePrice(price);
              if (!p.name.trim() || pr < 0) return;
              onSave({ ...p, name: p.name.trim(), price: pr });
            }}
          >
            {t(lang, "Enregistrer", "حفظ")}
          </button>
        </div>
      </div>
    </div>
  );
}

export function Paiements() {
  const { data, saveData, showToast } = useStore();
  const lang = data.settings.lang;
  const [edit, setEdit] = useState<Payment | null>(null);

  return (
    <div>
      <div className="toolbar">
        <button
          type="button"
          className="btn-gold"
          onClick={() => setEdit({ id: newId(), name: "", active: true })}
        >
          + {t(lang, "Paiement", "دفع")}
        </button>
      </div>
      <div className="table-wrap">
        <table className="data">
          <thead>
            <tr>
              <th>{t(lang, "Nom", "الاسم")}</th>
              <th>{t(lang, "Actif", "نشط")}</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {data.payments.map((p) => (
              <tr key={p.id}>
                <td>{p.name}</td>
                <td>{p.active ? "✓" : "—"}</td>
                <td>
                  <button type="button" className="btn-ghost" onClick={() => setEdit(p)}>
                    {t(lang, "Modifier", "تعديل")}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {edit && (
        <div className="modal-backdrop" onClick={() => setEdit(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h2>{t(lang, "Paiement", "دفع")}</h2>
            <div className="form-grid">
              <label>
                {t(lang, "Nom", "الاسم")}
                <input value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} />
              </label>
              <label style={{ display: "flex", alignItems: "center", gap: 8 }}>
                <input
                  type="checkbox"
                  checked={edit.active}
                  onChange={(e) => setEdit({ ...edit, active: e.target.checked })}
                />
                {t(lang, "Actif", "نشط")}
              </label>
            </div>
            <div className="row-actions" style={{ marginTop: "0.8rem" }}>
              <button
                type="button"
                className="btn-danger"
                onClick={() => {
                  saveData({ ...data, payments: data.payments.filter((x) => x.id !== edit.id) });
                  setEdit(null);
                }}
              >
                {t(lang, "Supprimer", "حذف")}
              </button>
              <button
                type="button"
                className="btn-gold"
                onClick={() => {
                  if (!edit.name.trim()) return;
                  const list = data.payments.some((x) => x.id === edit.id)
                    ? data.payments.map((x) => (x.id === edit.id ? { ...edit, name: edit.name.trim() } : x))
                    : [...data.payments, { ...edit, name: edit.name.trim() }];
                  saveData({ ...data, payments: list });
                  setEdit(null);
                  showToast(t(lang, "Enregistré", "تم الحفظ"));
                }}
              >
                {t(lang, "Enregistrer", "حفظ")}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

export function Serveurs() {
  const { data, saveData, showToast } = useStore();
  const lang = data.settings.lang;
  const [edit, setEdit] = useState<User | null>(null);
  const servers = data.users.filter((u) => u.role === "serveur");

  return (
    <div>
      <div className="toolbar">
        <button
          type="button"
          className="btn-gold"
          onClick={() =>
            setEdit({ id: newId(), name: "", role: "serveur", pin: "", shift: "all", locationIds: [] })
          }
        >
          + {t(lang, "Employé", "عامل")}
        </button>
      </div>
      <div className="table-wrap">
        <table className="data">
          <thead>
            <tr>
              <th>{t(lang, "Nom", "الاسم")}</th>
              <th>{t(lang, "Service", "الدوام")}</th>
              <th>{t(lang, "Lieux", "الأماكن")}</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {servers.map((u) => (
              <tr key={u.id}>
                <td>{u.name}</td>
                <td>{u.shift || "all"}</td>
                <td>
                  {u.locationIds
                    .map((id) => data.locations.find((l) => l.id === id)?.name)
                    .filter(Boolean)
                    .join(", ")}
                </td>
                <td>
                  <button type="button" className="btn-ghost" onClick={() => setEdit(u)}>
                    {t(lang, "Modifier", "تعديل")}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {edit && (
        <div className="modal-backdrop" onClick={() => setEdit(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h2>{t(lang, "Employé", "عامل")}</h2>
            <div className="form-grid">
              <label>
                {t(lang, "Nom", "الاسم")}
                <input value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} />
              </label>
              <label>
                {t(lang, "Service", "الدوام")}
                <select
                  value={edit.shift || "all"}
                  onChange={(e) => setEdit({ ...edit, shift: e.target.value as User["shift"] })}
                >
                  <option value="all">{t(lang, "Toute la journée", "طوال اليوم")}</option>
                  <option value="matin">{t(lang, "Matin", "صباحي")}</option>
                  <option value="soir">{t(lang, "Soir", "مسائي")}</option>
                </select>
              </label>
              <div>
                <div style={{ color: "var(--muted)", marginBottom: 6 }}>
                  {t(lang, "Lieux assignés", "الأماكن المعينة")}
                </div>
                <div className="chip-row">
                  {data.locations.map((l) => {
                    const on = edit.locationIds.includes(l.id);
                    return (
                      <button
                        key={l.id}
                        type="button"
                        className={`chip ${on ? "btn-active" : "btn-ghost"}`}
                        onClick={() =>
                          setEdit({
                            ...edit,
                            locationIds: on
                              ? edit.locationIds.filter((x) => x !== l.id)
                              : [...edit.locationIds, l.id],
                          })
                        }
                      >
                        {l.name}
                      </button>
                    );
                  })}
                </div>
              </div>
            </div>
            <div className="row-actions" style={{ marginTop: "0.8rem" }}>
              <button
                type="button"
                className="btn-danger"
                onClick={() => {
                  saveData({ ...data, users: data.users.filter((x) => x.id !== edit.id) });
                  setEdit(null);
                }}
              >
                {t(lang, "Supprimer", "حذف")}
              </button>
              <button
                type="button"
                className="btn-gold"
                onClick={() => {
                  if (!edit.name.trim()) return;
                  const next = { ...edit, name: edit.name.trim() };
                  const list = data.users.some((x) => x.id === edit.id)
                    ? data.users.map((x) => (x.id === edit.id ? next : x))
                    : [...data.users, next];
                  saveData({ ...data, users: list });
                  setEdit(null);
                  showToast(t(lang, "Enregistré", "تم الحفظ"));
                }}
              >
                {t(lang, "Enregistrer", "حفظ")}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

export function Lieux() {
  const { data, saveData, showToast } = useStore();
  const lang = data.settings.lang;
  const [edit, setEdit] = useState<Location | null>(null);
  const [priceDraft, setPriceDraft] = useState<Record<string, string>>({});

  function openEdit(loc: Location) {
    const draft: Record<string, string> = {};
    for (const p of data.products) {
      const override = loc.prices?.[p.id];
      draft[p.id] = override != null ? String(override) : "";
    }
    setPriceDraft(draft);
    setEdit({ ...loc, prices: { ...(loc.prices || {}) } });
  }

  return (
    <div>
      <div className="sample-banner">
        {t(
          lang,
          "Pour chaque lieu (ex. VIP), définissez les prix utilisés à la commande. Laissez vide pour le prix catalogue.",
          "لكل مكان (مثل VIP) ضع الأسعار التي تظهر عند الطلب. اتركه فارغًا لاستخدام سعر القائمة.",
        )}
      </div>
      <div className="toolbar">
        <button
          type="button"
          className="btn-gold"
          onClick={() => openEdit({ id: newId(), name: "", prices: {} })}
        >
          + {t(lang, "Lieu", "مكان")}
        </button>
      </div>
      <div className="table-wrap">
        <table className="data">
          <thead>
            <tr>
              <th>{t(lang, "Nom", "الاسم")}</th>
              <th>{t(lang, "Prix personnalisés", "أسعار مخصصة")}</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {data.locations.map((l) => (
              <tr key={l.id}>
                <td>{l.name}</td>
                <td>{Object.keys(l.prices || {}).length}</td>
                <td>
                  <button type="button" className="btn-ghost" onClick={() => openEdit(l)}>
                    {t(lang, "Modifier / Prix", "تعديل / أسعار")}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {edit && (
        <div className="modal-backdrop" onClick={() => setEdit(null)}>
          <div
            className="modal"
            style={{ width: "min(640px, 100%)", maxHeight: "90vh" }}
            onClick={(e) => e.stopPropagation()}
          >
            <h2>
              {t(lang, "Lieu", "مكان")}
              {edit.name ? ` — ${edit.name}` : ""}
            </h2>
            <div className="form-grid">
              <label>
                {t(lang, "Nom du lieu", "اسم المكان")}
                <input
                  value={edit.name}
                  onChange={(e) => setEdit({ ...edit, name: e.target.value })}
                  placeholder="VIP"
                />
              </label>
            </div>
            <h3 style={{ margin: "1rem 0 0.5rem", color: "var(--gold)", fontSize: "1rem" }}>
              {t(lang, "Prix pour ce lieu", "أسعار هذا المكان")}
            </h3>
            <div className="table-wrap" style={{ maxHeight: 360, overflow: "auto" }}>
              <table className="data">
                <thead>
                  <tr>
                    <th>{t(lang, "Produit", "المنتج")}</th>
                    <th>{t(lang, "Prix catalogue", "سعر القائمة")}</th>
                    <th>{t(lang, "Prix ici", "السعر هنا")}</th>
                  </tr>
                </thead>
                <tbody>
                  {data.products.map((p) => (
                    <tr key={p.id}>
                      <td>{p.name}</td>
                      <td>{money(p.price, data.settings.currency)}</td>
                      <td>
                        <input
                          style={{ width: 110 }}
                          value={priceDraft[p.id] ?? ""}
                          placeholder={String(p.price)}
                          onChange={(e) =>
                            setPriceDraft((d) => ({ ...d, [p.id]: e.target.value }))
                          }
                        />
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div className="row-actions" style={{ marginTop: "0.8rem" }}>
              <button
                type="button"
                className="btn-danger"
                onClick={() => {
                  saveData({ ...data, locations: data.locations.filter((x) => x.id !== edit.id) });
                  setEdit(null);
                }}
              >
                {t(lang, "Supprimer", "حذف")}
              </button>
              <button
                type="button"
                className="btn-gold"
                onClick={() => {
                  if (!edit.name.trim()) return;
                  const prices: Record<string, number> = {};
                  for (const p of data.products) {
                    const raw = (priceDraft[p.id] || "").trim();
                    if (!raw) continue;
                    const v = parsePrice(raw);
                    if (v >= 0) prices[p.id] = v;
                  }
                  const next: Location = { id: edit.id, name: edit.name.trim(), prices };
                  const list = data.locations.some((x) => x.id === edit.id)
                    ? data.locations.map((x) => (x.id === edit.id ? next : x))
                    : [...data.locations, next];
                  saveData({ ...data, locations: list });
                  setEdit(null);
                  showToast(t(lang, "Enregistré", "تم الحفظ"));
                }}
              >
                {t(lang, "Enregistrer", "حفظ")}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

export function Parametres() {
  const { data, updateSettings, saveData, showToast, backupJson, restoreJson } = useStore();
  const lang = data.settings.lang;
  const [cfg, setCfg] = useState({ ...data.settings });
  // Leave blank = keep current hashed PIN (never show stored secret).
  const [adminPin, setAdminPin] = useState("");
  const [caissPin, setCaissPin] = useState("");
  const fileRef = useRef<HTMLInputElement>(null);

  return (
    <div className="panel-box" style={{ padding: "1rem" }}>
      <div className="form-grid" style={{ maxWidth: 480 }}>
        <label>
          {t(lang, "Restaurant", "المطعم")}
          <input value={cfg.restaurant} onChange={(e) => setCfg({ ...cfg, restaurant: e.target.value })} />
        </label>
        <label>
          {t(lang, "Devise", "العملة")}
          <input value={cfg.currency} onChange={(e) => setCfg({ ...cfg, currency: e.target.value })} />
        </label>
        <label>
          {t(lang, "Début matin", "بداية الصباح")}
          <input value={cfg.shiftMatin} onChange={(e) => setCfg({ ...cfg, shiftMatin: e.target.value })} />
        </label>
        <label>
          {t(lang, "Début soir", "بداية المساء")}
          <input value={cfg.shiftSoir} onChange={(e) => setCfg({ ...cfg, shiftSoir: e.target.value })} />
        </label>
        <label>
          {t(lang, "Fin de journée", "نهاية اليوم")}
          <input value={cfg.shiftEnd} onChange={(e) => setCfg({ ...cfg, shiftEnd: e.target.value })} />
        </label>
        <label>
          {t(lang, "Nouveau PIN Admin (optionnel)", "رمز مدير جديد (اختياري)")}
          <input
            type="password"
            value={adminPin}
            placeholder="••••"
            onChange={(e) => setAdminPin(e.target.value.replace(/\D/g, "").slice(0, 6))}
          />
        </label>
        <label>
          {t(lang, "Nouveau PIN Caissier (optionnel)", "رمز أمين صندوق جديد (اختياري)")}
          <input
            type="password"
            value={caissPin}
            placeholder="••••"
            onChange={(e) => setCaissPin(e.target.value.replace(/\D/g, "").slice(0, 6))}
          />
        </label>
      </div>
      <div className="toolbar" style={{ marginTop: "1rem" }}>
        <button
          type="button"
          className="btn-gold"
          onClick={async () => {
            if (adminPin && caissPin && adminPin === caissPin) {
              showToast(t(lang, "Les deux PIN doivent être différents.", "الرمزان يجب أن يختلفا."));
              return;
            }
            updateSettings(cfg);
            const users = data.users.map((u) => {
              if (u.role === "admin" && adminPin.length >= 4) return { ...u, pin: adminPin };
              if (u.role === "caissier" && caissPin.length >= 4) return { ...u, pin: caissPin };
              return u;
            });
            const err = await saveData({ ...data, settings: { ...data.settings, ...cfg }, users });
            if (err) {
              showToast(t(lang, "Action non autorisée", "غير مسموح"));
              return;
            }
            setAdminPin("");
            setCaissPin("");
            showToast(t(lang, "Paramètres enregistrés", "تم حفظ الإعدادات"));
          }}
        >
          {t(lang, "Enregistrer", "حفظ")}
        </button>
        <button
          type="button"
          className="btn-ghost"
          onClick={() => {
            const blob = new Blob([backupJson()], { type: "application/json" });
            const a = document.createElement("a");
            a.href = URL.createObjectURL(blob);
            a.download = `sauvegarde-adalya-${Date.now()}.json`;
            a.click();
          }}
        >
          {t(lang, "Sauvegarde complète", "نسخة احتياطية كاملة")}
        </button>
        <button type="button" className="btn-ghost" onClick={() => fileRef.current?.click()}>
          {t(lang, "Restaurer", "استعادة")}
        </button>
        <input
          ref={fileRef}
          type="file"
          accept="application/json,.json"
          hidden
          onChange={async (e) => {
            const f = e.target.files?.[0];
            if (!f) return;
            const text = await f.text();
            const err = await restoreJson(text);
            showToast(
              err
                ? t(lang, "Restauration refusée ou fichier invalide", "الاستعادة مرفوضة أو الملف غير صالح")
                : t(lang, "Restauration OK — reconnectez-vous", "تمت الاستعادة — أعد الدخول"),
            );
            e.target.value = "";
          }}
        />
      </div>
    </div>
  );
}
