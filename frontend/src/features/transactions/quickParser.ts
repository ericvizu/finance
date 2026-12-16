import { addDays, toIsoDate } from "../../lib/date";
import { normalizeSearch } from "../../lib/text";
import type { EntryType } from "./transactionsApi";

// O que o lançamento rápido entende de um texto como "pdq 7 picpay" ou "uber 22,10 nubank ontem"
// As mesmas regras estão no servidor, para o bot do Telegram (backend: Features/QuickEntry/QuickEntryParser.cs,
// com os testes): uma mudança aqui vai para lá também

export interface ParserCategory {
  id: string;
  name: string;
  type: EntryType;
  aliases: readonly string[];
}

// Marcador (Coca, Monster): o que foi comprado. Sem categoria escrita, vale a categoria padrão dele
export interface ParserTag {
  id: string;
  name: string;
  aliases: readonly string[];
  defaultCategoryId: string | null;
}

export interface ParserAccount {
  id: string;
  name: string;
}

// Item de uma compra mista escrita depois do "=" ("10 monster + 5 pdq")
export interface ParsedItem {
  categoryId: string | null;
  tagId: string | null;
  /** Centavos */
  amount: number | null;
  description: string;
  /** "2*coca": quantas unidades; null = não escrita (vale 1) */
  quantity: number | null;
}

