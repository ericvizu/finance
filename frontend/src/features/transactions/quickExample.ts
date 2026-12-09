import { addDays, todayIso } from "../../lib/date";
import { useRecurringExpenses } from "../recurring-expenses/recurringExpensesApi";
import { parseQuick, type ParserAccount, type ParserCategory } from "./quickParser";
import { useExpenseItems, useTransactions, type ExpenseItem, type TransactionLine } from "./transactionsApi";

// Exemplo do campo do lançamento rápido montado com o que a pessoa já lança (as categorias, os apelidos e as
// contas dela), para ela reconhecer o jeito de escrever. Sem despesas ainda, fica o exemplo padrão.
// Categorias com despesa fixa em vigência ficam de fora: elas entram sozinhas todo mês e ninguém as lança à mão
// (ex.: aluguel, celular).

export const DEFAULT_QUICK_EXAMPLE = "ex.: pdq 7 picpay · 15 picpay = 10 monster + 5 pdq";

/** Quantas despesas recentes servem de base */
const RECENT = 50;
/** Só os últimos meses: o que a pessoa lança hoje */
const RECENT_DAYS = 180;

// 700 → "7"; 750 → "7,50" (o mesmo jeito que se digita no campo)
const amountText = (cents: number) =>
  cents % 100 === 0 ? String(cents / 100) : `${Math.floor(cents / 100)},${String(cents % 100).padStart(2, "0")}`;

// O jeito mais curto de escrever a categoria: o menor apelido ou o nome, em minúsculas
const shortName = (category: ParserCategory) =>
  [category.name, ...category.aliases].reduce((a, b) => (b.length < a.length ? b : a)).toLowerCase();

// Despesa comum de uma categoria (sem itens, parcela ou estorno)
const isPlain = (line: TransactionLine) =>
  line.type === "Expense" && line.categoryId !== null && line.itemCount === 0 && line.installmentId === null;

// A conta e a categoria que mais se repetem; empate fica com a mais recente (a lista vem da mais nova)
function mostFrequent(lines: TransactionLine[], key: (line: TransactionLine) => string): TransactionLine | undefined {
  const counts = new Map<string, number>();
  for (const line of lines) counts.set(key(line), (counts.get(key(line)) ?? 0) + 1);
  let best: TransactionLine | undefined;
  for (const line of lines) if (!best || counts.get(key(line))! > counts.get(key(best))!) best = line;
  return best;
}

export function buildQuickExample(
  lines: TransactionLine[],
  mixedItems: ExpenseItem[] | undefined,
  categories: readonly ParserCategory[],
  accounts: readonly ParserAccount[],
  today: string,
  recurringCategoryIds: ReadonlySet<string> = new Set(),
): string {
  const category = (id: string | null) => categories.find((c) => c.id === id);
  const account = (id: string) => accounts.find((a) => a.id === id);
  const plain = lines.filter(
    (l) => isPlain(l) && !recurringCategoryIds.has(l.categoryId!) && category(l.categoryId) && account(l.accountId),
  );

  // Comum: a categoria mais lançada, com o valor e a conta da última vez
  const top = mostFrequent(plain, (l) => `${l.categoryId}|${l.accountId}`);
  if (!top) return DEFAULT_QUICK_EXAMPLE;
  const accountName = account(top.accountId)!.name.toLowerCase();
  const simple = `${shortName(category(top.categoryId)!)} ${amountText(top.amount)} ${accountName}`;
  const parsed = parseQuick(simple, categories, accounts, today);
  // Só vale se o próprio lançamento rápido entende o exemplo do mesmo jeito
  if (parsed.categoryId !== top.categoryId || parsed.accountId !== top.accountId || parsed.amount !== top.amount)
    return DEFAULT_QUICK_EXAMPLE;

  // A compra mista real só serve se nenhum item é de uma categoria com despesa fixa
  const items = mixedItems?.some((i) => i.categoryId && recurringCategoryIds.has(i.categoryId))
    ? undefined
    : mixedItems;
  return `ex.: ${simple}${mixedExample(lines, plain, items, top, categories, accounts, today) ?? ""}`;
}

// Compra mista: uma de verdade, se a pessoa já lançou; senão, duas categorias dela na mesma conta
function mixedExample(
  lines: TransactionLine[],
  plain: TransactionLine[],
  mixedItems: ExpenseItem[] | undefined,
  top: TransactionLine,
  categories: readonly ParserCategory[],
  accounts: readonly ParserAccount[],
  today: string,
): string | null {
  const category = (id: string | null) => categories.find((c) => c.id === id);
  const mixed = lines.find((l) => l.type === "Expense" && l.itemCount >= 2);
  let accountId = top.accountId;
  let parts: { categoryId: string; amount: number }[];

  if (
    mixed &&
    mixedItems &&
    mixedItems.every((i) => category(i.categoryId)) &&
    accounts.some((a) => a.id === mixed.accountId)
  ) {
    accountId = mixed.accountId;
    parts = mixedItems.slice(0, 3).map((i) => ({ categoryId: i.categoryId!, amount: i.amount }));
  } else {
    const other = mostFrequent(
      plain.filter((l) => l.accountId === top.accountId && l.categoryId !== top.categoryId),
      (l) => l.categoryId!,
    );
    if (!other) return null;
    parts = [top, other].map((l) => ({ categoryId: l.categoryId!, amount: l.amount }));
  }

  const total = parts.reduce((sum, p) => sum + p.amount, 0);
  const accountName = accounts.find((a) => a.id === accountId)!.name.toLowerCase();
  const text = `${amountText(total)} ${accountName} = ${parts.map((p) => `${amountText(p.amount)} ${shortName(category(p.categoryId)!)}`).join(" + ")}`;
  const parsed = parseQuick(text, categories, accounts, today);
  const same =
    parsed.accountId === accountId &&
    parsed.amount === total &&
    parsed.items?.length === parts.length &&
    parsed.items.every((item, i) => item.categoryId === parts[i].categoryId && item.amount === parts[i].amount);
  return same ? ` · ${text}` : null;
}

// As despesas recentes (e os itens da última compra mista) viram o exemplo do campo
export function useQuickExample(categories: readonly ParserCategory[], accounts: readonly ParserAccount[]): string {
  const today = todayIso();
  const recent = useTransactions(
    { from: addDays(today, -RECENT_DAYS), to: today, type: "Expense", accountId: null, categoryId: null },
    1,
    RECENT,
  );
  const lines = recent.data?.lines ?? [];
  const mixed = lines.find((l) => l.type === "Expense" && l.itemCount >= 2);
  const items = useExpenseItems(mixed ? [mixed] : []);
  const recurring = useRecurringExpenses();
  if (lines.length === 0 || categories.length === 0) return DEFAULT_QUICK_EXAMPLE;
  // Em vigência neste mês: já começou e não terminou
  const month = `${today.slice(0, 7)}-01`;
  const recurringCategoryIds = new Set(
    (recurring.data ?? [])
      .filter((r) => r.categoryId && r.startMonth <= month && (r.endMonth === null || r.endMonth >= month))
      .map((r) => r.categoryId!),
  );
  return buildQuickExample(
    lines,
    mixed ? items[mixed.id] : undefined,
    categories,
    accounts,
    today,
    recurringCategoryIds,
  );
}
