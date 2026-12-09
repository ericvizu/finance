import { addDays, toIsoDate } from "../../lib/date";
import { normalizeSearch } from "../../lib/text";
import type { EntryType } from "./transactionsApi";

// O que o lançamento rápido entende de um texto como "pdq 7 picpay" ou "uber 22,10 nubank ontem"

export interface ParserCategory {
  id: string;
  name: string;
  type: EntryType;
  aliases: readonly string[];
}

export interface ParserAccount {
  id: string;
  name: string;
}

// Item de uma compra mista escrita depois do "=" ("10 monster + 5 pdq")
export interface ParsedItem {
  categoryId: string | null;
  /** Centavos */
  amount: number | null;
  description: string;
}

export interface ParsedQuick {
  type: EntryType | null;
  /** Centavos */
  amount: number | null;
  categoryId: string | null;
  accountId: string | null;
  date: string | null;
  description: string;
  /** Itens escritos depois do "="; null = lançamento comum */
  items: ParsedItem[] | null;
}

// Palavras de enfeite em volta do valor ("15 reais", "15 conto")
const FILLERS = new Set(["reais", "real", "conto", "contos", "pila", "pilas", "r$"]);

interface Token {
  raw: string;
  norm: string;
}

const tokenize = (text: string): Token[] =>
  text
    .split(/\s+/)
    .filter(Boolean)
    .map((raw) => ({ raw, norm: normalizeSearch(raw) }));

// Frase (nome ou apelido) que aparece inteira e seguida nos tokens; a mais longa vence.
// "pao de queijo 7" acha Pão de queijo; "pao de 7 queijo" não.
function findPhrase<T>(tokens: Token[], candidates: { phrase: string; value: T }[]) {
  let best: { start: number; length: number; chars: number; value: T } | null = null;
  for (const { phrase, value } of candidates) {
    const words = normalizeSearch(phrase).split(" ").filter(Boolean);
    if (words.length === 0 || words.length > tokens.length) continue;
    const chars = words.join(" ").length;
    for (let start = 0; start + words.length <= tokens.length; start++) {
      if (words.every((w, i) => tokens[start + i].norm === w)) {
        if (!best || words.length > best.length || (words.length === best.length && chars > best.chars)) {
          best = { start, length: words.length, chars, value };
        }
        break;
      }
    }
  }
  return best;
}

const remove = (tokens: Token[], start: number, length: number) => [
  ...tokens.slice(0, start),
  ...tokens.slice(start + length),
];

// "7", "7,5", "7,50", "7.50", "1.234,56", "r$7" → centavos
export function parseAmount(text: string): number | null {
  const t = text.toLowerCase().replace(/^r\$/, "");
  let match = /^(\d{1,3}(?:\.\d{3})+|\d+)(?:,(\d{1,2}))?$/.exec(t);
  if (match) {
    const reais = Number(match[1].replace(/\./g, ""));
    const cents = match[2] ? Number(match[2].padEnd(2, "0")) : 0;
    return reais * 100 + cents;
  }
  match = /^(\d+)\.(\d{1,2})$/.exec(t);
  if (match) return Number(match[1]) * 100 + Number(match[2].padEnd(2, "0"));
  return null;
}

// "hoje", "ontem", "anteontem", "15/03", "15/03/2026" → ISO
function parseDateWord(word: string, today: string): string | null {
  if (word === "hoje") return today;
  if (word === "ontem") return addDays(today, -1);
  if (word === "anteontem") return addDays(today, -2);
  const match = /^(\d{1,2})\/(\d{1,2})(?:\/(\d{4}))?$/.exec(word);
  if (!match) return null;
  const [day, month] = [Number(match[1]), Number(match[2])];
  const year = match[3] ? Number(match[3]) : Number(today.slice(0, 4));
  if (month < 1 || month > 12 || day < 1 || day > new Date(year, month, 0).getDate()) return null;
  return toIsoDate(year, month, day);
}

