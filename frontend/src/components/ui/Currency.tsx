import { formatCents } from "../../lib/money";

interface CurrencyProps {
  /** Centavos */
  cents: number;
  /** Põe o "+" nos positivos (sobras) */
  signed?: boolean;
}

// Valor de destaque (indicadores e totais) com o "R$" menor e mais claro que o número: "R$ 1.537,00", "+R$ 2.700,00"
export function Currency({ cents, signed = false }: CurrencyProps) {
  const sign = cents < 0 ? "-" : signed && cents > 0 ? "+" : "";
  return (
    <span className="currency">
      {sign}
      <span className="currencySymbol">R$</span>
      {formatCents(Math.abs(cents))}
    </span>
  );
}
