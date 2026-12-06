import type { CSSProperties } from "react";
import type { CategoryInfo } from "./categoryLookup";
import styles from "./CategoryChip.module.css";

interface CategoryChipProps {
  category: CategoryInfo | undefined;
  /** Mostra o grupo antes do nome ("Comida › Mercado") */
  withGroup?: boolean;
  /** Nome a mostrar se a categoria não estiver na lista (ex.: o nome que veio na linha) */
  fallbackName?: string | null;
}

// Bolinha com a cor do grupo + nome da categoria
export function CategoryChip({ category, withGroup = true, fallbackName }: CategoryChipProps) {
  if (!category) {
    return fallbackName ? (
      <span className={styles.chip}>
        <i className={styles.dot} aria-hidden />
        {fallbackName}
      </span>
    ) : (
      <span className={styles.none}>Sem categoria</span>
    );
  }
  return (
    <span className={styles.chip} style={{ "--c": category.color ?? "var(--faint)" } as CSSProperties}>
      <i className={styles.dot} aria-hidden />
      {withGroup && category.groupName && <span className={styles.group}>{category.groupName} ›</span>}
      <span className={styles.name}>{category.name}</span>
    </span>
  );
}
