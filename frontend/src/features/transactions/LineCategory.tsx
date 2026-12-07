import { CategoryChip } from "./CategoryChip";
import type { CategoryLookup } from "./categoryLookup";
import type { ExpenseItem, TransactionLine } from "./transactionsApi";
import styles from "./TransactionsPage.module.css";

interface LineCategoryProps {
  line: TransactionLine;
  items: ExpenseItem[] | undefined;
  categories: CategoryLookup;
}

// Categoria da linha; numa compra mista, as categorias dos itens lado a lado (Energético · Pão de queijo)
export function LineCategory({ line, items, categories }: LineCategoryProps) {
  if (line.type === "Transfer") return <span className="muted">Transferência</span>;
  if (line.itemCount === 0) {
    return <CategoryChip category={categories.get(line.categoryId)} fallbackName={line.categoryName} />;
  }
  if (!items) return <span className="muted">…</span>;
  return (
    <span className={styles.itemChips}>
      {items.map((item) => (
        <CategoryChip key={item.id} category={categories.get(item.categoryId)} withGroup={false} />
      ))}
    </span>
  );
}
