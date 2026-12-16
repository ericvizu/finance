import { Button as AriaButton } from "react-aria-components";
import { ChevronDown, ChevronUp } from "lucide-react";
import { Cell, Column, DataTable, Row, TableBody, TableHeader } from "../../components/ui/Table";
import { formatDate } from "../../lib/date";
import { formatCents } from "../../lib/money";
import { CategoryChip } from "./CategoryChip";
import type { CategoryLookup } from "./categoryLookup";
import { lineAccountText } from "./format";
import { LineCategory } from "./LineCategory";
import { SignedAmount } from "./SignedAmount";
import type { ExpenseItem, TransactionLine } from "./transactionsApi";
import styles from "./TransactionsPage.module.css";
import { InstallmentTag } from "./InstallmentTag";
import { TagBadge } from "../tags/TagBadge";
import { useTagLookup } from "../tags/tagLookup";
import { RefundTag } from "./RefundTag";

// Linha da tabela: o lançamento ou, logo abaixo dele quando aberto, um dos seus itens
type TableRow =
  | { id: string; kind: "line"; line: TransactionLine }
  | { id: string; kind: "item"; line: TransactionLine; item: ExpenseItem };

interface TransactionTableProps {
  lines: TransactionLine[];
  items: Record<string, ExpenseItem[] | undefined>;
  categories: CategoryLookup;
  expanded: ReadonlySet<string>;
  onToggleExpanded: (key: string) => void;
  selected: ReadonlySet<string>;
  onSelectionChange: (keys: Set<string>) => void;
  emptyText: string;
  /** "single": clicar escolhe um, sem as caixas de seleção (ex.: na tela do Mês, para abrir o lançamento) */
  selectionMode?: "single" | "multiple";
}

// Visualização em tabela: data, descrição, categoria, conta e valor. "2 itens" abre os itens da compra mista.
export function TransactionTable({
  lines,
  items,
  categories,
  expanded,
  onToggleExpanded,
  selected,
  onSelectionChange,
  emptyText,
  selectionMode = "multiple",
}: TransactionTableProps) {
  const tags = useTagLookup();
  const rows: TableRow[] = lines.flatMap((line) => [
    { id: line.key, kind: "line" as const, line },
    ...(expanded.has(line.key) ? (items[line.id] ?? []) : []).map((item) => ({
      id: `${line.key}#${item.id}`,
      kind: "item" as const,
      line,
      item,
    })),
  ]);

  return (
    <DataTable
      aria-label="Lançamentos"
      selectionMode={selectionMode}
      selectedKeys={selected}
      onSelectionChange={(keys) =>
        onSelectionChange(new Set(keys === "all" ? lines.map((l) => l.key) : [...keys].map(String)))
      }
      // Linhas de item não são escolhidas: a edição é do lançamento inteiro
      disabledKeys={rows.filter((r) => r.kind === "item").map((r) => r.id)}
      disabledBehavior="selection"
    >
      <TableHeader>
        <Column>Data</Column>
        <Column isRowHeader>Descrição</Column>
        <Column>Categoria</Column>
        <Column>Conta</Column>
        <Column align="end">Valor</Column>
      </TableHeader>
      <TableBody
        items={rows}
        // As linhas ficam em cache pelo item: categorias e itens que chegam depois precisam avisar que mudaram
        dependencies={[items, categories.all.length, tags.all.length]}
        renderEmptyState={() => emptyText}
      >
        {(row) =>
          row.kind === "item" ? (
            <Row id={row.id}>
              <Cell />
              <Cell>
                <span className={styles.itemRow}>
                  ↳ {row.item.description || tags.get(row.item.tagId)?.name || "item"}
                  <TagBadge
                    name={row.item.description ? tags.get(row.item.tagId)?.name : null}
                    quantity={row.item.quantity}
                  />
                </span>
              </Cell>
              <Cell>
                <CategoryChip category={categories.get(row.item.categoryId)} />
              </Cell>
              <Cell />
              <Cell numeric align="end">
                <span className="muted">{formatCents(row.item.amount)}</span>
              </Cell>
            </Row>
          ) : (
            <Row id={row.id}>
              <Cell numeric>
                <span className="muted">{formatDate(row.line.date)}</span>
              </Cell>
              <Cell>
                <span className={styles.desc}>
                  <span className={styles.descText}>
                    {row.line.description || <span className="muted">Sem descrição</span>}
                  </span>
                  <TagBadge name={row.line.tagName} quantity={row.line.quantity} />
                  <InstallmentTag line={row.line} />
                  <RefundTag line={row.line} />
                  {row.line.itemCount > 0 && (
                    <AriaButton
                      className={styles.itemTag}
                      aria-expanded={expanded.has(row.line.key)}
                      onPress={() => onToggleExpanded(row.line.key)}
                    >
                      {row.line.itemCount} itens
                      {expanded.has(row.line.key) ? <ChevronUp size={12} /> : <ChevronDown size={12} />}
                    </AriaButton>
                  )}
                </span>
              </Cell>
              <Cell>
                <LineCategory line={row.line} items={items[row.line.id]} categories={categories} />
              </Cell>
              <Cell>
                <span className={styles.account}>{lineAccountText(row.line)}</span>
              </Cell>
              <Cell numeric align="end">
                <SignedAmount line={row.line} />
              </Cell>
            </Row>
          )
        }
      </TableBody>
    </DataTable>
  );
}
