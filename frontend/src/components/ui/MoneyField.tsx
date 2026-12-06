import { useState } from "react";
import { Group, Input, TextField as AriaTextField } from "react-aria-components";
import { FieldHelp, FieldLabel, type FieldBaseProps } from "./TextField";
import { digitsToCents, formatCents } from "../../lib/money";
import styles from "./field.module.css";
import moneyStyles from "./MoneyField.module.css";

export interface MoneyFieldProps extends FieldBaseProps {
  /** Valor em centavos (1537 = R$ 15,37) ou null quando vazio */
  value: number | null;
  onChange: (cents: number | null) => void;
  /** Aceita negativo: um "-" em qualquer ponto deixa o valor negativo; apagar o "-" volta a positivo */
  allowNegative?: boolean;
  placeholder?: string;
  isRequired?: boolean;
  isDisabled?: boolean;
  autoFocus?: boolean;
  "aria-label"?: string;
}

// Valor em reais digitando só números: os dois últimos dígitos são os centavos ("1537" vira 15,37)
export function MoneyField({
  label,
  description,
  errorMessage,
  value,
  onChange,
  allowNegative = false,
  placeholder = "0,00",
  ...props
}: MoneyFieldProps) {
  // Só o "-" digitado antes de qualquer número precisa ficar guardado; o resto sai do valor
  const [pendingMinus, setPendingMinus] = useState(false);
  const text = value === null ? (pendingMinus ? "-" : "") : formatCents(value);

  function handleChange(raw: string) {
    const negative = allowNegative && raw.includes("-");
    const cents = digitsToCents(raw);
    setPendingMinus(negative && cents === null);
    onChange(cents === null ? null : negative ? -cents : cents);
  }

  return (
    <AriaTextField
      {...props}
      value={text}
      onChange={handleChange}
      isInvalid={errorMessage ? true : undefined}
      className={styles.field}
    >
      <FieldLabel label={label} isRequired={props.isRequired} />
      <Group className={styles.control}>
        <span className={moneyStyles.currency} aria-hidden>
          R$
        </span>
        <Input
          className={`${styles.input} ${moneyStyles.input} num`}
          placeholder={placeholder}
          inputMode={allowNegative ? "text" : "numeric"}
          autoComplete="off"
        />
      </Group>
      <FieldHelp description={description} errorMessage={errorMessage} />
    </AriaTextField>
  );
}
