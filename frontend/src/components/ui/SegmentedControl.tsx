import { ToggleButton, ToggleButtonGroup } from "react-aria-components";
import type { SelectOption } from "./Select";
import styles from "./SegmentedControl.module.css";

interface SegmentedControlProps<T extends string> {
  "aria-label": string;
  options: readonly SelectOption<T>[];
  value: T;
  onChange: (value: T) => void;
}

// Botões lado a lado com uma só opção ligada (ex.: Despesas | Receitas); setas trocam entre eles
export function SegmentedControl<T extends string>({ options, value, onChange, ...props }: SegmentedControlProps<T>) {
  return (
    <ToggleButtonGroup
      aria-label={props["aria-label"]}
      selectionMode="single"
      disallowEmptySelection
      selectedKeys={[value]}
      onSelectionChange={(keys) => {
        const [key] = [...keys];
        if (key !== undefined) onChange(key as T);
      }}
      className={styles.group}
    >
      {options.map((option) => (
        <ToggleButton key={option.value} id={option.value} className={styles.button}>
          {option.label}
        </ToggleButton>
      ))}
    </ToggleButtonGroup>
  );
}
