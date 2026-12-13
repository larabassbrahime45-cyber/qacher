export type Role = "admin" | "caissier" | "serveur";
export type Shift = "matin" | "soir" | "all" | "";
export type Avail = "all" | "matin" | "soir";
export type OrderStatus = "open" | "paid" | "cancelled";

export interface User {
  id: string;
  name: string;
  role: Role;
  pin: string;
  shift: Shift;
  locationIds: string[];
}

export interface Category {
  id: string;
  name: string;
}

export interface Product {
  id: string;
  code: string;
  name: string;
  price: number;
  catId: string;
  active: boolean;
  avail: Avail;
}

export interface Payment {
  id: string;
  name: string;
  active: boolean;
}

export interface Location {
  id: string;
  name: string;
  /** Prix par produit (id produit → prix) définis par le propriétaire pour ce lieu. */
  prices: Record<string, number>;
}

export interface OrderItem {
  productId: string;
  name: string;
  price: number;
  qty: number;
}

export interface Order {
  id: string;
  dateISO: string;
  locationId: string;
  locationName: string;
  serverId: string;
  serverName: string;
  shift: string;
  items: OrderItem[];
  total: number;
  paymentId: string;
  paymentName: string;
  status: OrderStatus;
  paidAt: string | null;
  cancelledAt?: string;
  cancelledBy?: string;
}

export interface Settings {
  restaurant: string;
  currency: string;
  shiftMatin: string;
  shiftSoir: string;
  shiftEnd: string;
  printerName: string;
  lang: "fr" | "ar";
  copiesBon: number;
  copiesRecu: number;
}

export interface AppData {
  users: User[];
  categories: Category[];
  products: Product[];
  payments: Payment[];
  locations: Location[];
  orders: Order[];
  settings: Settings;
}

export interface CartState {
  items: OrderItem[];
  locationId: string;
  serverId: string;
  serverName: string;
  paymentId: string;
  editId: string;
  returnPage: string;
}

export type PageKey =
  | "caisse"
  | "nouvelle"
  | "rapports"
  | "produits"
  | "paiements"
  | "serveurs"
  | "lieux"
  | "parametres";
