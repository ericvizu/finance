import { formatCents } from "../../lib/money";
import { TextField } from "./TextField";

export const MAX_QUANTITY = 999;

interface QuantityFieldProps {
  label?: string;
  "aria-label"?: string;
  /** null = não informada (vale 1) */
  value: number | null;
  onChange: (value: number | null) => void;
  /** Valor da compra em centavos: com mais de uma unidade, mostra quanto saiu cada uma */
  amount?: number | null;
}

// Quantas unidades foram compradas (3 pães de queijo): só dígitos, de 1 a 999; vazio vale 1
export function QuantityField({ label, value, onChange, amount, ...props }: QuantityFieldProps) {
  const each = amount && value && value > 1 ? `${formatCents(Math.round(amount / value))} cada` : undefined;
  return (
    <TextField
      label={label}
      aria-label={props["aria-label"]}
      value={value === null ? "" : String(value)}
      onChange={(text) => {
        const digits = text.replace(/\D/g, "").replace(/^0+/, "").slice(0, 3);
        onChange(digits ? Math.min(Number(digits), MAX_QUANTITY) : null);
      }}
      inputMode="numeric"
      placeholder="1"
      description={label ? each : undefined}
    />
  );
}
