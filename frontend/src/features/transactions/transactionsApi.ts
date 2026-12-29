import { keepPreviousData, useMutation, useQueries, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { fromCents, toCents } from "../../lib/money";
import { deleteRefund } from "./refundsApi";
import { fetchTransfer, updateTransfer } from "./transfersApi";
import { isWholeMonth } from "../../lib/date";

export type TransactionType = components["schemas"]["TransactionType"];
/** Os tipos com categoria, editados no painel de lançamento (transferência tem painel próprio) */
export type EntryType = Exclude<TransactionType, "Transfer">;

// Linha da lista unificada (despesas, receitas e transferências)
export interface TransactionLine {
  /** Chave da linha: o tipo entra junto porque cada tipo vem de uma tabela diferente */
  key: string;
  id: string;
  type: TransactionType;
  accountId: string;
  accountName: string;
  categoryId: string | null;
  categoryName: string | null;
  /** Centavos, sempre positivo (o tipo diz se entrou ou saiu) */
  amount: number;
  description: string;
  date: string;
  createdAt: string;
  /** Quantos itens a despesa tem (0 = lançamento comum) */
  itemCount: number;
  /** Só transferência: sai de accountId e chega nesta conta */
  toAccountId: string | null;
  toAccountName: string | null;
  /** Só parcela de uma compra parcelada: a compra, qual parcela e quantas são ("4 de 6") */
  installmentId: string | null;
  installmentNumber: number | null;
  installmentCount: number | null;
  /** Só estorno: a despesa de onde o dinheiro voltou (na lista é uma receita, mas abate a despesa) */
  refundOfExpenseId: string | null;
  /** Só despesa: quanto dela já voltou em estornos, em centavos */
  refundedAmount: number;
  /** Só despesa sem itens: o marcador (o que foi comprado, ex.: Coca) */
  tagId: string | null;
  tagName: string | null;
  /** Só despesa sem itens: quantas unidades (3 pães de queijo); 1 quando não informada */
  quantity: number;
}

export interface TransactionFilters {
  from: string;
  to: string;
  type: TransactionType | null;
  accountId: string | null;
  categoryId: string | null;
  /** Texto na descrição (ou na de um item), sem diferenciar maiúsculas e acentos */
  search?: string | null;
  /** Marcadores: despesas com um deles (ou com um item que tenha); numa compra mista a soma conta só esses itens */
  tagIds?: string[];
  byInvoice?: boolean;
}

export interface TransactionPage {
  lines: TransactionLine[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

// Parte de uma compra mista (ex.: Monster + pão de queijo): categoria e valor próprios
export interface ExpenseItem {
  id: string;
  /** null só se a categoria foi excluída depois */
  categoryId: string | null;
  /** Centavos */
  amount: number;
  description: string | null;
  tagId: string | null;
  /** Quantas unidades do item (2 Cocas) */
  quantity: number;
}

const KEY_PREFIX: Record<TransactionType, string> = { Expense: "e", Income: "i", Transfer: "t" };
export const lineKey = (type: TransactionType, id: string) => `${KEY_PREFIX[type]}:${id}`;

// Quanto a linha muda o saldo do período, em centavos: transferência só troca o dinheiro de conta (0)
export const lineNet = (line: { type: TransactionType; amount: number }) =>
  line.type === "Expense" ? -line.amount : line.type === "Income" ? line.amount : 0;

type TransactionResponse = components["schemas"]["TransactionResponse"];

const toLine = (r: TransactionResponse): TransactionLine => ({
  key: lineKey(r.type ?? "Expense", r.id ?? ""),
  id: r.id ?? "",
  type: r.type ?? "Expense",
  accountId: r.accountId ?? "",
  accountName: r.accountName ?? "",
  categoryId: r.categoryId ?? null,
  categoryName: r.categoryName ?? null,
  amount: toCents(r.amount ?? 0),
  description: r.description ?? "",
  date: r.date ?? "",
  createdAt: r.createdAt ?? "",
  itemCount: r.itemCount ?? 0,
  toAccountId: r.toAccountId ?? null,
  toAccountName: r.toAccountName ?? null,
  installmentId: r.installmentId ?? null,
  installmentNumber: r.installmentNumber ?? null,
  installmentCount: r.installmentCount ?? null,
  refundOfExpenseId: r.refundOfExpenseId ?? null,
  refundedAmount: toCents(r.refundedAmount ?? 0),
  tagId: r.tagId ?? null,
  tagName: r.tagName ?? null,
  quantity: r.quantity ?? 1,
});

export const transactionKeys = {
  // Tudo que depende de lançamentos (lista, detalhes, saldos das contas) é invalidado junto
  all: ["transactions"] as const,
  list: (filters: TransactionFilters, page: number, pageSize: number) =>
    ["transactions", "list", filters, page, pageSize] as const,
  expense: (id: string) => ["transactions", "expense", id] as const,
  total: (filters: TransactionFilters) => ["transactions", "total", filters] as const,
  detail: (type: TransactionType, id: string) => ["transactions", "detail", type, id] as const,
};

type ExpenseResponse = components["schemas"]["ExpenseResponse"];

const toItems = (r: ExpenseResponse): ExpenseItem[] =>
  (r.items ?? []).map((i) => ({
    id: i.id ?? "",
    categoryId: i.categoryId ?? null,
    amount: toCents(i.amount ?? 0),
    description: i.description ?? null,
    tagId: i.tagId ?? null,
    quantity: i.quantity ?? 1,
  }));

const fetchExpense = async (id: string) => unwrap(api.GET("/api/Expense/{id}", { params: { path: { id } } }));

// Itens das despesas mistas da página (a lista só traz quantos são); undefined enquanto carrega
export function useExpenseItems(lines: TransactionLine[]): Record<string, ExpenseItem[] | undefined> {
  const ids = lines.filter((l) => l.type === "Expense" && l.itemCount > 0).map((l) => l.id);
  return useQueries({
    queries: ids.map((id) => ({
      queryKey: transactionKeys.expense(id),
      queryFn: async () => toItems(await fetchExpense(id)),
    })),
    combine: (results) => Object.fromEntries(ids.map((id, i) => [id, results[i].data])),
  });
}

// Com byInvoice e um mês inteiro, pede Year/Month (a API usa a fatura); senão, o intervalo de datas
function periodQuery({ from, to, byInvoice }: TransactionFilters) {
  if (!byInvoice || !isWholeMonth(from, to)) return { From: from, To: to };
  const [Year, Month] = from.split("-").map(Number);
  return { Year, Month };
}

export function useTransactionTotal(filters: TransactionFilters) {
  return useQuery({
    queryKey: transactionKeys.total(filters),
    queryFn: async () => {
      const result = await unwrap(
        api.GET("/api/Transaction/total", {
          params: {
            query: {
              ...periodQuery(filters),
              Type: filters.type ?? undefined,
              AccountId: filters.accountId ?? undefined,
              CategoryId: filters.categoryId ?? undefined,
              Search: filters.search || undefined,
              TagIds: filters.tagIds?.length ? filters.tagIds : undefined,
            },
          },
        }),
      );
      return { total: toCents(result.total ?? 0), count: result.count ?? 0 };
    },
  });
}

export function useTransactions(filters: TransactionFilters, page: number, pageSize: number) {
  return useQuery({
    queryKey: transactionKeys.list(filters, page, pageSize),
    queryFn: async (): Promise<TransactionPage> => {
      const result = await unwrap(
        api.GET("/api/Transaction", {
          params: {
            query: {
              ...periodQuery(filters),
              Type: filters.type ?? undefined,
              AccountId: filters.accountId ?? undefined,
              CategoryId: filters.categoryId ?? undefined,
              Search: filters.search || undefined,
              TagIds: filters.tagIds?.length ? filters.tagIds : undefined,
              Page: page,
              PageSize: pageSize,
            },
          },
        }),
      );
      return {
        lines: (result.items ?? []).map(toLine),
        page: result.page ?? page,
        pageSize: result.pageSize ?? pageSize,
        totalCount: result.totalCount ?? 0,
        totalPages: result.totalPages ?? 0,
      };
    },
    // Trocar de página ou filtro mantém a lista anterior na tela até a nova chegar
    placeholderData: keepPreviousData,
  });
}

// Um lançamento completo (o que o painel de edição mostra)
export interface TransactionDetail {
  type: EntryType;
  id: string;
  accountId: string;
  categoryId: string | null;
  /** Centavos */
  amount: number;
  description: string;
  date: string;
  createdAt: string;
  /** Só despesas têm itens */
  items: ExpenseItem[];
  /** Só despesa: quanto já voltou em estornos, em centavos */
  refundedAmount: number;
  /** Só despesa sem itens */
  tagId: string | null;
  /** Só despesa sem itens: quantas unidades */
  quantity: number;
}

export interface ItemInput {
  categoryId: string;
  /** Centavos */
  amount: number;
  description: string;
  tagId: string | null;
  /** Quantas unidades do item; null vale 1 */
  quantity?: number | null;
}

export interface TransactionInput {
  type: EntryType;
  accountId: string;
  categoryId: string | null;
  /** Centavos */
  amount: number;
  description: string;
  date: string;
  /** Itens da despesa: undefined mantém os atuais (no PUT); [] tira todos */
  items?: ItemInput[];
  /** Só despesa sem itens; no PUT, null (ou sem) tira o marcador */
  tagId?: string | null;
  /** Só despesa sem itens: quantas unidades; null (ou sem) vale 1, também no PUT */
  quantity?: number | null;
}

type IncomeResponse = components["schemas"]["IncomeResponse"];

const toDetail = (type: EntryType, r: ExpenseResponse | IncomeResponse): TransactionDetail => ({
  type,
  id: r.id ?? "",
  accountId: r.accountId ?? "",
  categoryId: r.categoryId ?? null,
  amount: toCents(r.amount ?? 0),
  description: r.description ?? "",
  date: r.date ?? "",
  createdAt: r.createdAt ?? "",
  items: type === "Expense" ? toItems(r as ExpenseResponse) : [],
  refundedAmount: type === "Expense" ? toCents((r as ExpenseResponse).refundedAmount ?? 0) : 0,
  tagId: type === "Expense" ? ((r as ExpenseResponse).tagId ?? null) : null,
  quantity: type === "Expense" ? ((r as ExpenseResponse).quantity ?? 1) : 1,
});

export async function fetchDetail(type: EntryType, id: string): Promise<TransactionDetail> {
  const response =
    type === "Expense"
      ? await fetchExpense(id)
      : await unwrap(api.GET("/api/Income/{id}", { params: { path: { id } } }));
  return toDetail(type, response);
}

// O formulário começa com o que esta busca trouxer: gcTime 0 tira o detalhe do cache quando o painel fecha,
// então abrir de novo sempre busca o lançamento atual (e não uma versão antiga, de antes de uma edição em lote)
export function useTransactionDetail(type: EntryType, id: string) {
  return useQuery({ queryKey: transactionKeys.detail(type, id), queryFn: () => fetchDetail(type, id), gcTime: 0 });
}

// Corpo do POST/PUT: a API usa reais; descrição vai sempre como texto (vazio vale, null não)
function toBody(input: TransactionInput) {
  return {
    accountId: input.accountId,
    categoryId: input.categoryId,
    amount: fromCents(input.amount),
    date: input.date,
    description: input.description.trim(),
  };
}

const itemsBody = (items: ItemInput[] | undefined) =>
  items?.map((i) => ({
    categoryId: i.categoryId,
    amount: fromCents(i.amount),
    description: i.description.trim() || null,
    tagId: i.tagId,
    quantity: i.quantity ?? null,
  }));

async function createTransaction(input: TransactionInput): Promise<TransactionDetail> {
  if (input.type === "Expense") {
    const body = {
      ...toBody(input),
      items: itemsBody(input.items),
      tagId: input.tagId ?? null,
      quantity: input.quantity ?? null,
    };
    const saved = await unwrap(api.POST("/api/Expense", { body }));
    return toDetail("Expense", saved);
  }
  return toDetail("Income", await unwrap(api.POST("/api/Income", { body: toBody(input) })));
}

async function updateTransaction(id: string, input: TransactionInput): Promise<TransactionDetail> {
  if (input.type === "Expense") {
    const body = {
      ...toBody(input),
      items: itemsBody(input.items),
      tagId: input.tagId ?? null,
      quantity: input.quantity ?? null,
    };
    return toDetail("Expense", await unwrap(api.PUT("/api/Expense/{id}", { params: { path: { id } }, body })));
  }
  return toDetail(
    "Income",
    await unwrap(api.PUT("/api/Income/{id}", { params: { path: { id } }, body: toBody(input) })),
  );
}

// Estorno tem endpoint próprio (como receita comum a API recusa)
async function deleteTransaction(type: TransactionType, id: string, refundOfExpenseId?: string | null) {
  const params = { params: { path: { id } } };
  if (refundOfExpenseId) await deleteRefund(id);
  else if (type === "Expense") await unwrap(api.DELETE("/api/Expense/{id}", params));
  else if (type === "Income") await unwrap(api.DELETE("/api/Income/{id}", params));
  else await unwrap(api.DELETE("/api/Transfer/{id}", params));
}

// Trocar despesa por receita (ou o contrário) cria o novo e exclui o antigo: na API são cadastros diferentes.
// Se a exclusão falhar, o novo já existe: o erro diz isso, para não duplicar tentando de novo.
export class OldNotDeletedError extends Error {
  readonly created: TransactionDetail;
  constructor(created: TransactionDetail) {
    super("old transaction not deleted");
    this.created = created;
  }
}

export function useInvalidateTransactions() {
  const queryClient = useQueryClient();
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: transactionKeys.all }),
      // Saldos das contas e resumos do mês mudam junto
      queryClient.invalidateQueries({ queryKey: ["accounts"] }),
      queryClient.invalidateQueries({ queryKey: ["summary"] }),
      queryClient.invalidateQueries({ queryKey: ["savingsGoals"] }),
    ]);
}

