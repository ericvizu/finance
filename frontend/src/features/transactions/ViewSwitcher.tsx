import { ToggleButton, ToggleButtonGroup } from "react-aria-components";
import { GitCommitVertical, Rows3, Table2 } from "lucide-react";
import type { TransactionView } from "./viewStorage";
import styles from "./TransactionsPage.module.css";

const VIEWS = [
  { id: "table", label: "Tabela", Icon: Table2 },
  { id: "day", label: "Por dia", Icon: Rows3 },
  { id: "timeline", label: "Linha do tempo", Icon: GitCommitVertical },
] as const;

// Troca de visualização: só ícones, no cabeçalho do painel (longe dos filtros); setas trocam entre eles
export function ViewSwitcher({
  value,
  onChange,
}: {
  value: TransactionView;
  onChange: (view: TransactionView) => void;
}) {
  return (
    <ToggleButtonGroup
      aria-label="Visualização"
      selectionMode="single"
      disallowEmptySelection
      selectedKeys={[value]}
      onSelectionChange={(keys) => {
        const [key] = [...keys];
        if (key !== undefined) onChange(key as TransactionView);
      }}
      className={styles.views}
    >
      {VIEWS.map(({ id, label, Icon }) => (
        <ToggleButton key={id} id={id} aria-label={label} className={styles.viewButton}>
          <span title={label}>
            <Icon size={16} aria-hidden />
          </span>
        </ToggleButton>
      ))}
    </ToggleButtonGroup>
  );
}
