import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { fromCents, toCents } from "../../lib/money";

export type PayslipLineType = components["schemas"]["PayslipItemType"];

export const LINE_TYPE_LABELS: Record<PayslipLineType, string> = {
  Earning: "Provento",
  Deduction: "Desconto",
  Advance: "Adiantamento",
  AdvanceRepayment: "Desconto de adiantamento",
};

/** Proventos e adiantamentos somam; descontos e descontos de adiantamento subtraem */
export const isEarning = (type: PayslipLineType) => type === "Earning" || type === "Advance";

export interface PayslipLine {
  /** Linha que já existe (mantida pelo id ao salvar); sem id, é nova */
  id?: string;
  type: PayslipLineType;
  description: string;
  /** Centavos */
  amount: number;
  /** Só adiantamento: em quantos meses será descontado */
  installmentCount: number | null;
  /** Só desconto de adiantamento: o adiantamento que ele desconta */
  advanceId: string | null;
  /** Só adiantamento: quanto já foi descontado e quanto falta (centavos) */
  repaid?: number | null;
  remaining?: number | null;
}

export interface Payslip {
  id: string;
  salaryId: string;
  salaryName: string;
  year: number;
  month: number;
  /** "aaaa-mm-dd": data da receita gerada */
  payDate: string;
  accountId: string;
  categoryId: string | null;
  /** Centavos */
  gross: number;
  totalEarnings: number;
  totalDeductions: number;
  net: number;
  incomeId: string;
  lines: PayslipLine[];
}

export interface PayslipDraft {
  payDate: string;
  accountId: string | null;
  categoryId: string | null;
  gross: number;
  net: number;
  lines: PayslipLine[];
}

export interface PayslipInput {
  salaryId: string;
  year: number;
  month: number;
  payDate: string;
  accountId: string;
  categoryId: string | null;
  gross: number;
  lines: PayslipLine[];
}

type PayslipResponse = components["schemas"]["PayslipResponse"];
type PayslipDraftResponse = components["schemas"]["PayslipDraftResponse"];
type LineResponse = components["schemas"]["PayslipItemResponse"] | components["schemas"]["PayslipDraftItemResponse"];

const optionalCents = (value: number | null | undefined) =>
  value === null || value === undefined ? null : toCents(value);

const toLine = (r: LineResponse): PayslipLine => ({
  id: "id" in r ? r.id : undefined,
  type: r.type ?? "Deduction",
  description: r.description ?? "",
  amount: toCents(r.amount ?? 0),
  installmentCount: r.installmentCount ?? null,
  advanceId: r.advanceId ?? null,
  repaid: "repaid" in r ? optionalCents(r.repaid) : null,
  remaining: "remaining" in r ? optionalCents(r.remaining) : null,
});

const toPayslip = (r: PayslipResponse): Payslip => ({
  id: r.id ?? "",
  salaryId: r.salaryId ?? "",
  salaryName: r.salaryName ?? "",
  year: r.year ?? 0,
  month: r.month ?? 0,
  payDate: r.payDate ?? "",
  accountId: r.accountId ?? "",
  categoryId: r.categoryId ?? null,
  gross: toCents(r.grossAmount ?? 0),
  totalEarnings: toCents(r.totalEarnings ?? 0),
  totalDeductions: toCents(r.totalDeductions ?? 0),
  net: toCents(r.netAmount ?? 0),
  incomeId: r.incomeId ?? "",
  lines: (r.items ?? []).map(toLine),
});

const toDraft = (r: PayslipDraftResponse): PayslipDraft => ({
  payDate: r.payDate ?? "",
  accountId: r.accountId ?? null,
  categoryId: r.categoryId ?? null,
  gross: toCents(r.grossAmount ?? 0),
  net: toCents(r.netAmount ?? 0),
  lines: (r.items ?? []).map(toLine),
});

const toItems = (lines: PayslipLine[]) =>
  lines.map((line) => ({
    id: line.id ?? null,
    type: line.type,
    description: line.description.trim(),
    amount: fromCents(line.amount),
    installmentCount: line.type === "Advance" ? line.installmentCount : null,
    advanceId: line.type === "AdvanceRepayment" ? line.advanceId : null,
  }));

/** Líquido em centavos: bruto + proventos − descontos */
export function computeNet(gross: number, lines: Pick<PayslipLine, "type" | "amount">[]) {
  return lines.reduce((net, line) => net + (isEarning(line.type) ? line.amount : -line.amount), gross);
}

const keys = {
  all: ["payslips"] as const,
  year: (year: number) => ["payslips", year] as const,
  draft: (salaryId: string, year: number, month: number) => ["payslips", "draft", salaryId, year, month] as const,
};

// Holerites do ano, do mês mais recente para o mais antigo
export function usePayslips(year: number) {
  return useQuery({
    queryKey: keys.year(year),
    queryFn: async () => (await unwrap(api.GET("/api/Payslip", { params: { query: { year } } }))).map(toPayslip),
  });
}

// Sugestão para um mês novo: bruto do salário e o resto copiado do holerite anterior (nada é salvo)
export function usePayslipDraft(salaryId: string | null, year: number, month: number | null) {
  return useQuery({
    queryKey: keys.draft(salaryId ?? "", year, month ?? 0),
    queryFn: async () =>
      toDraft(
        await unwrap(
          api.GET("/api/Payslip/draft", {
            params: { query: { SalaryId: salaryId ?? "", Year: year, Month: month ?? 0 } },
          }),
        ),
      ),
    enabled: salaryId !== null && month !== null,
    retry: false,
    staleTime: 0,
  });
}

function useInvalidatePayslips() {
  const queryClient = useQueryClient();
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: keys.all }),
      // O líquido é uma receita: lançamentos, saldos e resumos mudam junto
      queryClient.invalidateQueries({ queryKey: ["transactions"] }),
      queryClient.invalidateQueries({ queryKey: ["accounts"] }),
      queryClient.invalidateQueries({ queryKey: ["summary"] }),
    ]);
}

export function useSavePayslip() {
  const invalidate = useInvalidatePayslips();
  return useMutation({
    mutationFn: async ({ id, input }: { id?: string; input: PayslipInput }) => {
      const body = {
        year: input.year,
        month: input.month,
        payDate: input.payDate,
        accountId: input.accountId,
        categoryId: input.categoryId,
        grossAmount: fromCents(input.gross),
        items: toItems(input.lines),
      };
      const saved = id
        ? await unwrap(api.PUT("/api/Payslip/{id}", { params: { path: { id } }, body }))
        : await unwrap(api.POST("/api/Payslip", { body: { ...body, salaryId: input.salaryId } }));
      return toPayslip(saved);
    },
    onSuccess: invalidate,
  });
}

export function useDeletePayslip() {
  const invalidate = useInvalidatePayslips();
  return useMutation({
    mutationFn: (id: string) => unwrap(api.DELETE("/api/Payslip/{id}", { params: { path: { id } } })),
    onSuccess: invalidate,
  });
}
