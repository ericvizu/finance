// Valores em dinheiro: a API usa decimal em reais; os campos trabalham em centavos inteiros (sem erro de arredondamento)

const formatter = new Intl.NumberFormat("pt-BR", { minimumFractionDigits: 2, maximumFractionDigits: 2 });

/** Maior valor aceito nos campos: 999.999.999,99 (11 dígitos) */
export const MAX_MONEY_DIGITS = 11;

// 153700 → "1.537,00"; negativo com hífen comum ("-15,37")
export function formatCents(cents: number): string {
  const text = formatter.format(Math.abs(cents) / 100);
  return cents < 0 ? `-${text}` : text;
}

// 15.37 → "15,37" (valores que vêm da API)
export function formatMoney(value: number): string {
  return formatCents(toCents(value));
}

export function toCents(value: number): number {
  return Math.round(value * 100);
}

export function fromCents(cents: number): number {
  return cents / 100;
}

// Só os dígitos do que foi digitado viram centavos: "15,371" → 15371; zeros à esquerda somem
export function digitsToCents(text: string): number | null {
  const digits = text.replace(/\D/g, "").replace(/^0+/, "").slice(0, MAX_MONEY_DIGITS);
  return digits ? Number(digits) : null;
}
