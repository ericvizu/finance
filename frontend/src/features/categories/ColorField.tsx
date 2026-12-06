import { Radio, RadioGroup } from "react-aria-components";
import { Ban, Check } from "lucide-react";
import type { CSSProperties } from "react";
import { FieldLabel } from "../../components/ui/TextField";
import styles from "../../components/ui/field.module.css";
import local from "./CategoriesPage.module.css";
import { GROUP_COLORS } from "./categoriesApi";

const NAMES: Record<string, string> = {
  "#d1495b": "Vermelho",
  "#e9a23b": "Laranja",
  "#5b6ee1": "Azul",
  "#8e6cc4": "Roxo",
  "#2a9d8f": "Verde-azulado",
  "#8d99ae": "Cinza",
  "#2f8a4c": "Verde",
};

const NONE = "none";

interface ColorFieldProps {
  value: string | null;
  onChange: (color: string | null) => void;
}

// Cor do grupo: bolinhas para escolher (setas trocam), ou sem cor
export function ColorField({ value, onChange }: ColorFieldProps) {
  // Cor que veio da API fora da paleta continua aparecendo como opção
  const colors = value && !GROUP_COLORS.includes(value) ? [...GROUP_COLORS, value] : GROUP_COLORS;
  return (
    <RadioGroup
      value={value ?? NONE}
      onChange={(v) => onChange(v === NONE ? null : v)}
      orientation="horizontal"
      className={styles.field}
    >
      <FieldLabel label="Cor" />
      <div className={local.swatches}>
        <Radio value={NONE} aria-label="Sem cor" className={`${local.swatch} ${local.noColor}`}>
          <Ban size={14} aria-hidden />
        </Radio>
        {colors.map((color) => (
          <Radio
            key={color}
            value={color}
            aria-label={NAMES[color] ?? color}
            className={local.swatch}
            style={{ "--c": color } as CSSProperties}
          >
            {({ isSelected }) => isSelected && <Check size={14} aria-hidden />}
          </Radio>
        ))}
      </div>
    </RadioGroup>
  );
}
