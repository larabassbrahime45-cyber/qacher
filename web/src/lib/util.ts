import type { Settings } from "./types";

export function newId(): string {
  return Date.now().toString(16) + Math.floor(100000 + Math.random() * 900000).toString();
}

export function escapeHtml(s: string): string {
  return String(s)
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;")
    .replace(/'/g, "&#39;");
}

export function nowIso(): string {
  return new Date().toISOString();
}

export function hm(s: string, def: number): number {
  try {
    if (!s) return def;
    const p = s.split(":");
    const h = parseInt(p[0] || "0", 10) || 0;
    const m = parseInt(p[1] || "0", 10) || 0;
    return h + m / 60;
  } catch {
    return def;
  }
}

export function businessDate(local: Date, cfg: Settings): Date {
  const off = hm(cfg.shiftEnd, 1);
  return new Date(local.getTime() - off * 3600 * 1000);
}

export function dayKeyOf(iso: string, cfg: Settings): string {
  const d = businessDate(new Date(iso), cfg);
  const y = d.getFullYear();
  const m = String(d.getMonth() + 1).padStart(2, "0");
  const day = String(d.getDate()).padStart(2, "0");
  return `${y}-${m}-${day}`;
}

export function monthKeyOf(iso: string, cfg: Settings): string {
  return dayKeyOf(iso, cfg).slice(0, 7);
}

export function todayKey(cfg: Settings): string {
  return dayKeyOf(new Date().toISOString(), cfg);
}

export function thisMonthKey(cfg: Settings): string {
  return monthKeyOf(new Date().toISOString(), cfg);
}

export function currentShift(cfg: Settings): "matin" | "soir" {
  const now = new Date();
  const h = now.getHours() + now.getMinutes() / 60;
  const m = hm(cfg.shiftMatin, 7);
  const s = hm(cfg.shiftSoir, 16);
  if (h >= m && h < s) return "matin";
  return "soir";
}

export function num(n: number): string {
  const r = Math.round(n * 100) / 100;
  const s =
    r === Math.floor(r)
      ? Math.floor(r).toLocaleString("en-US")
      : r.toLocaleString("en-US", { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  return s.replace(/,/g, " ");
}

export function money(n: number, currency: string): string {
  return `${num(n)} ${currency}`;
}

export function fmtTime(iso: string): string {
  const d = new Date(iso);
  return `${String(d.getHours()).padStart(2, "0")}:${String(d.getMinutes()).padStart(2, "0")}`;
}

export function fmtDateTime(iso: string): string {
  const d = new Date(iso);
  return `${String(d.getDate()).padStart(2, "0")}/${String(d.getMonth() + 1).padStart(2, "0")}/${d.getFullYear()} ${fmtTime(iso)}`;
}

export function parsePrice(s: string): number {
  if (s == null) return -1;
  const cleaned = s.trim().replace(/[\s\u00a0\u202f]/g, "").replace(",", ".");
  const d = parseFloat(cleaned);
  if (Number.isNaN(d) || d < 0) return -1;
  return d;
}
