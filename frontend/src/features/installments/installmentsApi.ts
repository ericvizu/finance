import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { fromCents, toCents } from "../../lib/money";

// Compra parcelada ("4 de 6"): o total vira uma despesa por mês a partir da data da compra (cada parcela cai na
// fatura seguinte do cartão). As parcelas só mudam pela compra
export interface Installment {
  id: string;
  accountId: string;
  accountName: string;
  categoryId: string | null;
  categoryName: string | null;
  description: string;
  /** Centavos */
  totalAmount: number;
  count: number;
  /** Centavos: o valor de cada parcela (a primeira pode ter alguns centavos a mais) */
  installmentAmount: number;
  firstDate: string;
  lastDate: string;
  /** Parcelas com data até hoje (0 = a compra ainda vem; count = acabou) */
  currentNumber: number;
  /** Centavos */
  paid: number;
  remaining: number;
  createdAt: string;
  installments: InstallmentItem[];
}

export interface InstallmentItem {
  expenseId: string;
  number: number;
  date: string;
  /** Centavos */
  amount: number;
}

export interface InstallmentInput {
  accountId: string;
  categoryId: string | null;
  /** Centavos */
  totalAmount: number;
  count: number;
  firstDate: string;
  description: string;
}

type InstallmentResponse = components["schemas"]["InstallmentResponse"];

const toInstallment = (r: InstallmentResponse): Installment => ({
  id: r.id ?? "",
  accountId: r.accountId ?? "",
  accountName: r.accountName ?? "",
  categoryId: r.categoryId ?? null,
  categoryName: r.categoryName ?? null,
  description: r.description ?? "",
  totalAmount: toCents(r.totalAmount ?? 0),
  count: r.count ?? 0,
  installmentAmount: toCents(r.installmentAmount ?? 0),
  firstDate: r.firstDate ?? "",
  lastDate: r.lastDate ?? "",
  currentNumber: r.currentNumber ?? 0,
  paid: toCents(r.paid ?? 0),
  remaining: toCents(r.remaining ?? 0),
  createdAt: r.createdAt ?? "",
  installments: (r.installments ?? []).map((i) => ({
    expenseId: i.expenseId ?? "",
    number: i.number ?? 0,
    date: i.date ?? "",
    amount: toCents(i.amount ?? 0),
  })),
});

const toBody = (input: InstallmentInput) => ({
  accountId: input.accountId,
  categoryId: input.categoryId,
  totalAmount: fromCents(input.totalAmount),
  count: input.count,
  firstDate: input.firstDate,
  description: input.description.trim(),
});

export const installmentKeys = {
  all: ["installments"] as const,
  detail: (id: string) => ["installments", id] as const,
};

// Mesma divisão da API: todas as parcelas iguais, arredondadas para baixo, como fazem os bancos
// (6.299,99 em 12 = 12 x 524,99); o total pago é parcela x quantidade
export function splitInstallments(totalCents: number, count: number): { each: number; total: number } {
  const each = Math.floor(totalCents / count);
  return { each, total: each * count };
}

// As que ainda correm primeiro, depois as que acabaram
export function useInstallments() {
  return useQuery({
    queryKey: installmentKeys.all,
    queryFn: async () => (await unwrap(api.GET("/api/Installment"))).map(toInstallment),
  });
}

export function useInstallment(id: string) {
  return useQuery({
    queryKey: installmentKeys.detail(id),
    queryFn: async () => toInstallment(await unwrap(api.GET("/api/Installment/{id}", { params: { path: { id } } }))),
  });
}

// As parcelas são despesas: a lista, os saldos, os resumos e as faturas mudam junto
function useInvalidateInstallments() {
  const queryClient = useQueryClient();
  return () =>
    Promise.all(
      [installmentKeys.all, ["transactions"], ["accounts"], ["summary"], ["invoices"]].map((queryKey) =>
        queryClient.invalidateQueries({ queryKey }),
      ),
    );
}

// Salvar uma compra que já existe refaz todas as parcelas
export function useSaveInstallment() {
  const invalidate = useInvalidateInstallments();
  return useMutation({
    mutationFn: async ({ id, input }: { id?: string; input: InstallmentInput }) =>
      toInstallment(
        id
          ? await unwrap(api.PUT("/api/Installment/{id}", { params: { path: { id } }, body: toBody(input) }))
          : await unwrap(api.POST("/api/Installment", { body: toBody(input) })),
      ),
    onSettled: invalidate,
  });
}

// Exclui a compra com todas as parcelas
export function useDeleteInstallment() {
  const queryClient = useQueryClient();
  const invalidate = useInvalidateInstallments();
  return useMutation({
    mutationFn: (id: string) => unwrap(api.DELETE("/api/Installment/{id}", { params: { path: { id } } })),
    // A compra excluída sai do cache antes de atualizar o resto (senão o painel ainda aberto busca de novo e dá 404)
    onSuccess: (_, id) => queryClient.removeQueries({ queryKey: installmentKeys.detail(id) }),
    onSettled: invalidate,
  });
}
