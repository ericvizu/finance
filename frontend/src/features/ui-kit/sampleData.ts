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

export interface SampleTransaction {
  id: string;
  date: string;
  description: string;
  categoryId: string;
  accountId: string;
  /** Centavos: negativo = despesa, positivo = receita */
  cents: number;
}

export const SAMPLE_TRANSACTIONS: SampleTransaction[] = [
  {
    id: "t1",
    date: "2026-11-30",
    description: "Pão de queijo",
    categoryId: "Pão de queijo",
    accountId: "picpay",
    cents: -525,
  },
  {
    id: "t2",
    date: "2026-11-29",
    description: "Mercado do mês",
    categoryId: "Mercado",
    accountId: "picpay",
    cents: -19292,
  },
  {
    id: "t3",
    date: "2026-11-28",
    description: "Steam — jogo em promoção",
    categoryId: "Jogos",
    accountId: "nubank",
    cents: -8999,
  },
  {
    id: "t4",
    date: "2026-11-27",
    description: "Uber para o trabalho",
    categoryId: "Uber",
    accountId: "picpay",
    cents: -2210,
  },
  { id: "t5", date: "2026-11-25", description: "Monster", categoryId: "Energético", accountId: "picpay", cents: -1199 },
  {
    id: "t6",
    date: "2026-11-20",
    description: "Remédio da mãe (farmácia do bairro com nome comprido)",
    categoryId: "Remédio da mãe",
    accountId: "cc",
    cents: -13264,
  },
  {
    id: "t7",
    date: "2026-11-05",
    description: "Estorno de corrida",
    categoryId: "Uber",
    accountId: "picpay",
    cents: 2210,
  },
  { id: "t8", date: "2026-11-02", description: "Spotify", categoryId: "Streaming", accountId: "nubank", cents: -2990 },
];
