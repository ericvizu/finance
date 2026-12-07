import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { fromCents, toCents } from "../../lib/money";

export type InvoiceStatus = components["schemas"]["InvoiceStatus"];

// Fatura de um cartão: as compras do cartão de periodStart até a véspera do fechamento, menos os estornos
// (receitas no cartão) do mesmo período; o pagamento é uma transferência de outra conta para o cartão
export interface Invoice {
  id: string;
  accountId: string;
  accountName: string;
  /** Fechamento da fatura anterior (estimado na primeira) */
  periodStart: string;
  closingDate: string;
  dueDate: string;
  status: InvoiceStatus;
  /** Centavos */
  purchases: number;
  refunds: number;
  /** Compras − estornos */
  total: number;
  paid: number;
  /** Total − pago (negativo quando pagou a mais) */
  remaining: number;
  purchaseCount: number;
}

export interface InvoiceDatesInput {
  closingDate: string;
  dueDate: string;
}

export interface InvoicePaymentInput {
  fromAccountId: string;
  /** Centavos */
  amount: number;
  date: string;
}

type InvoiceResponse = components["schemas"]["InvoiceResponse"];

const toInvoice = (r: InvoiceResponse): Invoice => ({
  id: r.id ?? "",
  accountId: r.accountId ?? "",
  accountName: r.accountName ?? "",
  periodStart: r.periodStart ?? "",
  closingDate: r.closingDate ?? "",
  dueDate: r.dueDate ?? "",
  status: r.status ?? "Open",
  purchases: toCents(r.purchases ?? 0),
  refunds: toCents(r.refunds ?? 0),
  total: toCents(r.total ?? 0),
  paid: toCents(r.paid ?? 0),
  remaining: toCents(r.remaining ?? 0),
  purchaseCount: r.purchaseCount ?? 0,
});

const keys = { all: ["invoices"] as const };

export const STATUS_LABELS: Record<InvoiceStatus, string> = {
  Open: "aberta",
  Closed: "fechada",
  Paid: "paga",
};

// Faturas de todos os cartões, do vencimento mais novo ao mais antigo. Antes de listar, cria as que faltam
// (até a aberta hoje e cobrindo toda compra do cartão); rodar de novo não cria nada
export function useInvoices() {
  return useQuery({
    queryKey: keys.all,
    queryFn: async () => {
      await unwrap(api.POST("/api/Invoice/generate"));
      return (await unwrap(api.GET("/api/Invoice"))).map(toInvoice);
    },
  });
}

// Datas reais que o banco mostrou: as próximas faturas seguem a partir delas
export function useUpdateInvoiceDates() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, input }: { id: string; input: InvoiceDatesInput }) =>
      toInvoice(await unwrap(api.PUT("/api/Invoice/{id}", { params: { path: { id } }, body: input }))),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all }),
  });
}

// Pagamento: vira uma transferência para o cartão (aparece nos lançamentos e muda o saldo das duas contas)
export function usePayInvoice() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, input }: { id: string; input: InvoicePaymentInput }) =>
      toInvoice(
        await unwrap(
          api.POST("/api/Invoice/{id}/payments", {
            params: { path: { id } },
            body: { fromAccountId: input.fromAccountId, amount: fromCents(input.amount), date: input.date },
          }),
        ),
      ),
    onSettled: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: keys.all }),
        queryClient.invalidateQueries({ queryKey: ["transactions"] }),
        queryClient.invalidateQueries({ queryKey: ["accounts"] }),
      ]),
  });
}
