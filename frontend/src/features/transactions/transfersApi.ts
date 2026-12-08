import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { fromCents, toCents } from "../../lib/money";

// Transferência entre contas do usuário (ex.: guardar no cofrinho): muda o saldo das duas contas,
// mas não é despesa nem receita, então não entra nos totais do mês
export interface Transfer {
  id: string;
  fromAccountId: string;
  toAccountId: string;
  /** Centavos, sempre positivo: sai de fromAccountId e chega em toAccountId */
  amount: number;
  description: string;
  date: string;
  createdAt: string;
}

export type TransferInput = Pick<Transfer, "fromAccountId" | "toAccountId" | "amount" | "description" | "date">;

type TransferResponse = components["schemas"]["TransferResponse"];

const toTransfer = (r: TransferResponse): Transfer => ({
  id: r.id ?? "",
  fromAccountId: r.fromAccountId ?? "",
  toAccountId: r.toAccountId ?? "",
  amount: toCents(r.amount ?? 0),
  description: r.description ?? "",
  date: r.date ?? "",
  createdAt: r.createdAt ?? "",
});

// Corpo do POST/PUT: a API usa reais; descrição vai sempre como texto (vazio vale, null não)
const toBody = (input: TransferInput) => ({
  fromAccountId: input.fromAccountId,
  toAccountId: input.toAccountId,
  amount: fromCents(input.amount),
  date: input.date,
  description: input.description.trim(),
});

export async function fetchTransfer(id: string): Promise<Transfer> {
  return toTransfer(await unwrap(api.GET("/api/Transfer/{id}", { params: { path: { id } } })));
}

export async function updateTransfer(id: string, input: TransferInput): Promise<Transfer> {
  return toTransfer(await unwrap(api.PUT("/api/Transfer/{id}", { params: { path: { id } }, body: toBody(input) })));
}

async function createTransfer(input: TransferInput): Promise<Transfer> {
  return toTransfer(await unwrap(api.POST("/api/Transfer", { body: toBody(input) })));
}

// Como o detalhe de um lançamento: gcTime 0 faz o painel sempre abrir com a transferência atual
export function useTransfer(id: string) {
  return useQuery({ queryKey: ["transactions", "transfer", id], queryFn: () => fetchTransfer(id), gcTime: 0 });
}

export function useSaveTransfer() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, input }: { id?: string; input: TransferInput }) =>
      id ? updateTransfer(id, input) : createTransfer(input),
    // A lista, os saldos das contas e os resumos mudam junto (os resumos não somam transferência,
    // mas a lista do mês mostra)
    onSettled: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: ["transactions"] }),
        queryClient.invalidateQueries({ queryKey: ["accounts"] }),
        queryClient.invalidateQueries({ queryKey: ["summary"] }),
        // O que tem num cofrinho é o saldo da conta dele
        queryClient.invalidateQueries({ queryKey: ["savingsGoals"] }),
      ]),
  });
}
