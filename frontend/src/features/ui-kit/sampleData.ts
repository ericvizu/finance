import type { ComboOption } from "../../components/ui/ComboBox";

// Dados de exemplo da vitrine (mesmos do mockup v6)
const GROUPS: { name: string; color: string; subs: [string, string[]][] }[] = [
  {
    name: "Comida",
    color: "#d1495b",
    subs: [
      ["Delivery e restaurante", ["ifood"]],
      ["Mercado", []],
      ["Energético", ["monster"]],
      ["Pão de queijo", ["pdq", "pao de queijo", "p. queijo", "queijinho", "pão q", "pdqs", "pq", "pao queijo"]],
    ],
  },
  {
    name: "Casa e família",
    color: "#e9a23b",
    subs: [
      ["Casa", []],
      ["Remédio da mãe", ["remedio"]],
      ["Celular da mãe", ["vivo"]],
    ],
  },
  { name: "Educação", color: "#5b6ee1", subs: [["Faculdade", ["facul"]]] },
  {
    name: "Lazer",
    color: "#8e6cc4",
    subs: [
      ["Jogos", ["steam", "psn"]],
      ["Streaming", ["spotify"]],
    ],
  },
  {
    name: "Saúde",
    color: "#2a9d8f",
    subs: [
      ["Academia", []],
      ["Cuidados pessoais", ["manual"]],
    ],
  },
  { name: "Transporte", color: "#8d99ae", subs: [["Uber", ["99"]]] },
];

export const SAMPLE_CATEGORIES: ComboOption[] = GROUPS.flatMap((g) =>
  g.subs.map(([name, aliases]) => ({ id: name, name, group: g.name, color: g.color, aliases })),
);

export const SAMPLE_ACCOUNTS: ComboOption[] = [
  { id: "picpay", name: "Picpay", group: "Cartão" },
  { id: "nubank", name: "Nubank", group: "Cartão" },
  { id: "cc", name: "Conta corrente", group: "Conta" },
  { id: "carteira", name: "Carteira", group: "Dinheiro" },
  { id: "mae", name: "Mãe", group: "Pessoa" },
];
