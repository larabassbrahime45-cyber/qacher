import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from "react";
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

const STORAGE_KEY = "adalya-web-data-v2";
const SESSION_KEY = "adalya-web-session";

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

function loadData(): AppData {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (raw) {
      const parsed = JSON.parse(raw) as AppData;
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
  login: (userId: string, pin: string) => string | null;
  logout: () => void;
  completeSetup: (adminPin: string, caissierPin: string) => string | null;
  showToast: (msg: string) => void;
  saveData: (next: AppData) => void;
  updateSettings: (patch: Partial<Settings>) => void;
  setCart: (c: CartState | ((prev: CartState) => CartState)) => void;
  resetCart: () => void;
  saveOrder: (payNow: boolean) => string | null;
  payOrder: (orderId: string, paymentId: string) => string | null;
  cancelOrder: (orderId: string) => void;
  deleteOrder: (orderId: string) => void;
  defaultPaymentId: () => string;
  candidateServers: (locationId: string) => User[];
  backupJson: () => string;
  restoreJson: (json: string) => string | null;
}

const Ctx = createContext<StoreApi | null>(null);

export function StoreProvider({ children }: { children: ReactNode }) {
  const [data, setData] = useState<AppData>(() => loadData());
  const [session, setSession] = useState<User | null>(() => {
    try {
      const id = sessionStorage.getItem(SESSION_KEY);
      if (!id) return null;
      const d = loadData();
      return d.users.find((u) => u.id === id) ?? null;
    } catch {
      return null;
    }
  });
  const [page, setPage] = useState<PageKey>("caisse");
  const [cart, setCart] = useState<CartState>(emptyCart);
  const [toast, setToast] = useState("");

  const persist = useCallback((next: AppData) => {
    setData(next);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
  }, []);

  const showToast = useCallback((msg: string) => {
    setToast(msg);
  }, []);

  useEffect(() => {
    if (!toast) return;
    const t = window.setTimeout(() => setToast(""), 2200);
    return () => window.clearTimeout(t);
  }, [toast]);

  const saveData = useCallback(
    (next: AppData) => {
      persist(next);
    },
    [persist],
  );

  const updateSettings = useCallback(
    (patch: Partial<Settings>) => {
      persist({ ...data, settings: { ...data.settings, ...patch } });
    },
    [data, persist],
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
    (userId: string, pin: string) => {
      const u = data.users.find((x) => x.id === userId);
      if (!u || !u.pin || u.pin !== pin.trim()) return "bad_pin";
      if (u.role !== "admin" && u.role !== "caissier") return "bad_role";
      setSession(u);
      sessionStorage.setItem(SESSION_KEY, u.id);
      setPage("caisse");
      return null;
    },
    [data.users],
  );

  const completeSetup = useCallback(
    (adminPin: string, caissierPin: string) => {
      const a = adminPin.trim();
      const c = caissierPin.trim();
      if (a.length < 4 || a.length > 6 || !/^\d+$/.test(a)) return "bad_admin";
      if (c.length < 4 || c.length > 6 || !/^\d+$/.test(c)) return "bad_caissier";
      if (a === c) return "same";
      const users = data.users.map((u) => {
        if (u.role === "admin") return { ...u, pin: a };
        if (u.role === "caissier") return { ...u, pin: c };
        return u;
      });
      const admin = users.find((u) => u.role === "admin");
      persist({ ...data, users });
      if (admin) {
        setSession(admin);
        sessionStorage.setItem(SESSION_KEY, admin.id);
        setPage("caisse");
      }
      return null;
    },
    [data, persist],
  );

  const logout = useCallback(() => {
    setSession(null);
    sessionStorage.removeItem(SESSION_KEY);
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
      if (!session) return "no_session";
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
    [cart, data, defaultPaymentId, persist, session],
  );

  const payOrder = useCallback(
    (orderId: string, paymentId: string) => {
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
    [data, persist],
  );

  const cancelOrder = useCallback(
    (orderId: string) => {
      if (!session) return;
      const orders = data.orders.map((o) => {
        if (o.id !== orderId || o.status === "cancelled") return o;
        return {
          ...o,
          status: "cancelled" as const,
          cancelledAt: nowIso(),
          cancelledBy: session.name,
        };
      });
      persist({ ...data, orders });
    },
    [data, persist, session],
  );

  const deleteOrder = useCallback(
    (orderId: string) => {
      persist({ ...data, orders: data.orders.filter((o) => o.id !== orderId) });
    },
    [data, persist],
  );

  const backupJson = useCallback(() => {
    return JSON.stringify(
      {
        _app: "adalya",
        _date: nowIso(),
        _lang: data.settings.lang,
        categories: data.categories,
        products: data.products,
        payments: data.payments,
        locations: data.locations,
        users: data.users,
        orders: data.orders,
        settings: data.settings,
      },
      null,
      2,
    );
  }, [data]);

  const restoreJson = useCallback(
    (json: string) => {
      try {
        const d = JSON.parse(json);
        if (!d || d._app !== "adalya") return "bad_file";
        const next = normalizeData({
          users: d.users ?? data.users,
          categories: d.categories ?? data.categories,
          products: d.products ?? data.products,
          payments: d.payments ?? data.payments,
          locations: d.locations ?? data.locations,
          orders: d.orders ?? data.orders,
          settings: { ...data.settings, ...(d.settings ?? {}) },
        });
        if (d._lang === "ar" || d._lang === "fr") next.settings.lang = d._lang;
        persist(next);
        return null;
      } catch (e) {
        return e instanceof Error ? e.message : "error";
      }
    },
    [data, persist],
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
