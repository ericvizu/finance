import { ComboBox, type ComboOption } from "../../components/ui/ComboBox";
import { DateField } from "../../components/ui/DateField";
import { Select } from "../../components/ui/Select";
import { Button } from "../../components/ui/Button";
import { todayIso } from "../../lib/date";
import { invoiceLabel, invoicePeriodEnd, type Invoice } from "../invoices/invoicesApi";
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
  /** Faturas dos cartões: escolher uma usa o período dela (e o cartão) como filtro */
  invoices: Invoice[];
  hasFilters: boolean;
  onChange: (changes: Partial<TransactionFilters>) => void;
  onClear: () => void;
}

// Filtros da lista: período (de/até), tipo, conta e categoria. Filtrar por um grupo traz as subcategorias dele.
// "Fatura" preenche o período e a conta com os de uma fatura de cartão (ex.: Picpay de 26/11 a 28/12).
const INVOICES_PER_CARD = 6;
export function TransactionFiltersBar({
  filters,
  accountOptions,
  categoryOptions,
  invoices,
  hasFilters,
  onChange,
  onClear,
}: TransactionFiltersBarProps) {
  // As últimas faturas de cada cartão até a aberta hoje, a mais nova primeiro
  const today = todayIso();
  const recent = [...invoices]
    .filter((i) => i.periodStart <= today)
    .sort((a, b) => a.accountName.localeCompare(b.accountName) || b.closingDate.localeCompare(a.closingDate))
    .filter(
      (invoice, index, all) => all.findIndex((i) => i.accountId === invoice.accountId) + INVOICES_PER_CARD > index,
    );
  const invoiceOptions = recent.map((i) => ({ value: i.id, label: invoiceLabel(i) }));
  const selectedInvoice = recent.find(
    (i) => i.accountId === filters.accountId && i.periodStart === filters.from && invoicePeriodEnd(i) === filters.to,
  );

  return (
    <div className={styles.filters} role="group" aria-label="Filtros">
      {invoiceOptions.length > 0 && (
        <div className={styles.filterInvoice}>
          <Select
            label="Fatura"
            options={invoiceOptions}
            value={selectedInvoice?.id ?? null}
            placeholder="Escolher…"
            onChange={(id) => {
              const invoice = recent.find((i) => i.id === id);
              if (invoice)
                onChange({ from: invoice.periodStart, to: invoicePeriodEnd(invoice), accountId: invoice.accountId });
            }}
          />
        </div>
      )}
      <div className={styles.filterDate}>
        <DateField
          label="De"
          value={filters.from}
          isClearable={false}
          // Sem data, o filtro fica como estava (o período sempre tem começo e fim)
          onChange={(from) => from && onChange({ from, to: from > filters.to ? from : filters.to })}
        />
      </div>
      <div className={styles.filterDate}>
        <DateField
          label="Até"
          value={filters.to}
          isClearable={false}
          onChange={(to) => to && onChange({ to, from: to < filters.from ? to : filters.from })}
        />
      </div>
      <div className={styles.filterType}>
        <Select
          label="Tipo"
          options={TYPE_OPTIONS}
          value={filters.type ?? "all"}
          isClearable={filters.type !== null}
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