export function useSaveTransaction() {
  const invalidate = useInvalidateTransactions();
  return useMutation({
    mutationFn: async ({
      original,
      input,
    }: {
      original?: { type: EntryType; id: string };
      input: TransactionInput;
    }) => {
      if (!original) return createTransaction(input);
      if (original.type === input.type) return updateTransaction(original.id, input);
      const created = await createTransaction(input);
      try {
        await deleteTransaction(original.type, original.id);
      } catch {
        throw new OldNotDeletedError(created);
      }
      return created;
    },
    onSettled: invalidate,
  });
}

export function useDeleteTransactions() {
  const invalidate = useInvalidateTransactions();
  return useMutation({
    // Um por vez; os que falharem voltam no resultado
    mutationFn: async (
      lines: { type: TransactionType; id: string; key: string; refundOfExpenseId?: string | null }[],
    ) => {
      const failed: string[] = [];
      // O primeiro erro explica o motivo (ex.: receita gerada por um holerite)
      let firstError: unknown;
      for (const line of lines) {
        try {
          await deleteTransaction(line.type, line.id, line.refundOfExpenseId);
        } catch (error) {
          failed.push(line.key);
          firstError ??= error;
        }
      }
      return { deleted: lines.length - failed.length, failed, firstError };
    },
    onSettled: invalidate,
  });
}

