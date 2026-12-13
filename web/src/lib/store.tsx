import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from "react";
import { hashPin, hashUsersPins, isHashedPin, isPlainPin } from "./pin";
import { createSeed } from "./seed";
import type {
  AppData,
  CartState,
  Order,
  OrderItem,
  PageKey,
  Settings,
  User,
} from "./types";
import { currentShift, newId, nowIso } from "./util";

const STORAGE_KEY = "adalya-web-data-v3";

function normalizeData(parsed: AppData): AppData {
  return {
    ...parsed,
    locations: (parsed.locations || []).map((l) => ({
      id: l.id,
      name: l.name,
      prices: l.prices && typeof l.prices === "object" ? { ...l.prices } : {},
    })),
    orders: (parsed.orders || []).map((o) => {
      const { table: _table, ...rest } = o as typeof o & { table?: unknown };
      void _table;
      return rest;
    }),
  };
}

function loadDataSync(): AppData {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (raw) {
      const parsed = JSON.parse(raw) as AppData;
      if (parsed?.users?.length) return normalizeData(parsed);
    }
    // migrate v2 → v3 once
    const legacy = localStorage.getItem("adalya-web-data-v2");
    if (legacy) {
      const parsed = JSON.parse(legacy) as AppData;
      if (parsed?.users?.length) return normalizeData(parsed);
    }
  } catch {
    /* ignore */
  }
  const seed = createSeed();
  localStorage.setItem(STORAGE_KEY, JSON.stringify(seed));
  return seed;
}

function emptyCart(): CartState {
  return {
    items: [],
    locationId: "",
    serverId: "",
    serverName: "",
    paymentId: "",
    editId: "",
    returnPage: "",
  };
}

interface StoreApi {
  data: AppData;
  session: User | null;
  page: PageKey;
  cart: CartState;
  toast: string;
  needsSetup: boolean;
  setPage: (p: PageKey) => void;
  setLang: (lang: "fr" | "ar") => void;
  login: (userId: string, pin: string) => Promise<string | null>;
  logout: () => void;
  completeSetup: (adminPin: string, caissierPin: string) => Promise<string | null>;
  showToast: (msg: string) => void;
  saveData: (next: AppData) => Promise<string | null>;
  updateSettings: (patch: Partial<Settings>) => string | null;
  setCart: (c: CartState | ((prev: CartState) => CartState)) => void;
  resetCart: () => void;
  saveOrder: (payNow: boolean) => string | null;
  payOrder: (orderId: string, paymentId: string) => string | null;
  cancelOrder: (orderId: string) => string | null;
  deleteOrder: (orderId: string) => string | null;
  defaultPaymentId: () => string;
  candidateServers: (locationId: string) => User[];
  backupJson: () => string;
  restoreJson: (json: string) => Promise<string | null>;
}

const Ctx = createContext<StoreApi | null>(null);

