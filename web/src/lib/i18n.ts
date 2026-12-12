export type Lang = "fr" | "ar";

export function t(lang: Lang, fr: string, ar: string): string {
  return lang === "ar" && ar ? ar : fr;
}

export function shiftLabel(lang: Lang, sh: string): string {
  if (sh === "matin") return t(lang, "Service Matin (7h-16h)", "دوام صباحي (7-16)");
  return t(lang, "Service Soir (16h-1h)", "دوام مسائي (16-1)");
}