// Edição em lote: só o que foi preenchido muda; o resto de cada lançamento fica como está
export interface BulkChanges {
  categoryId?: string;
  accountId?: string;
  date?: string;
}

export interface BulkResult {
  updated: number;
  /** Compras mistas: a categoria fica nos itens, então não recebem categoria em lote */
  skippedWithItems: number;
  /** Transferências: só a data muda em lote (não têm categoria, e a conta tem dois lados) */
  skippedTransfers: number;
  /** Parcelas: só mudam pela compra parcelada */
  skippedInstallments: number;
  /** Estornos: mudam no painel deles (a categoria é a da despesa) */
  skippedRefunds: number;
  failed: number;
}

export function useBulkUpdate() {
  const invalidate = useInvalidateTransactions();
  return useMutation({
    mutationFn: async ({ lines, changes }: { lines: TransactionLine[]; changes: BulkChanges }): Promise<BulkResult> => {
      const result: BulkResult = {
        updated: 0,
        skippedWithItems: 0,
        skippedTransfers: 0,
        skippedInstallments: 0,
        skippedRefunds: 0,
        failed: 0,
      };
      for (const line of lines) {
        if (line.installmentId) {
          result.skippedInstallments++;
          continue;
        }
        if (line.refundOfExpenseId) {
          result.skippedRefunds++;
          continue;
        }
        if (line.type === "Transfer") {
          if (changes.categoryId || changes.accountId) result.skippedTransfers++;
          if (!changes.date) continue;
          try {
            const transfer = await fetchTransfer(line.id);
            await updateTransfer(line.id, { ...transfer, date: changes.date });
            result.updated++;
          } catch {
            result.failed++;
          }
          continue;
        }
        if (changes.categoryId && line.itemCount > 0 && !changes.accountId && !changes.date) {
          result.skippedWithItems++;
          continue;
        }
        try {
          const detail = await fetchDetail(line.type, line.id);
          const keepsItems = detail.items.length > 0;
          if (keepsItems && changes.categoryId) result.skippedWithItems++;
          await updateTransaction(line.id, {
            type: line.type,
            accountId: changes.accountId ?? detail.accountId,
            categoryId: keepsItems ? null : (changes.categoryId ?? detail.categoryId),
            amount: detail.amount,
            description: detail.description,
            date: changes.date ?? detail.date,
            tagId: detail.tagId,
            quantity: detail.quantity,
          });
          result.updated++;
        } catch {
          result.failed++;
        }
      }
      return result;
    },
    onSettled: invalidate,
  });
}
