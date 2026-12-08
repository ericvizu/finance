import { useMutation, useQuery } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { fromCents, toCents } from "../../lib/money";
import { useInvalidateTransactions } from "./transactionsApi";

// Estorno (ou reembolso): dinheiro de uma despesa que voltou. Na lista é uma receita ligada à despesa, mas
// não conta como renda: abate a despesa no resumo do mês
export interface Refund {
  id: string;
  expenseId: string;
  expenseDescription: string;
  /** Centavos */
  expenseAmount: number;
  accountId: string;
  /** Centavos */
  amount: number;
  date: string;
  description: string;
  /** Quanto da despesa ainda dá para estornar, em centavos (já contando este) */
  remaining: number;
  createdAt: string;
}

export interface RefundInput {
  /** Centavos */
  amount: number;
  accountId: string;
  date: string;
  /** Vazio = "Estorno: <descrição da despesa>" */
  description: string;
}

type RefundResponse = components["schemas"]["RefundResponse"];

const toRefund = (r: RefundResponse): Refund => ({
  id: r.id ?? "",
  expenseId: r.expenseId ?? "",
  expenseDescription: r.expenseDescription ?? "",
  expenseAmount: toCents(r.expenseAmount ?? 0),
  accountId: r.accountId ?? "",
  amount: toCents(r.amount ?? 0),
  date: r.date ?? "",
  description: r.description ?? "",
  remaining: toCents(r.remaining ?? 0),
  createdAt: r.createdAt ?? "",
});

const toBody = (input: RefundInput) => ({
  amount: fromCents(input.amount),
  accountId: input.accountId,
  date: input.date,
  description: input.description.trim() || null,
});

export const refundKey = (id: string) => ["transactions", "refund", id] as const;

// gcTime 0 pelo mesmo motivo do detalhe do lançamento: abrir de novo sempre busca o atual
export function useRefund(id: string) {
  return useQuery({
    queryKey: refundKey(id),
    queryFn: async () => toRefund(await unwrap(api.GET("/api/Refund/{id}", { params: { path: { id } } }))),
    gcTime: 0,
  });
}

export async function deleteRefund(id: string) {
  await unwrap(api.DELETE("/api/Refund/{id}", { params: { path: { id } } }));
}

// Com expenseId cria um estorno da despesa; com id altera o estorno
export function useSaveRefund() {
  const invalidate = useInvalidateTransactions();
  return useMutation({
    mutationFn: async (args: { expenseId: string; input: RefundInput } | { id: string; input: RefundInput }) => {
      const body = toBody(args.input);
      const saved =
        "id" in args
          ? await unwrap(api.PUT("/api/Refund/{id}", { params: { path: { id: args.id } }, body }))
          : await unwrap(api.POST("/api/Refund", { body: { ...body, expenseId: args.expenseId } }));
      return toRefund(saved);
    },
    onSettled: invalidate,
  });
}