// Um item: valor, categoria (nome ou apelido) e o resto vira a descrição do item, em qualquer ordem
function parseItem(text: string, categories: readonly ParserCategory[]): ParsedItem {
  let tokens = tokenize(text);
  const category = findPhrase(
    tokens,
    categories
      .filter((c) => c.type === "Expense")
      .flatMap((c) => [c.name, ...c.aliases].map((phrase) => ({ phrase, value: c }))),
  );
  if (category) tokens = remove(tokens, category.start, category.length);
  let amount: number | null = null;
  const rest: Token[] = [];
  for (const token of tokens) {
    if (amount === null) {
      const parsed = parseAmount(token.norm);
      if (parsed !== null) {
        amount = parsed;
        continue;
      }
    }
    if (!FILLERS.has(token.norm)) rest.push(token);
  }
  return { categoryId: category?.value.id ?? null, amount, description: rest.map((t) => t.raw).join(" ") };
}

// "15 comida picpay = 10 monster + 5 pdq": antes do "=", o lançamento (total, conta, data, descrição);
// depois, os itens separados por "+". Sem total, vale a soma dos itens. Uma categoria escrita antes do "="
// vira a descrição e vale para os itens que não têm a sua ("10 bebidas picpay = 5 coca + 5 monster": os dois
// itens em Bebidas, com as descrições "coca" e "monster").
export function parseQuick(
  text: string,
  categories: readonly ParserCategory[],
  accounts: readonly ParserAccount[],
  today: string,
): ParsedQuick {
  const split = text.indexOf("=");
  if (split < 0) return parseSingle(text, categories, accounts, today);

  const head = parseSingle(text.slice(0, split), categories, accounts, today);
  const items = text
    .slice(split + 1)
    .split("+")
    .map((part) => part.trim())
    .filter(Boolean)
    .map((part) => parseItem(part, categories));
  const headCategory = categories.find((c) => c.id === head.categoryId);
  const inherited = headCategory?.type === "Expense" ? headCategory.id : null;
  for (const item of items) item.categoryId ??= inherited;
  const itemsTotal = items.every((i) => i.amount !== null) ? items.reduce((sum, i) => sum + (i.amount ?? 0), 0) : null;

  return {
    type: "Expense",
    amount: head.amount ?? (items.length ? itemsTotal : null),
    categoryId: null,
    accountId: head.accountId,
    date: head.date,
    description: head.description || headCategory?.name || "",
    items,
  };
}

function parseSingle(
  text: string,
  categories: readonly ParserCategory[],
  accounts: readonly ParserAccount[],
  today: string,
): ParsedQuick {
  let tokens = tokenize(text);

  // Categoria: nome ou apelido, inteiro e seguido; o mais longo vence
  const category = findPhrase(
    tokens,
    categories.flatMap((c) => [c.name, ...c.aliases].map((phrase) => ({ phrase, value: c }))),
  );
  if (category) tokens = remove(tokens, category.start, category.length);

  // Conta: pelo nome, do mesmo jeito
  const account = findPhrase(
    tokens,
    accounts.map((a) => ({ phrase: a.name, value: a })),
  );
  if (account) tokens = remove(tokens, account.start, account.length);

  // Data e valor: o primeiro de cada
  let date: string | null = null;
  let amount: number | null = null;
  const rest: Token[] = [];
  for (const token of tokens) {
    if (date === null) {
      const parsed = parseDateWord(token.norm, today);
      if (parsed) {
        date = parsed;
        continue;
      }
    }
    if (amount === null) {
      const parsed = parseAmount(token.norm);
      if (parsed !== null) {
        amount = parsed;
        continue;
      }
    }
    if (FILLERS.has(token.norm)) continue;
    rest.push(token);
  }

  // O que sobrou é a descrição; sem sobra, vale o nome da categoria ("pdq 7" → "Pão de queijo")
  const description = rest.map((t) => t.raw).join(" ") || (category ? category.value.name : "");

  return {
    type: category ? category.value.type : null,
    amount,
    categoryId: category?.value.id ?? null,
    accountId: account?.value.id ?? null,
    date,
    description,
    items: null,
  };
}
