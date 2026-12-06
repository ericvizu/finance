import type { ReactNode } from "react";
import {
  Cell as AriaCell,
  Checkbox,
  Collection,
  Column as AriaColumn,
  Row as AriaRow,
  Table as AriaTable,
  TableBody as AriaTableBody,
  TableHeader as AriaTableHeader,
  useTableOptions,
  type CellProps as AriaCellProps,
  type ColumnProps as AriaColumnProps,
  type RowProps as AriaRowProps,
  type TableBodyProps as AriaTableBodyProps,
  type TableHeaderProps as AriaTableHeaderProps,
  type TableProps as AriaTableProps,
} from "react-aria-components";
import { Check, Minus } from "lucide-react";
import styles from "./Table.module.css";

type Align = "start" | "end";

// Tabela do app. Com selectionMode="multiple" ganha a coluna de caixas de seleção:
// clicar na linha escolhe só ela (abre a edição), Ctrl/Cmd + clique ou a caixa juntam várias, Shift + clique pega um intervalo.
export function DataTable({ selectionBehavior = "replace", ...props }: Omit<AriaTableProps, "className">) {
  return (
    <div className={styles.scroll}>
      <AriaTable {...props} selectionBehavior={selectionBehavior} className={styles.table} />
    </div>
  );
}

export function TableHeader<T extends object>({
  columns,
  children,
  ...props
}: Omit<AriaTableHeaderProps<T>, "className">) {
  const { selectionMode } = useTableOptions();
  return (
    <AriaTableHeader {...props}>
      {selectionMode === "multiple" && (
        <AriaColumn className={`${styles.column} ${styles.checkCell}`} aria-label="Seleção">
          <SelectionCheckbox label="Selecionar todos" />
        </AriaColumn>
      )}
      {columns ? <Collection items={columns}>{children}</Collection> : (children as ReactNode)}
    </AriaTableHeader>
  );
}

export interface ColumnProps extends Omit<AriaColumnProps, "className"> {
  align?: Align;
}

export function Column({ align = "start", ...props }: ColumnProps) {
  return <AriaColumn {...props} className={styles.column} data-align={align} />;
}

export function TableBody<T extends object>({
  renderEmptyState = () => "Nada por aqui.",
  ...props
}: Omit<AriaTableBodyProps<T>, "className">) {
  return (
    <AriaTableBody
      {...props}
      renderEmptyState={(state) => <div className={styles.empty}>{renderEmptyState(state)}</div>}
      className={styles.body}
    />
  );
}

export function Row<T extends object>({ columns, children, ...props }: Omit<AriaRowProps<T>, "className">) {
  const { selectionMode } = useTableOptions();
  return (
    <AriaRow {...props} className={styles.row}>
      {selectionMode === "multiple" && (
        <AriaCell className={`${styles.cell} ${styles.checkCell}`}>
          <SelectionCheckbox label="Selecionar" />
        </AriaCell>
      )}
      {columns ? <Collection items={columns}>{children}</Collection> : (children as ReactNode)}
    </AriaRow>
  );
}

export interface CellProps extends Omit<AriaCellProps, "className"> {
  align?: Align;
  /** Números alinhados (valores, datas) */
  numeric?: boolean;
  /** Corta o texto longo com reticências */
  truncate?: boolean;
}

export function Cell({ align = "start", numeric, truncate, ...props }: CellProps) {
  const className = [styles.cell, numeric && "num", truncate && styles.truncate].filter(Boolean).join(" ");
  return <AriaCell {...props} className={className} data-align={align} />;
}

function SelectionCheckbox({ label }: { label: string }) {
  return (
    <Checkbox slot="selection" aria-label={label} className={styles.checkbox}>
      {({ isSelected, isIndeterminate }) => (
        <span className={styles.box} aria-hidden>
          {isIndeterminate ? <Minus size={11} strokeWidth={3} /> : isSelected && <Check size={11} strokeWidth={3} />}
        </span>
      )}
    </Checkbox>
  );
}