export function StoreProvider({ children }: { children: ReactNode }) {
  const [data, setData] = useState<AppData>(() => loadDataSync());
  // Session is memory-only: refresh always requires PIN again.
  const [session, setSession] = useState<User | null>(null);
  const [page, setPage] = useState<PageKey>("caisse");
  const [cart, setCart] = useState<CartState>(emptyCart);
  const [toast, setToast] = useState("");

  // One-time: hash any legacy plaintext PINs then drop old session keys.
  useEffect(() => {
    try {
      sessionStorage.removeItem("adalya-web-session");
    } catch {
      /* ignore */
    }
    let cancelled = false;
    (async () => {
      const users = await hashUsersPins(data.users);
      if (cancelled) return;
      const changed = users.some((u, i) => u.pin !== data.users[i]?.pin);
      if (!changed) return;
      const next = { ...data, users };
      setData(next);
      localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
      localStorage.removeItem("adalya-web-data-v2");
    })();
    return () => {
      cancelled = true;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps -- run once on mount for migration
  }, []);

  const persist = useCallback((next: AppData) => {
    setData(next);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
  }, []);

  const requireSession = useCallback((): User | null => session, [session]);
  const requireAdmin = useCallback((): User | null => {
    if (!session || session.role !== "admin") return null;
    return session;
  }, [session]);

  const showToast = useCallback((msg: string) => {
    setToast(msg);
  }, []);

  useEffect(() => {
    if (!toast) return;
    const t = window.setTimeout(() => setToast(""), 2200);
    return () => window.clearTimeout(t);
  }, [toast]);

  const saveData = useCallback(
    async (next: AppData) => {
      if (!requireAdmin()) return "forbidden";
      const users = await hashUsersPins(next.users);
      persist({ ...next, users });
      return null;
    },
    [persist, requireAdmin],
  );

  const updateSettings = useCallback(
    (patch: Partial<Settings>) => {
      const keys = Object.keys(patch);
      const langOnly = keys.length === 1 && keys[0] === "lang";
      // Language can change on login/setup screens; other settings need admin.
      if (!langOnly && !requireAdmin()) return "forbidden";
      persist({ ...data, settings: { ...data.settings, ...patch } });
      return null;
    },
    [data, persist, requireAdmin],
  );

  const setLang = useCallback(
    (lang: "fr" | "ar") => {
      persist({ ...data, settings: { ...data.settings, lang } });
    },
    [data, persist],
  );

  const needsSetup = useMemo(() => {
    const admin = data.users.find((u) => u.role === "admin");
    const caiss = data.users.find((u) => u.role === "caissier");
    return !admin?.pin || !caiss?.pin;
  }, [data.users]);

  const login = useCallback(
    async (userId: string, pin: string) => {
      const u = data.users.find((x) => x.id === userId);
      if (!u || !u.pin) return "bad_pin";
      if (u.role !== "admin" && u.role !== "caissier") return "bad_role";
      const trimmed = pin.trim();
      let ok = false;
      if (isHashedPin(u.pin)) {
        ok = (await hashPin(trimmed)) === u.pin;
      } else if (isPlainPin(u.pin)) {
        ok = u.pin === trimmed;
        if (ok) {
          const users = await hashUsersPins(
            data.users.map((x) => (x.id === u.id ? { ...x, pin: trimmed } : x)),
          );
          persist({ ...data, users });
        }
      }
      if (!ok) return "bad_pin";
      setSession({ id: u.id, name: u.name, role: u.role, pin: "", shift: u.shift, locationIds: u.locationIds });
      setPage("caisse");
      return null;
    },
    [data, persist],
  );

  const completeSetup = useCallback(
    async (adminPin: string, caissierPin: string) => {
      const a = adminPin.trim();
      const c = caissierPin.trim();
      if (!isPlainPin(a)) return "bad_admin";
      if (!isPlainPin(c)) return "bad_caissier";
      if (a === c) return "same";
      const aHash = await hashPin(a);
      const cHash = await hashPin(c);
      const users = data.users.map((u) => {
        if (u.role === "admin") return { ...u, pin: aHash };
        if (u.role === "caissier") return { ...u, pin: cHash };
        return u;
      });
      const admin = users.find((u) => u.role === "admin");
      persist({ ...data, users });
      if (admin) {
        setSession({ ...admin, pin: "" });
        setPage("caisse");
      }
      return null;
    },
    [data, persist],
  );

  const logout = useCallback(() => {
    setSession(null);
    setCart(emptyCart());
  }, []);

  const resetCart = useCallback(() => setCart(emptyCart()), []);

  const defaultPaymentId = useCallback(() => {
    const esp = data.payments.find(
      (p) => p.active && p.name.trim().toLowerCase().startsWith("esp"),
    );
    if (esp) return esp.id;
    return data.payments.find((p) => p.active)?.id ?? "";
  }, [data.payments]);

  const candidateServers = useCallback(
    (locationId: string) => {
      const shift = currentShift(data.settings);
      return data.users.filter((u) => {
        if (u.role !== "serveur") return false;
        if (!u.locationIds.includes(locationId)) return false;
        return u.shift === shift || u.shift === "all" || u.shift === "";
      });
    },
    [data.settings, data.users],
  );

  const saveOrder = useCallback(
    (payNow: boolean) => {
      if (!requireSession()) return "no_session";
      if (!cart.locationId) return "no_place";
      if (cart.items.length === 0) return "empty";
      if (!cart.serverId) return "no_server";

      const loc = data.locations.find((l) => l.id === cart.locationId);
      if (!loc) return "no_place";

      let paymentId = cart.paymentId || defaultPaymentId();
      let paymentName = data.payments.find((p) => p.id === paymentId)?.name ?? "";

      if (payNow) {
        if (!paymentId) return "no_payment";
      } else {
        paymentId = "";
        paymentName = "";
      }

      const total = cart.items.reduce((s, i) => s + i.price * i.qty, 0);
      const items: OrderItem[] = cart.items.map((i) => ({ ...i }));
      const shift = currentShift(data.settings);

      let orders = [...data.orders];
      if (cart.editId) {
        const idx = orders.findIndex((o) => o.id === cart.editId);
        if (idx < 0) return "not_found";
        const prev = orders[idx];
        if (prev.status !== "open") return "not_open";
        const updated: Order = {
          ...prev,
          locationId: loc.id,
          locationName: loc.name,
          serverId: cart.serverId,
          serverName: cart.serverName,
          shift,
          items,
          total,
          paymentId: payNow ? paymentId : prev.paymentId,
          paymentName: payNow ? paymentName : prev.paymentName,
          status: payNow ? "paid" : "open",
          paidAt: payNow ? nowIso() : prev.paidAt,
        };
        orders[idx] = updated;
      } else {
        const order: Order = {
          id: newId(),
          dateISO: nowIso(),
          locationId: loc.id,
          locationName: loc.name,
          serverId: cart.serverId,
          serverName: cart.serverName,
          shift,
          items,
          total,
          paymentId,
          paymentName,
          status: payNow ? "paid" : "open",
          paidAt: payNow ? nowIso() : null,
        };
        orders = [order, ...orders];
      }

      persist({ ...data, orders });
      const ret = cart.returnPage || "caisse";
      setCart(emptyCart());
      setPage(ret as PageKey);
      return null;
    },
    [cart, data, defaultPaymentId, persist, requireSession],
  );

  const payOrder = useCallback(
    (orderId: string, paymentId: string) => {
      if (!requireSession()) return "no_session";
      const pay = data.payments.find((p) => p.id === paymentId && p.active);
      if (!pay) return "no_payment";
      const orders = data.orders.map((o) => {
        if (o.id !== orderId || o.status !== "open") return o;
        return {
          ...o,
          status: "paid" as const,
          paymentId: pay.id,
          paymentName: pay.name,
          paidAt: nowIso(),
        };
      });
      persist({ ...data, orders });
      return null;
    },
    [data, persist, requireSession],
  );

  const cancelOrder = useCallback(
    (orderId: string) => {
      const admin = requireAdmin();
      if (!admin) return "forbidden";
      const orders = data.orders.map((o) => {
        if (o.id !== orderId || o.status === "cancelled") return o;
        return {
          ...o,
          status: "cancelled" as const,
          cancelledAt: nowIso(),
          cancelledBy: admin.name,
        };
      });
      persist({ ...data, orders });
      return null;
    },
    [data, persist, requireAdmin],
  );

  const deleteOrder = useCallback(
    (orderId: string) => {
      if (!requireAdmin()) return "forbidden";
      persist({ ...data, orders: data.orders.filter((o) => o.id !== orderId) });
      return null;
    },
    [data, persist, requireAdmin],
  );

  const backupJson = useCallback(() => {
    // Export pin hashes only (never plaintext). Session never included.
    const users = data.users.map((u) => ({
      ...u,
      pin: isHashedPin(u.pin) ? u.pin : u.pin ? "[redacted]" : "",
    }));
    return JSON.stringify(
      {
        _app: "adalya",
        _date: nowIso(),
        _lang: data.settings.lang,
        categories: data.categories,
        products: data.products,
        payments: data.payments,
        locations: data.locations,
        users,
        orders: data.orders,
        settings: data.settings,
      },
      null,
      2,
    );
  }, [data]);

  const restoreJson = useCallback(
    async (json: string) => {
      if (!requireAdmin()) return "forbidden";
      try {
        const d = JSON.parse(json);
        if (!d || d._app !== "adalya") return "bad_file";
        let users = (d.users ?? data.users) as User[];
        users = await hashUsersPins(users);
        users = users.map((u) =>
          u.pin === "[redacted]" ? { ...u, pin: data.users.find((x) => x.id === u.id)?.pin || "" } : u,
        );
        const next = normalizeData({
          users,
          categories: d.categories ?? data.categories,
          products: d.products ?? data.products,
          payments: d.payments ?? data.payments,
          locations: d.locations ?? data.locations,
          orders: d.orders ?? data.orders,
          settings: { ...data.settings, ...(d.settings ?? {}) },
        });
        if (d._lang === "ar" || d._lang === "fr") next.settings.lang = d._lang;
        persist(next);
        setSession(null);
        return null;
      } catch (e) {
        return e instanceof Error ? e.message : "error";
      }
    },
    [data, persist, requireAdmin],
  );

  const api = useMemo<StoreApi>(
    () => ({
      data,
      session,
      page,
      cart,
      toast,
      needsSetup,
      setPage,
      setLang,
      login,
      logout,
      completeSetup,
      showToast,
      saveData,
      updateSettings,
      setCart,
      resetCart,
      saveOrder,
      payOrder,
      cancelOrder,
      deleteOrder,
      defaultPaymentId,
      candidateServers,
      backupJson,
      restoreJson,
    }),
    [
      data,
      session,
      page,
      cart,
      needsSetup,
      toast,
      setLang,
      login,
      logout,
      completeSetup,
      showToast,
      saveData,
      updateSettings,
      resetCart,
      saveOrder,
      payOrder,
      cancelOrder,
      deleteOrder,
      defaultPaymentId,
      candidateServers,
      backupJson,
      restoreJson,
    ],
  );

  return <Ctx.Provider value={api}>{children}</Ctx.Provider>;
}

export function useStore(): StoreApi {
  const ctx = useContext(Ctx);
  if (!ctx) throw new Error("useStore outside provider");
  return ctx;
}
