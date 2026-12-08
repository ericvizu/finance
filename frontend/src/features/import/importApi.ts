import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";
import type { components } from "../../lib/api/schema";
import { fromCents, toCents } from "../../lib/money";
import type { CategoryType } from "../categories/categoriesApi";

// Importação por planilha modelo (api/Import): baixar o modelo, a prévia do arquivo preenchido e importar

export type ImportRowError = components["schemas"]["ImportRowError"];
export type TemplateFormat = "xlsx" | "csv";

export interface ImportRow {
  /** Linha na planilha (a dos títulos é a 1) */
  line: number;
  /** yyyy-mm-dd; null quando a data está vazia ou errada */
  date: string | null;
  /** null quando o tipo está errado */
  type: CategoryType | null;
  description: string;
  /** Centavos; null quando o valor está vazio ou errado */
  amount: number | null;
  accountName: string;
  /** null = nome que o app não conhece (ou vazio) */
  accountId: string | null;
  /** Vazio = sem categoria */
  categoryName: string;
  categoryId: string | null;
  errors: ImportRowError[];
}

export interface UnknownName {
  name: string;
  /** Tipo das linhas (só nas categorias) */
  type: CategoryType | null;
  lines: number;
  suggestionId: string | null;
  suggestionName: string | null;
}

export interface ImportPreview {
  rows: ImportRow[];
  unknownAccounts: UnknownName[];
  unknownCategories: UnknownName[];
}

export interface ImportRowInput {
  line: number;
  type: CategoryType;
  date: string;
  description: string;
  /** Centavos */
  amount: number;
  accountId: string;
  categoryId: string | null;
}

export interface ImportResult {
  expenseCount: number;
  incomeCount: number;
  /** Centavos */
  totalExpense: number;
  totalIncome: number;
}

// Como o backend compara nomes: sem acentos, minúsculo, um espaço só
export const normalizeName = (name: string) =>
  name
    .trim()
    .normalize("NFD")
    .replace(/\p{Mn}/gu, "")
    .replace(/\s+/g, " ")
    .toLowerCase();

export const ROW_ERRORS: Record<ImportRowError, string> = {
  MissingDate: "Sem data",
  InvalidDate: "Data inválida",
  MissingAmount: "Sem valor",
  InvalidAmount: "Valor inválido",
  InvalidType: "Tipo não é Despesa nem Receita",
  MissingAccount: "Sem conta",
  CategoryOfOtherType: "Categoria do outro tipo",
  DescriptionTooLong: "Descrição com mais de 255 letras",
};

type UnknownNameResponse = components["schemas"]["ImportUnknownNameResponse"];

const toUnknown = (u: UnknownNameResponse): UnknownName => ({
  name: u.name ?? "",
  type: u.type ?? null,
  lines: u.lines ?? 0,
  suggestionId: u.suggestionId ?? null,
  suggestionName: u.suggestionName ?? null,
});

// O navegador baixa o modelo como modelo-importacao.xlsx / .csv (o .xlsx já vem com as contas e categorias do usuário)
export async function downloadTemplate(format: TemplateFormat) {
  const blob = await unwrap(
    api.GET("/api/Import/template", { params: { query: { Format: format } }, parseAs: "blob" }),
  );
  const url = URL.createObjectURL(blob as Blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = `modelo-importacao.${format}`;
  link.click();
  // Liberado depois do clique: soltar na hora pode cancelar o download em alguns navegadores
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

export function usePreviewImport() {
  return useMutation({
    mutationFn: async (file: File): Promise<ImportPreview> => {
      const r = await unwrap(
        api.POST("/api/Import/preview", {
          body: { File: "" },
          bodySerializer: () => {
            const form = new FormData();
            form.append("file", file);
            return form;
          },
        }),
      );
      return {
        rows: (r.rows ?? []).map((row) => ({
          line: row.line ?? 0,
          date: row.date ?? null,
          type: row.type ?? null,
          description: row.description ?? "",
          amount: row.amount == null ? null : toCents(row.amount),
          accountName: row.accountName ?? "",
          accountId: row.accountId ?? null,
          categoryName: row.categoryName ?? "",
          categoryId: row.categoryId ?? null,
          errors: row.errors ?? [],
        })),
        unknownAccounts: (r.unknownAccounts ?? []).map(toUnknown),
        unknownCategories: (r.unknownCategories ?? []).map(toUnknown),
      };
    },
  });
}

export function useImport() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (rows: ImportRowInput[]): Promise<ImportResult> => {
      const r = await unwrap(
        api.POST("/api/Import", {
          body: { rows: rows.map((row) => ({ ...row, amount: fromCents(row.amount) })) },
        }),
      );
      return {
        expenseCount: r.expenseCount ?? 0,
        incomeCount: r.incomeCount ?? 0,
        totalExpense: toCents(r.totalExpense ?? 0),
        totalIncome: toCents(r.totalIncome ?? 0),
      };
    },
    // Lançamentos novos mexem em quase tudo: lista, resumos, saldos, faturas, cofrinhos
    onSuccess: () => queryClient.invalidateQueries(),
  });
}