export interface ParsedQuick {
  type: EntryType | null;
  /** Centavos */
  amount: number | null;
  categoryId: string | null;
  /** Só despesa sem itens (numa compra mista, cada item tem o seu) */
  tagId: string | null;
  accountId: string | null;
  date: string | null;
  description: string;
  /** Itens escritos depois do "="; null = lançamento comum */
  items: ParsedItem[] | null;
  /** "3*pdq": quantas unidades (só despesa sem itens; numa compra mista, cada item tem a sua); null = não escrita */
  quantity: number | null;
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

type Hit = { kind: "category"; value: ParserCategory } | { kind: "tag"; value: ParserTag };

// Categoria e marcador escritos no texto ("5 coca delivery": Coca e Delivery). A frase mais longa entre os dois
// vence primeiro (um apelido de marcador não come metade do nome de uma categoria); depois, o outro tipo no que sobrou
function findCategoryAndTag(tokens: Token[], categories: readonly ParserCategory[], tags: readonly ParserTag[]) {
  const categoryPhrases = categories.flatMap((c) =>
    [c.name, ...c.aliases].map((phrase) => ({ phrase, value: { kind: "category", value: c } as Hit })),
  );
  const tagPhrases = tags.flatMap((t) =>
    [t.name, ...t.aliases].map((phrase) => ({ phrase, value: { kind: "tag", value: t } as Hit })),
  );
  let category: ParserCategory | null = null;
  let tag: ParserTag | null = null;
  const take = (hit: { start: number; length: number; value: Hit } | null) => {
    if (!hit) return;
    tokens = remove(tokens, hit.start, hit.length);
    if (hit.value.kind === "category") category = hit.value.value;
    else tag = hit.value.value;
  };
  const first = findPhrase(tokens, [...categoryPhrases, ...tagPhrases]);
  take(first);
  if (first) take(findPhrase(tokens, first.value.kind === "category" ? tagPhrases : categoryPhrases));
  return { category: category as ParserCategory | null, tag: tag as ParserTag | null, tokens };
}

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

// "3*pdq" (ou "3 * pdq", "3×pdq"): quantas unidades, de 1 a 999. Sai do texto antes de ler o resto
const QUANTITY = /(^|\s)([1-9]\d{0,2})\s*[*×]\s*/;
function takeQuantity(text: string): { quantity: number | null; text: string } {
  const match = QUANTITY.exec(text);
  if (!match) return { quantity: null, text };
  return {
    quantity: Number(match[2]),
    text: text.slice(0, match.index) + " " + text.slice(match.index + match[0].length),
  };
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

// Um item: valor, categoria e marcador (nome ou apelido) e o resto vira a descrição do item, em qualquer ordem.
// Categoria do item: a escrita nele, senão a padrão do marcador (a do "=" entra depois, em parseQuick)
function parseItem(raw: string, categories: readonly ParserCategory[], tags: readonly ParserTag[]): ParsedItem {
  const { quantity, text } = takeQuantity(raw);
  const found = findCategoryAndTag(
    tokenize(text),
    categories.filter((c) => c.type === "Expense"),
    tags,
  );
  const { category, tag, tokens } = found;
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
  return {
    categoryId: category?.id ?? tag?.defaultCategoryId ?? null,
    tagId: tag?.id ?? null,
    amount,
    description: rest.map((t) => t.raw).join(" "),
    quantity,
  };
}

// "15 comida picpay = 10 monster + 5 pdq": antes do "=", o lançamento (total, conta, data, descrição);
// depois, os itens separados por "+". Sem total, vale a soma dos itens. Uma categoria escrita antes do "="
// vira a descrição e vale para os itens que não têm a sua ("10 bebidas picpay = 5 coca + 5 monster": os dois
// itens em Bebidas, com as descrições "coca" e "monster"). Com marcadores, a categoria do item é a escrita nele,
// senão a padrão do marcador, senão a de antes do "=" ("15 comida picpay = 10 monster + 5 pdq": Monster em Bebidas).
export function parseQuick(
  text: string,
  categories: readonly ParserCategory[],
  accounts: readonly ParserAccount[],
  today: string,
  tags: readonly ParserTag[] = [],
): ParsedQuick {
  const split = text.indexOf("=");
  if (split < 0) return parseSingle(text, categories, accounts, tags, today).parsed;

  const { parsed: head, rest: headRest } = parseSingle(text.slice(0, split), categories, accounts, tags, today);
  const items = text
    .slice(split + 1)
    .split("+")
    .map((part) => part.trim())
    .filter(Boolean)
    .map((part) => parseItem(part, categories, tags));
  const headCategory = categories.find((c) => c.id === head.categoryId);
  const inherited = headCategory?.type === "Expense" ? headCategory.id : null;
  for (const item of items) item.categoryId ??= inherited;
  const itemsTotal = items.every((i) => i.amount !== null) ? items.reduce((sum, i) => sum + (i.amount ?? 0), 0) : null;

  // "5,75 pdq picpay = 3*pdq": um item só, com quantidade e sem valor, é quantos do lançamento, e não uma compra mista.
  // O marcador do item vale quando o lançamento não tem ("5,75 lanche picpay = 3*pdq")
  const only = items.length === 1 ? items[0] : null;
  if (only && only.amount === null && only.quantity !== null && head.type !== "Income") {
    const tagId = only.tagId ?? head.tagId;
    const categoryId = head.categoryId ?? only.categoryId;
    const description =
      headRest ||
      only.description ||
      tags.find((t) => t.id === tagId)?.name ||
      categories.find((c) => c.id === categoryId)?.name ||
      "";
    return { ...head, type: "Expense", categoryId, tagId, description, items: null, quantity: only.quantity };
  }

  return {
    type: "Expense",
    amount: head.amount ?? (items.length ? itemsTotal : null),
    categoryId: null,
    tagId: null,
    accountId: head.accountId,
    date: head.date,
    description: head.description || headCategory?.name || "",
    items,
    quantity: null,
  };
}

// O lançamento, e o que sobrou do texto como descrição (antes de cair no nome do marcador ou da categoria)
function parseSingle(
  raw: string,
  categories: readonly ParserCategory[],
  accounts: readonly ParserAccount[],
  tags: readonly ParserTag[],
  today: string,
): { parsed: ParsedQuick; rest: string } {
  const { quantity, text } = takeQuantity(raw);
  // Categoria e marcador: nome ou apelido, inteiro e seguido; o mais longo vence
  const found = findCategoryAndTag(tokenize(text), categories, tags);
  const category = found.category;
  let tokens = found.tokens;
  // Marcador é só de despesa: com uma categoria de receita escrita, ele não vale
  const tag = category && category.type !== "Expense" ? null : found.tag;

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

  // O que sobrou é a descrição; sem sobra, vale o nome do marcador ou o da categoria ("pdq 7" → "Pão de queijo")
  const restText = rest.map((t) => t.raw).join(" ");
  const description = restText || tag?.name || category?.name || "";
  const type: EntryType | null = category ? category.type : tag ? "Expense" : null;

  const parsed: ParsedQuick = {
    type,
    amount,
    // A escrita vence; sem ela, a padrão do marcador ("5 coca" → Bebidas, "5 coca delivery" → Delivery)
    categoryId: category?.id ?? tag?.defaultCategoryId ?? null,
    tagId: tag?.id ?? null,
    accountId: account?.value.id ?? null,
    date,
    description,
    items: null,
    // Quantidade é do que foi comprado: não vale numa receita
    quantity: type === "Income" ? null : quantity,
  };
  return { parsed, rest: restText };
}
