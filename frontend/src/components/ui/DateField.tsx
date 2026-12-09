import { useRef, useState } from "react";
import {
  Button as AriaButton,
  Calendar,
  CalendarCell,
  CalendarGrid,
  CalendarGridBody,
  CalendarGridHeader,
  CalendarHeaderCell,
  Dialog,
  Group,
  Heading,
  Input,
  Popover,
  TextField as AriaTextField,
} from "react-aria-components";
import { CalendarDate, parseDate as toCalendarDate, today, getLocalTimeZone } from "@internationalized/date";
import { CalendarDays, ChevronLeft, ChevronRight } from "lucide-react";
import { FieldClear } from "./FieldClear";
import { FieldHelp, FieldLabel, type FieldBaseProps } from "./TextField";
import { formatDate, maskDate, parseDate, partialMonth, resolveDate, todayIso } from "../../lib/date";
import styles from "./field.module.css";
import dateStyles from "./DateField.module.css";

export interface DateFieldProps extends FieldBaseProps {
  /** Data no formato da API ("aaaa-mm-dd") ou null */
  value: string | null;
  onChange: (value: string | null) => void;
  placeholder?: string;
  isRequired?: boolean;
  isDisabled?: boolean;
  autoFocus?: boolean;
  /** Mostra o "×" que limpa o campo (padrão: quando não é obrigatório) */
  isClearable?: boolean;
  /** Avisa quando há texto que ainda não é uma data (incompleto ou inválido): o valor fica null, mas o campo não está vazio */
  onPendingChange?: (pending: boolean) => void;
  "aria-label"?: string;
}

// Data digitada ou escolhida no calendário. Digitar "15032026" ou "15/03/2026" dá no mesmo (as barras entram sozinhas);
// ao sair do campo também valem "hoje", "ontem", "15/03" (ano atual) e "15" (mês atual).
// Alt + seta para baixo ou o ícone abrem o calendário, que já mostra o mês digitado.
export function DateField({
  label,
  description,
  errorMessage,
  value,
  onChange,
  placeholder = "dd/mm/aaaa",
  onPendingChange,
  isClearable: clearableProp,
  ...props
}: DateFieldProps) {
  const isClearable = clearableProp ?? !props.isRequired;
  const groupRef = useRef<HTMLDivElement>(null);
  const [text, setText] = useState(formatDate(value));
  const [invalid, setInvalid] = useState(false);
  const [open, setOpen] = useState(false);

  // Valor trocado por fora: o texto acompanha (o que o próprio campo avisou não conta)
  const [lastValue, setLastValue] = useState(value);
  if (value !== lastValue) {
    setLastValue(value);
    setText(formatDate(value));
    setInvalid(false);
  }

  function emit(next: string | null, typed: string) {
    setLastValue(next);
    if (next !== value) onChange(next);
    onPendingChange?.(next === null && typed.trim() !== "");
  }

  function handleChange(raw: string) {
    const masked = maskDate(raw);
    setText(masked);
    setInvalid(false);
    emit(parseDate(masked), masked); // incompleta = sem data por enquanto
  }

  function handleBlur() {
    if (!text.trim()) return;
    const resolved = resolveDate(text);
    if (resolved) {
      setText(formatDate(resolved));
      emit(resolved, text);
    } else {
      setInvalid(true);
    }
  }

  function choose(iso: string) {
    setText(formatDate(iso));
    setInvalid(false);
    emit(iso, iso);
    setOpen(false);
  }

  const selectedDate = value ? toCalendarDate(value) : null;
  const typedMonth = partialMonth(text);
  const focusDate =
    selectedDate ?? (typedMonth ? new CalendarDate(typedMonth.year, typedMonth.month, 1) : today(getLocalTimeZone()));
  const error = errorMessage ?? (invalid ? "Data inválida. Use dd/mm/aaaa." : undefined);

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
          placeholder={placeholder}
          autoComplete="off"
          onKeyDown={(e) => {
            if (e.altKey && e.key === "ArrowDown") {
              e.preventDefault();
              setOpen(true);
            }
          }}
        />
        {isClearable && !props.isDisabled && text && (
          <FieldClear
            label={label}
            onClear={() => {
              setText("");
              setInvalid(false);
              emit(null, "");
            }}
          />
        )}
        <AriaButton
          className={styles.trigger}
          aria-label="Abrir calendário"
          excludeFromTabOrder
          isDisabled={props.isDisabled}
          onPress={() => setOpen(true)}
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
        <Dialog aria-label="Calendário" className={dateStyles.dialog}>
          <Calendar
            value={selectedDate}
            onChange={(date) => choose(date.toString())}
            defaultFocusedValue={focusDate}
            autoFocus
          >
            <header className={dateStyles.header}>
              <AriaButton slot="previous" className={dateStyles.nav}>
                <ChevronLeft size={16} />
              </AriaButton>
              <Heading className={dateStyles.heading} />
              <AriaButton slot="next" className={dateStyles.nav}>
                <ChevronRight size={16} />
              </AriaButton>
            </header>
            <CalendarGrid weekdayStyle="narrow" className={dateStyles.grid}>
              <CalendarGridHeader>
                {(day) => <CalendarHeaderCell className={dateStyles.weekday}>{day}</CalendarHeaderCell>}
              </CalendarGridHeader>
              <CalendarGridBody>{(date) => <CalendarCell date={date} className={dateStyles.cell} />}</CalendarGridBody>
            </CalendarGrid>
          </Calendar>
          <div className={dateStyles.quick}>
            <AriaButton className={dateStyles.quickButton} onPress={() => choose(todayIso())}>
              Hoje
            </AriaButton>
            <AriaButton className={dateStyles.quickButton} onPress={() => choose(todayIso(-1))}>
              Ontem
            </AriaButton>
          </div>
          <p className={dateStyles.tip}>Digite 15032026 ou 15/03/2026 — tanto faz</p>
        </Dialog>
      </Popover>
    </AriaTextField>
  );
}
