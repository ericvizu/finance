import { Cell, Column, DataTable, Row, TableBody, TableHeader } from "../../components/ui/Table";
import { formatDate } from "../../lib/date";
import { CategoryChip } from "./CategoryChip";
import type { CategoryLookup } from "./categoryLookup";
import { SignedAmount } from "./SignedAmount";
import type { TransactionLine } from "./transactionsApi";
import styles from "./TransactionsPage.module.css";

interface TransactionTableProps {
  lines: TransactionLine[];
  categories: CategoryLookup;
  emptyText: string;
}

// Visualização em tabela: data, descrição, categoria, conta e valor
export function TransactionTable({ lines, categories, emptyText }: TransactionTableProps) {
  return (
    <DataTable aria-label="Lançamentos">
      <TableHeader>
        <Column>Data</Column>
        <Column isRowHeader>Descrição</Column>
        <Column>Categoria</Column>
        <Column>Conta</Column>
        <Column align="end">Valor</Column>
      </TableHeader>
      <TableBody items={lines} renderEmptyState={() => emptyText}>
        {(line) => (
          <Row id={line.key}>
            <Cell numeric>
              <span className="muted">{formatDate(line.date)}</span>
            </Cell>
            <Cell truncate>
              {line.description || <span className="muted">Sem descrição</span>}
              {line.itemCount > 0 && <span className={styles.itemTag}>{line.itemCount} itens</span>}
            </Cell>
            <Cell>
              {line.itemCount > 0 ? (
                <span className="muted">nos itens</span>
              ) : (
                <CategoryChip category={categories.get(line.categoryId)} fallbackName={line.categoryName} />
              )}
            </Cell>
            <Cell>
              <span className={styles.account}>{line.accountName}</span>
            </Cell>
            <Cell numeric align="end">
              <SignedAmount line={line} />
            </Cell>
          </Row>
        )}
      </TableBody>
    </DataTable>
  );
}
