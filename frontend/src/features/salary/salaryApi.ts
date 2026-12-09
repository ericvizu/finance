import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { todayIso } from "../../lib/date";
import { fromCents, toCents } from "../../lib/money";

export interface Salary {
  id: string;
  name: string;
  /** Centavos */
  gross: number;
  /** Centavos */
  net: number;
  /** "aaaa-mm-dd" */
  startDate: string;
  /** null = ainda vale */
  endDate: string | null;
  /** Onde e em que dia o líquido cai: com os dois, o salário gera sozinho o holerite e a receita de cada mês */
  accountId: string | null;
  payDay: number | null;
  categoryId: string | null;
}

export type SalaryInput = Omit<Salary, "id">;

type SalaryResponse = components["schemas"]["SalaryResponse"];

const toSalary = (r: SalaryResponse): Salary => ({
  id: r.id ?? "",
  name: r.name ?? "",
  gross: toCents(r.grossAmount ?? 0),
  net: toCents(r.netAmount ?? 0),
  startDate: r.startDate ?? "",
  endDate: r.endDate ?? null,
  accountId: r.accountId ?? null,
  payDay: r.payDay ?? null,
  categoryId: r.categoryId ?? null,
});

const toBody = (input: SalaryInput) => ({
  name: input.name.trim(),
  grossAmount: fromCents(input.gross),
  netAmount: fromCents(input.net),
  startDate: input.startDate,
  endDate: input.endDate,
  accountId: input.accountId,
  payDay: input.payDay,
  categoryId: input.accountId ? input.categoryId : null,
});

// Salário que vale hoje (a lista vem do início mais recente para o mais antigo)
export function currentSalary(salaries: Salary[]): Salary | undefined {
  const today = todayIso();
  return salaries.find((s) => s.startDate <= today && (s.endDate === null || s.endDate >= today));
}

const keys = { all: ["salaries"] as const };

export function useSalaries() {
  return useQuery({
    queryKey: keys.all,
    queryFn: async () => (await unwrap(api.GET("/api/Salary"))).map(toSalary),
  });
}

interface SaveSalary {
  id?: string;
  input: SalaryInput;
  /** Reajuste: o salário anterior, sem fim, termina no dia antes do novo começar */
  close?: { salary: Salary; endDate: string };
}

export function useSaveSalary() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, input, close }: SaveSalary) => {
      const body = toBody(input);
      const saved = id
        ? await unwrap(api.PUT("/api/Salary/{id}", { params: { path: { id } }, body }))
        : await unwrap(api.POST("/api/Salary", { body }));
      // O novo já foi salvo: se fechar o anterior falhar, o erro volta à parte (não pode parecer que nada foi criado)
      let closeError: unknown;
      if (close) {
        const { id: previousId, ...previous } = close.salary;
        try {
          await unwrap(
            api.PUT("/api/Salary/{id}", {
              params: { path: { id: previousId } },
              body: toBody({ ...previous, endDate: close.endDate }),
            }),
          );
        } catch (error) {
          closeError = error;
        }
      }
      // Com dia e conta, o holerite e a receita do mês entram já (sem esperar a próxima abertura do app)
      if (input.accountId && input.payDay) await unwrap(api.POST("/api/RecurringIncome/generate"));
      return { salary: toSalary(saved), closeError };
    },
    // O salário mexe na receita fixa dele, nos holerites gerados e no resumo do mês: tudo é lido de novo
    onSuccess: () => queryClient.invalidateQueries(),
  });
}

export function useDeleteSalary() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => unwrap(api.DELETE("/api/Salary/{id}", { params: { path: { id } } })),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all }),
  });
}
