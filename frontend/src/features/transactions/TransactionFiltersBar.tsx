import { ComboBox, type ComboOption } from "../../components/ui/ComboBox";
import { DateField } from "../../components/ui/DateField";
import { Select } from "../../components/ui/Select";
import { Button } from "../../components/ui/Button";
import type { TransactionFilters, TransactionType } from "./transactionsApi";
import styles from "./TransactionsPage.module.css";

const TYPE_OPTIONS = [
  { value: "all", label: "Tudo" },
  { value: "Expense", label: "Despesas" },
  { value: "Income", label: "Receitas" },
  { value: "Transfer", label: "Transferências" },
] as const;

interface TransactionFiltersBarProps {
  filters: TransactionFilters;
  accountOptions: ComboOption[];
  categoryOptions: ComboOption[];
  hasFilters: boolean;
  onChange: (changes: Partial<TransactionFilters>) => void;
  onClear: () => void;
}

// Filtros da lista: período (de/até), tipo, conta e categoria. Filtrar por um grupo traz as subcategorias dele.
export function TransactionFiltersBar({
  filters,
  accountOptions,
  categoryOptions,
  hasFilters,
  onChange,
  onClear,
}: TransactionFiltersBarProps) {
  return (
    <div className={styles.filters} role="group" aria-label="Filtros">
      <div className={styles.filterDate}>
        <DateField
          label="De"
          value={filters.from}
          // Sem data, o filtro fica como estava (o período sempre tem começo e fim)
          onChange={(from) => from && onChange({ from, to: from > filters.to ? from : filters.to })}
        />
      </div>
      <div className={styles.filterDate}>
        <DateField
          label="Até"
          value={filters.to}
          onChange={(to) => to && onChange({ to, from: to < filters.from ? to : filters.from })}
        />
      </div>
      <div className={styles.filterType}>
        <Select
          label="Tipo"
          options={TYPE_OPTIONS}
          value={filters.type ?? "all"}
          onChange={(value) => {
            const type = value === "all" || value === null ? null : (value as TransactionType);
            onChange({ type });
          }}
        />
      </div>
      <div className={styles.filterCombo}>
        <ComboBox
          label="Conta"
          options={accountOptions}
          value={filters.accountId}
          onChange={(accountId) => onChange({ accountId })}
          placeholder="Todas"
        />
      </div>
      <div className={styles.filterCombo}>
        <ComboBox
          label="Categoria"
          options={categoryOptions}
          value={filters.categoryId}
          onChange={(categoryId) => onChange({ categoryId })}
          placeholder="Todas"
        />
      </div>
      {hasFilters && (
        <Button size="sm" variant="ghost" onPress={onClear}>
          Limpar filtros
        </Button>
      )}
    </div>
  );
}
