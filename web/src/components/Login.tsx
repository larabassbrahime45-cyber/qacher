import { useMemo, useState } from "react";
import { t } from "../lib/i18n";
import { useStore } from "../lib/store";

export function Login() {
  const { data, setLang, login } = useStore();
  const lang = data.settings.lang;
  const [selected, setSelected] = useState("");
  const [pin, setPin] = useState("");
  const [err, setErr] = useState(" ");

  const users = useMemo(
    () => data.users.filter((u) => u.role === "admin" || u.role === "caissier"),
    [data.users],
  );

  function doLogin() {
    if (!selected) {
      setErr(t(lang, "Choisissez un profil.", "اختر ملفًا"));
      return;
    }
    const res = login(selected, pin);
    if (res) {
      setErr(t(lang, "Mot de passe incorrect.", "كلمة السر غير صحيحة"));
      setPin("");
    }
  }

  function key(k: string) {
    if (k === "C") setPin("");
    else if (k === "<") setPin((p) => p.slice(0, -1));
    else if (pin.length < 6) setPin((p) => p + k);
  }

  const keys = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "<"];

  return (
    <div className="login-page" dir={lang === "ar" ? "rtl" : "ltr"}>
      <div className="login-card">
        <button
          className="lang-toggle btn-ghost"
          type="button"
          onClick={() => setLang(lang === "ar" ? "fr" : "ar")}
        >
          {lang === "ar" ? "Français" : "العربية"}
        </button>
        <h1 className="brand">ADALYA</h1>
        <p className="brand-sub">RESTAURANT - CAFÉ</p>

        <div className="sample-banner">
          {t(
            lang,
            "Version web — données locales (navigateur). admin PIN 1234 · Caissier PIN 1111",
            "نسخة الويب — بيانات محلية في المتصفح. admin 1234 · أمين الصندوق 1111",
          )}
        </div>

        <strong>{t(lang, "Choisissez votre profil :", "اختر ملفك:")}</strong>
        <div className="user-grid">
          {users.map((u) => (
            <button
              key={u.id}
              type="button"
              className={`user-chip ${selected === u.id ? "btn-active" : "btn-ghost"}`}
              onClick={() => {
                setSelected(u.id);
                setErr(" ");
              }}
            >
              {u.name}
              <br />
              <small>
                {u.role === "admin"
                  ? t(lang, "Administrateur", "مدير")
                  : t(lang, "Caissier", "أمين الصندوق")}
              </small>
            </button>
          ))}
        </div>

        <strong>{t(lang, "Mot de passe (PIN) :", "كلمة السر:")}</strong>
        <input
          className="pin-input"
          type="password"
          value={pin}
          onChange={(e) => setPin(e.target.value.replace(/\D/g, "").slice(0, 6))}
          onKeyDown={(e) => e.key === "Enter" && doLogin()}
        />
        <div className="err">{err}</div>

        <div className="pad">
          {keys.map((k) => (
            <button key={k} type="button" className="btn-ghost" onClick={() => key(k)}>
              {k}
            </button>
          ))}
        </div>

        <button className="btn-gold" type="button" style={{ width: "100%", minHeight: 52 }} onClick={doLogin}>
          {t(lang, "Se connecter", "دخول")}
        </button>
      </div>
    </div>
  );
}
