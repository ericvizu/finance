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
});

const toBody = (input: SalaryInput) => ({
  name: input.name.trim(),
  grossAmount: fromCents(input.gross),
  netAmount: fromCents(input.net),
  startDate: input.startDate,
  endDate: input.endDate,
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
      return { salary: toSalary(saved), closeError };
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all }),
  });
}

export function useDeleteSalary() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => unwrap(api.DELETE("/api/Salary/{id}", { params: { path: { id } } })),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.all }),
  });
}
