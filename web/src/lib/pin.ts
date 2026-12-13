const PEPPER = "adalya-web-pin-v1";

/** SHA-256 hex of peppered PIN (never store raw digits). */
export async function hashPin(pin: string): Promise<string> {
  const data = new TextEncoder().encode(`${PEPPER}:${pin.trim()}`);
  const buf = await crypto.subtle.digest("SHA-256", data);
  return Array.from(new Uint8Array(buf))
    .map((b) => b.toString(16).padStart(2, "0"))
    .join("");
}

export function isHashedPin(value: string): boolean {
  return /^[a-f0-9]{64}$/i.test(value || "");
}

export function isPlainPin(value: string): boolean {
  return /^\d{4,6}$/.test(value || "");
}

/** Upgrade legacy plaintext PINs in place; leave empty or already-hashed alone. */
export async function hashUsersPins<T extends { pin: string }>(users: T[]): Promise<T[]> {
  const out: T[] = [];
  for (const u of users) {
    if (!u.pin || isHashedPin(u.pin)) {
      out.push(u);
      continue;
    }
    if (isPlainPin(u.pin)) {
      out.push({ ...u, pin: await hashPin(u.pin) });
      continue;
    }
    out.push(u);
  }
  return out;
}
