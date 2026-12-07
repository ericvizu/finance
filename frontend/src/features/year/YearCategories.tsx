import { useState, type CSSProperties } from "react";
import { ChevronRight } from "lucide-react";
import { Panel } from "../../components/ui/Panel";
import { monthName } from "../../lib/date";
import { formatCents } from "../../lib/money";
import type { CategoryLookup } from "../transactions/categoryLookup";
import type { YearCategoryGroup } from "./yearApi";
import tableStyles from "./YearTable.module.css";
import styles from "./YearCategories.module.css";

interface YearCategoriesProps {
  groups: YearCategoryGroup[];
  lookup: CategoryLookup;
  /** Mês em andamento (coluna destacada) */
  currentMonth: number | null;
  /** Meses que já passaram ou estão em andamento (base da média) */
  elapsed: number;
}

const MONTHS = Array.from({ length: 12 }, (_, i) => i + 1);
const short = (month: number) => monthName(month).slice(0, 3);

// Zero vira um traço para a tabela não ficar cheia de 0,00
function Money({ cents }: { cents: number }) {
  return cents === 0 ? <span className={tableStyles.empty}>—</span> : <>{formatCents(cents)}</>;
}

// Para onde foi no ano: cada grupo de categorias mês a mês (Saúde = Remédio + Unimed + Psicóloga), abrindo
// nas subcategorias; total e média por mês na direita
export function YearCategories({ groups, lookup, currentMonth, elapsed }: YearCategoriesProps) {
  const [open, setOpen] = useState<ReadonlySet<string>>(new Set());
  const average = (cents: number) => (elapsed > 0 ? Math.round(cents / elapsed) : 0);
  const toggle = (key: string) =>
    setOpen((current) => {
      const next = new Set(current);
      if (next.has(key)) next.delete(key);
      else next.add(key);
      return next;
    });
  const monthClass = (month: number) => `${tableStyles.r} ${month === currentMonth ? styles.currentCol : ""}`;

  return (
    <Panel title="Por categoria" subtitle="grupos mês a mês; clique num grupo para ver as subcategorias">
      {groups.length === 0 ? (
        <p className={styles.none}>Nenhum gasto neste ano.</p>
      ) : (
        <div className={tableStyles.scroll}>
          <table className={`${tableStyles.table} ${styles.table} num`}>
            <thead>
              <tr>
                <th>Categoria</th>
                {MONTHS.map((m) => (
                  <th key={m} className={monthClass(m)}>
                    {short(m)}
                  </th>
                ))}
                <th className={tableStyles.r}>Total</th>
                {elapsed > 0 && <th className={tableStyles.r}>Média</th>}
              </tr>
            </thead>
            <tbody>
              {groups.map((group) => {
                const key = group.categoryId ?? "none";
                const isOpen = open.has(key);
                // Categoria solta (sem subcategorias com gasto): nada para abrir
                const expandable = group.categories.length > 1 || group.categories[0]?.categoryId !== group.categoryId;
                const name = group.categoryId
                  ? (group.name ?? lookup.get(group.categoryId)?.name ?? "Grupo")
                  : "Sem categoria";
                const color = group.color ?? lookup.get(group.categoryId)?.color ?? "var(--faint)";
                return [
                  <tr
                    key={key}
                    className={`${styles.group} ${expandable ? "" : styles.flat}`}
                    style={{ "--c": color } as CSSProperties}
                    onClick={expandable ? () => toggle(key) : undefined}
                  >
                    <td className={tableStyles.month}>
                      <button
                        type="button"
                        className={styles.toggle}
                        aria-expanded={expandable ? isOpen : undefined}
                        disabled={!expandable}
                        onClick={(e) => {
                          e.stopPropagation();
                          toggle(key);
                        }}
                      >
                        <span className={styles.chevronBox}>
                          {expandable && (
                            <ChevronRight
                              size={14}
                              className={`${styles.chevron} ${isOpen ? styles.chevronOpen : ""}`}
                              aria-hidden
                            />
                          )}
                        </span>
                        <i className={styles.dot} aria-hidden />
                        {name}
                      </button>
                    </td>
                    {MONTHS.map((m) => (
                      <td key={m} className={monthClass(m)}>
                        <Money cents={group.months[m - 1] ?? 0} />
                      </td>
                    ))}
                    <td className={`${tableStyles.r} ${styles.total}`}>{formatCents(group.total)}</td>
                    {elapsed > 0 && (
                      <td className={`${tableStyles.r} ${styles.avg}`}>{formatCents(average(group.total))}</td>
                    )}
                  </tr>,
                  ...(isOpen
                    ? group.categories.map((sub) => (
                        <tr key={`${key}-${sub.categoryId ?? "none"}`} className={styles.sub}>
                          <td className={styles.subName}>
                            {sub.categoryId === group.categoryId
                              ? "Direto no grupo"
                              : (sub.name ?? lookup.get(sub.categoryId)?.name ?? "Categoria")}
                          </td>
                          {MONTHS.map((m) => (
                            <td key={m} className={monthClass(m)}>
                              <Money cents={sub.months[m - 1] ?? 0} />
                            </td>
                          ))}
                          <td className={tableStyles.r}>{formatCents(sub.total)}</td>
                          {elapsed > 0 && (
                            <td className={`${tableStyles.r} ${styles.avg}`}>{formatCents(average(sub.total))}</td>
                          )}
                        </tr>
                      ))
                    : []),
                ];
              })}
            </tbody>
          </table>
        </div>
      )}
    </Panel>
  );
}
