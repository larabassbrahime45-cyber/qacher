import { useMemo, useState } from "react";
import { t } from "../lib/i18n";
import { useStore } from "../lib/store";

function PinPad({
  pin,
  setPin,
}: {
  pin: string;
  setPin: (v: string | ((p: string) => string)) => void;
}) {
  const keys = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "<"];
  function key(k: string) {
    if (k === "C") setPin("");
    else if (k === "<") setPin((p) => p.slice(0, -1));
    else if (pin.length < 6) setPin((p) => p + k);
  }
  return (
    <div className="pad">
      {keys.map((k) => (
        <button key={k} type="button" className="btn-ghost" onClick={() => key(k)}>
          {k}
        </button>
      ))}
    </div>
  );
}

function FirstSetup() {
  const { data, setLang, completeSetup } = useStore();
  const lang = data.settings.lang;
  const [adminPin, setAdminPin] = useState("");
  const [caissPin, setCaissPin] = useState("");
  const [step, setStep] = useState<"admin" | "caissier">("admin");
  const [err, setErr] = useState(" ");

  async function finish() {
    const res = await completeSetup(adminPin, caissPin);
    if (res === "bad_admin")
      setErr(t(lang, "PIN admin : 4 à 6 chiffres.", "رمز المدير: 4 إلى 6 أرقام."));
    else if (res === "bad_caissier")
      setErr(t(lang, "PIN caissier : 4 à 6 chiffres.", "رمز أمين الصندوق: 4 إلى 6 أرقام."));
    else if (res === "same")
      setErr(t(lang, "Les deux PIN doivent être différents.", "الرمزان يجب أن يختلفا."));
  }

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
            "Premier lancement : choisissez vos codes PIN (ils ne sont pas prédéfinis).",
            "التشغيل الأول: اختر رموز الدخول (لا توجد رموز جاهزة).",
          )}
        </div>

        {step === "admin" ? (
          <>
            <strong>{t(lang, "PIN Administrateur (4–6 chiffres)", "رمز المدير (4–6 أرقام)")}</strong>
            <input className="pin-input" type="password" value={adminPin} readOnly />
            <div className="err">{err}</div>
            <PinPad pin={adminPin} setPin={setAdminPin} />
            <button
              className="btn-gold"
              type="button"
              style={{ width: "100%", minHeight: 52 }}
              onClick={() => {
                if (adminPin.length < 4) {
                  setErr(t(lang, "PIN admin : 4 à 6 chiffres.", "رمز المدير: 4 إلى 6 أرقام."));
                  return;
                }
                setErr(" ");
                setStep("caissier");
              }}
            >
              {t(lang, "Suivant", "التالي")}
            </button>
          </>
        ) : (
          <>
            <strong>{t(lang, "PIN Caissier (4–6 chiffres)", "رمز أمين الصندوق (4–6 أرقام)")}</strong>
            <input className="pin-input" type="password" value={caissPin} readOnly />
            <div className="err">{err}</div>
            <PinPad pin={caissPin} setPin={setCaissPin} />
            <div className="row-actions">
              <button type="button" className="btn-ghost" onClick={() => setStep("admin")}>
                {t(lang, "Retour", "رجوع")}
              </button>
              <button type="button" className="btn-gold" onClick={finish}>
                {t(lang, "Enregistrer et entrer", "حفظ والدخول")}
              </button>
            </div>
          </>
        )}
      </div>
    </div>
  );
}

export function Login() {
  const { data, setLang, login, needsSetup } = useStore();
  const lang = data.settings.lang;
  const [selected, setSelected] = useState("");
  const [pin, setPin] = useState("");
  const [err, setErr] = useState(" ");

  const users = useMemo(
    () => data.users.filter((u) => u.role === "admin" || u.role === "caissier"),
    [data.users],
  );

  if (needsSetup) return <FirstSetup />;

  async function doLogin() {
    if (!selected) {
      setErr(t(lang, "Choisissez un profil.", "اختر ملفًا"));
      return;
    }
    const res = await login(selected, pin);
    if (res) {
      setErr(t(lang, "Mot de passe incorrect.", "كلمة السر غير صحيحة"));
      setPin("");
    }
  }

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

        <PinPad pin={pin} setPin={setPin} />

        <button className="btn-gold" type="button" style={{ width: "100%", minHeight: 52 }} onClick={doLogin}>
          {t(lang, "Se connecter", "دخول")}
        </button>
      </div>
    </div>
  );
}
