import { useSearchParams } from "react-router";
import { monthBounds, parseDate, formatDate, todayIso } from "../../lib/date";
import type { TransactionFilters, TransactionType } from "./transactionsApi";

export const PAGE_SIZES = [25, 50, 100] as const;
const DEFAULT_PAGE_SIZE = 25;

const validIso = (value: string | null) => (value && parseDate(formatDate(value)) === value ? value : null);

// Filtros, página e tamanho da página ficam na URL: voltar no navegador e recarregar mantêm a lista como estava.
// Sem período na URL, vale o mês atual.
export function useTransactionFilters() {
  const [params, setParams] = useSearchParams();
  const month = monthBounds(todayIso());

  let from = validIso(params.get("from")) ?? month.from;
  let to = validIso(params.get("to")) ?? month.to;
  if (from > to) [from, to] = [to, from];

  const rawType = params.get("type");
  const filters: TransactionFilters = {
    from,
    to,
    type: rawType === "Expense" || rawType === "Income" || rawType === "Transfer" ? (rawType as TransactionType) : null,
    accountId: params.get("account"),
    categoryId: params.get("category"),
    search: params.get("q"),
    // "tags=a,b": vários marcadores juntos (ex.: "vícios" = Coca + Monster)
    tagIds: (params.get("tags") ?? "").split(",").filter(Boolean),
    byInvoice: params.get("by") === "invoice",
  };
  const page = Math.max(1, Number(params.get("page")) || 1);
  const sizeParam = Number(params.get("size"));
  const pageSize = (PAGE_SIZES as readonly number[]).includes(sizeParam) ? sizeParam : DEFAULT_PAGE_SIZE;

  // Trocar um filtro volta para a página 1
  function update(changes: Partial<TransactionFilters & { pageSize: number }>) {
    setParams(
      (current) => {
        const next = new URLSearchParams(current);
        const set = (key: string, value: string | number | null | undefined) => {
          if (value === null || value === undefined || value === "") next.delete(key);
          else next.set(key, String(value));
        };
        if ("from" in changes) set("from", changes.from);
        if ("to" in changes) set("to", changes.to);
        if ("type" in changes) set("type", changes.type);
        if ("accountId" in changes) set("account", changes.accountId);
        if ("categoryId" in changes) set("category", changes.categoryId);
        if ("search" in changes) set("q", changes.search);
        if ("tagIds" in changes) set("tags", changes.tagIds?.join(","));
        if ("pageSize" in changes) set("size", changes.pageSize === DEFAULT_PAGE_SIZE ? null : changes.pageSize);
        next.delete("page");
        return next;
      },
      { replace: true },
    );
  }

  function setPage(value: number) {
    setParams((current) => {
      const next = new URLSearchParams(current);
      if (value <= 1) next.delete("page");
      else next.set("page", String(value));
      return next;
    });
  }

  // Limpa tipo, conta, categoria e busca; o período continua
  function clear() {
    update({ type: null, accountId: null, categoryId: null, search: null, tagIds: [] });
  }

  const hasFilters =
    filters.type !== null ||
    filters.accountId !== null ||
    filters.categoryId !== null ||
    Boolean(filters.search) ||
    Boolean(filters.tagIds?.length);

  return { filters, page, pageSize, update, setPage, clear, hasFilters };
}
