import type { AppData, Category, Location, Payment, Product, User } from "./types";
import { newId } from "./util";

export function createSeed(): AppData {
  const categories: Category[] = [
    { id: "c1", name: "Cafés Chauds" },
    { id: "c2", name: "Boissons Froides" },
    { id: "c3", name: "Jus Frais & Milkshakes" },
    { id: "c4", name: "Petit-Déjeuner" },
    { id: "c5", name: "Sandwichs · Tacos · Pizza" },
    { id: "c6", name: "Les Poulets" },
    { id: "c7", name: "Desserts" },
    { id: "c8", name: "Narguilé · Chicha" },
  ];

  const raw: [string, string, number, string][] = [
    ["101", "Espresso", 60, "c1"],
    ["102", "Nos-Nos", 60, "c1"],
    ["103", "Café au Lait", 60, "c1"],
    ["104", "Cappuccino", 70, "c1"],
    ["105", "Séparé", 60, "c1"],
    ["106", "Lipton au Lait", 60, "c1"],
    ["107", "Lipton Citron", 60, "c1"],
    ["108", "Thé", 60, "c1"],
    ["201", "Eau Minérale", 20, "c2"],
    ["202", "Coca-Cola", 50, "c2"],
    ["203", "Sprite", 50, "c2"],
    ["204", "Hawai", 50, "c2"],
    ["205", "Double Seven", 50, "c2"],
    ["206", "Zrik", 50, "c2"],
    ["301", "Jus d'Avocat", 150, "c3"],
    ["302", "Jus d'Orange", 150, "c3"],
    ["303", "Cocktail de Fruits", 150, "c3"],
    ["304", "Mojito", 150, "c3"],
    ["305", "Milkshake Fraise", 150, "c3"],
    ["306", "Milkshake Banane", 150, "c3"],
    ["307", "Milkshake Chocolat", 150, "c3"],
    ["308", "Milkshake Mangue", 150, "c3"],
    ["401", "Petit-Déjeuner Classique", 160, "c4"],
    ["402", "Petit-Déjeuner Adalya", 260, "c4"],
    ["501", "Sandwich Poulet", 120, "c5"],
    ["502", "Sandwich Viande", 120, "c5"],
    ["503", "Sandwich Poulet Spécial", 150, "c5"],
    ["504", "Sandwich Viande Spécial", 150, "c5"],
    ["505", "Tacos Poulet", 150, "c5"],
    ["506", "Tacos Viande", 150, "c5"],
    ["507", "Pizza Poulet", 200, "c5"],
    ["508", "Pizza Viande", 200, "c5"],
    ["509", "Pizza Margarita", 150, "c5"],
    ["601", "1/4 Poulet", 150, "c6"],
    ["602", "1/2 Poulet", 250, "c6"],
    ["603", "Poulet Entier", 500, "c6"],
    ["701", "Crêpe Nutella", 50, "c7"],
    ["702", "Crêpe Banane", 100, "c7"],
    ["801", "Chicha Pomme", 100, "c8"],
    ["802", "Chicha Mangue", 100, "c8"],
    ["803", "Chicha Miamor", 100, "c8"],
    ["804", "Chicha Ma Love", 100, "c8"],
    ["805", "Chicha Hawai", 100, "c8"],
    ["806", "Chicha Cheikh Moni", 100, "c8"],
    ["807", "Chicha Lady Clair", 100, "c8"],
    ["808", "Chicha Max (menthe)", 100, "c8"],
    ["809", "Chicha Mix Pomme-Menthe", 100, "c8"],
    ["810", "Chicha Double Melon", 100, "c8"],
  ];

  const products: Product[] = raw.map(([code, name, price, catId]) => ({
    id: `p${code}`,
    code,
    name,
    price,
    catId,
    active: true,
    avail: "all",
  }));

  const payments: Payment[] = ["Espèces", "Bankily", "Masrvi", "Sedad"].map((name) => ({
    id: newId(),
    name,
    active: true,
  }));

  const l1: Location = { id: newId(), name: "VIP", prices: {} };
  const l2: Location = { id: newId(), name: "Terrasse", prices: {} };
  const l3: Location = { id: newId(), name: "Intérieur", prices: {} };
  const locations = [l1, l2, l3];

  // PINs are empty until the owner chooses them on first launch (no defaults in the bundle).
  const users: User[] = [
    { id: newId(), name: "admin", role: "admin", pin: "", shift: "", locationIds: [] },
    { id: newId(), name: "Caissier", role: "caissier", pin: "", shift: "", locationIds: [] },
    {
      id: newId(),
      name: "Serveur Matin",
      role: "serveur",
      pin: "",
      shift: "matin",
      locationIds: [l1.id, l2.id],
    },
    {
      id: newId(),
      name: "Serveur Soir",
      role: "serveur",
      pin: "",
      shift: "soir",
      locationIds: [l2.id, l3.id],
    },
  ];

  return {
    users,
    categories,
    products,
    payments,
    locations,
    orders: [],
    settings: {
      restaurant: "Adalya",
      currency: "MRU",
      shiftMatin: "07:00",
      shiftSoir: "16:00",
      shiftEnd: "01:00",
      printerName: "",
      lang: "ar",
      copiesBon: 1,
      copiesRecu: 1,
    },
  };
}
