import type { Key } from "react-aria-components";
import {
  Button as AriaButton,
  ListBox,
  ListBoxItem,
  Popover,
  Select as AriaSelect,
  SelectValue,
  type SelectProps as AriaSelectProps,
} from "react-aria-components";
import { Check, ChevronDown } from "lucide-react";
import { FieldClear } from "./FieldClear";
import { FieldHelp, FieldLabel, type FieldBaseProps } from "./TextField";
import styles from "./field.module.css";
import selectStyles from "./Select.module.css";

export interface SelectOption<T extends string = string> {
  value: T;
  label: string;
}

export interface SelectProps<T extends string>
  extends
    FieldBaseProps,
    Omit<
      AriaSelectProps<SelectOption<T>>,
      "className" | "children" | "items" | "value" | "onChange" | "isInvalid" | "selectionMode"
    > {
  options: readonly SelectOption<T>[];
  value: T | null;
  onChange: (value: T | null) => void;
  placeholder?: string;
  /** Mostra o "×" que volta para nenhum valor (opt-in: muitos selects sempre têm um valor) */
  isClearable?: boolean;
}

// Lista fechada de opções (tipo da conta, tipo da categoria…), com teclado e leitor de tela.
// Opcional e com valor: um "×" limpa (no teclado, Delete ou Backspace no campo)
export function Select<T extends string>({
  label,
  description,
  errorMessage,
  options,
  value,
  onChange,
  placeholder = "Escolha…",
  isClearable = false,
  ...props
}: SelectProps<T>) {
  const clearable = isClearable && !props.isDisabled && value !== null;
  return (
    <AriaSelect
      {...props}
      value={value}
      onChange={(key: Key | null) => onChange(key === null ? null : (key as T))}
      placeholder={placeholder}
      isInvalid={errorMessage ? true : undefined}
      className={styles.field}
    >
      <FieldLabel label={label} isRequired={props.isRequired} />
      <div className={selectStyles.wrap}>
        <AriaButton
          className={`${styles.control} ${selectStyles.button}`}
          data-clearable={clearable || undefined}
          onKeyDown={(e) => {
            if (clearable && (e.key === "Delete" || e.key === "Backspace")) onChange(null);
          }}
        >
          <SelectValue className={selectStyles.value} />
          <ChevronDown size={16} className={styles.icon} aria-hidden />
        </AriaButton>
        {clearable && (
          <span className={selectStyles.clearSlot}>
            <FieldClear label={label} onClear={() => onChange(null)} />
          </span>
        )}
      </div>
      <FieldHelp description={description} errorMessage={errorMessage} />
      <Popover className={styles.popover} offset={6}>
        <ListBox className={styles.listbox} items={options.map((o) => ({ ...o, id: o.value }))}>
          {(option) => (
            <ListBoxItem id={option.value} textValue={option.label} className={styles.option}>
              {({ isSelected }) => (
                <>
                  {option.label}
                  {isSelected && <Check size={14} className={styles.check} aria-hidden />}
                </>
              )}
            </ListBoxItem>
          )}
        </ListBox>
      </Popover>
    </AriaSelect>
  );
}
