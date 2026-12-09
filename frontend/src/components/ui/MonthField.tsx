import { useRef, useState } from "react";
import {
  Button as AriaButton,
  Dialog,
  Group,
  Heading,
  Input,
  Popover,
  TextField as AriaTextField,
} from "react-aria-components";
import { CalendarDays, ChevronLeft, ChevronRight } from "lucide-react";
import { FieldClear } from "./FieldClear";
import { FieldHelp, FieldLabel, type FieldBaseProps } from "./TextField";
import { toIsoDate } from "../../lib/date";
import styles from "./field.module.css";
import dateStyles from "./DateField.module.css";
import monthStyles from "./MonthField.module.css";

const SHORT_MONTHS = ["jan", "fev", "mar", "abr", "mai", "jun", "jul", "ago", "set", "out", "nov", "dez"];

export interface MonthFieldProps extends FieldBaseProps {
  /** Primeiro dia do mês no formato da API ("aaaa-mm-01") ou null */
  value: string | null;
  onChange: (value: string | null) => void;
  /** Campo opcional: o que null quer dizer (ex.: "Sem fim"); vira um botão no seletor */
  emptyLabel?: string;
  isRequired?: boolean;
  isDisabled?: boolean;
  /** Mostra o "×" que limpa o campo (padrão: quando não é obrigatório) */
  isClearable?: boolean;
  "aria-label"?: string;
}

const format = (iso: string | null) => (iso ? `${iso.slice(5, 7)}/${iso.slice(0, 4)}` : "");

// "0727" ou "072027" → "07/2027" enquanto digita
function mask(raw: string): string {
  const digits = raw.replace(/\D/g, "").slice(0, 6);
  return digits.length > 2 ? `${digits.slice(0, 2)}/${digits.slice(2)}` : digits;
}

// "07/2027" (ou "7/27") → "2027-07-01"; null se não for um mês válido
function parse(text: string): string | null {
  const match = /^(\d{1,2})\/(\d{2}|\d{4})$/.exec(text.trim());
  if (!match) return null;
  const month = Number(match[1]);
  const year = match[2].length === 2 ? 2000 + Number(match[2]) : Number(match[2]);
  return month >= 1 && month <= 12 && year >= 2000 && year <= 2100 ? toIsoDate(year, month, 1) : null;
}

// Mês e ano num campo só: digitar 07/2027 (ou 072027) ou escolher na grade de meses, com as setas para trocar o ano.
// Opcional (emptyLabel): vazio vale como "Sem fim", e o seletor tem um botão para isso.
export function MonthField({
  label,
  description,
  errorMessage,
  value,
  onChange,
  emptyLabel,
  isClearable: clearableProp,
  ...props
}: MonthFieldProps) {
  const isClearable = clearableProp ?? !props.isRequired;
  const groupRef = useRef<HTMLDivElement>(null);
  const [text, setText] = useState(format(value));
  const [invalid, setInvalid] = useState(false);
  const [open, setOpen] = useState(false);
  const [year, setYear] = useState(() => Number(value?.slice(0, 4) ?? new Date().getFullYear()));

  // Valor trocado por fora: o texto acompanha
  const [lastValue, setLastValue] = useState(value);
  if (value !== lastValue) {
    setLastValue(value);
    setText(format(value));
    setInvalid(false);
  }

  function emit(next: string | null) {
    setLastValue(next);
    if (next !== value) onChange(next);
  }

  function handleChange(raw: string) {
    const masked = mask(raw);
    setText(masked);
    setInvalid(false);
    const parsed = masked.length === 7 ? parse(masked) : null;
    if (parsed) emit(parsed);
    else if (!masked) emit(null);
  }

  function handleBlur() {
    if (!text.trim()) return emit(null);
    const parsed = parse(text);
    if (parsed) {
      setText(format(parsed));
      emit(parsed);
    } else {
      setInvalid(true);
    }
  }

  function choose(next: string | null) {
    setText(format(next));
    setInvalid(false);
    emit(next);
    setOpen(false);
  }

  function openPicker() {
    setYear(Number((value ?? parse(text))?.slice(0, 4) ?? new Date().getFullYear()));
    setOpen(true);
  }

  const error = errorMessage ?? (invalid ? "Mês inválido. Use mm/aaaa (ex.: 07/2027)." : undefined);
  const selectedMonth = value && Number(value.slice(0, 4)) === year ? Number(value.slice(5, 7)) : null;
  const [now] = useState(() => new Date());

  return (
    <AriaTextField
      {...props}
      value={text}
      onChange={handleChange}
      onBlur={handleBlur}
      isInvalid={error ? true : undefined}
      className={styles.field}
    >
      <FieldLabel label={label} isRequired={props.isRequired} />
      <Group ref={groupRef} className={styles.control}>
        <Input
          className={`${styles.input} num`}
          placeholder={emptyLabel ?? "mm/aaaa"}
          autoComplete="off"
          inputMode="numeric"
          onKeyDown={(e) => {
            if (e.altKey && e.key === "ArrowDown") {
              e.preventDefault();
              openPicker();
            }
          }}
        />
        {isClearable && !props.isDisabled && text && <FieldClear label={label} onClear={() => choose(null)} />}
        <AriaButton
          className={styles.trigger}
          aria-label="Escolher o mês"
          excludeFromTabOrder
          isDisabled={props.isDisabled}
          onPress={openPicker}
        >
          <CalendarDays size={15} />
        </AriaButton>
      </Group>
      <FieldHelp description={description} errorMessage={error} />
      <Popover
        triggerRef={groupRef}
        isOpen={open}
        onOpenChange={setOpen}
        placement="bottom end"
        offset={6}
        className={dateStyles.popover}
      >
        <Dialog aria-label={`${label ?? "Mês"}: escolher o mês`} className={dateStyles.dialog}>
          <header className={dateStyles.header}>
            <AriaButton className={dateStyles.nav} aria-label="Ano anterior" onPress={() => setYear((y) => y - 1)}>
              <ChevronLeft size={16} />
            </AriaButton>
            <Heading className={`${dateStyles.heading} num`} aria-live="polite">
              {year}
            </Heading>
            <AriaButton className={dateStyles.nav} aria-label="Próximo ano" onPress={() => setYear((y) => y + 1)}>
              <ChevronRight size={16} />
            </AriaButton>
          </header>
          <div className={monthStyles.grid}>
            {SHORT_MONTHS.map((name, i) => (
              <AriaButton
                key={name}
                className={monthStyles.month}
                data-selected={selectedMonth === i + 1 || undefined}
                data-current={(year === now.getFullYear() && i === now.getMonth()) || undefined}
                aria-label={`${name}/${year}`}
                aria-pressed={selectedMonth === i + 1}
                autoFocus={selectedMonth ? selectedMonth === i + 1 : i === 0}
                onPress={() => choose(toIsoDate(year, i + 1, 1))}
              >
                {name}
              </AriaButton>
            ))}
          </div>
          {emptyLabel && (
            <div className={dateStyles.quick}>
              <AriaButton className={dateStyles.quickButton} onPress={() => choose(null)}>
                {emptyLabel}
              </AriaButton>
            </div>
          )}
          <p className={dateStyles.tip}>Ou digite 07/2027</p>
        </Dialog>
      </Popover>
    </AriaTextField>
  );
}
