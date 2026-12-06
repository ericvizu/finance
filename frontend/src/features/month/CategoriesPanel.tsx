import { useState, type CSSProperties } from "react";
import { Link } from "react-router";
import { Button as AriaButton } from "react-aria-components";
import { ArrowRight, ChevronRight } from "lucide-react";
import { Panel } from "../../components/ui/Panel";
import { formatCents } from "../../lib/money";
import type { CategoryLookup } from "../transactions/categoryLookup";
import type { CategorySummary } from "./summaryApi";
import pageStyles from "./MonthPage.module.css";
import styles from "./CategoriesPanel.module.css";

interface Group {
  /** Id do grupo (ou da categoria solta); null = sem categoria */
  id: string | null;
  name: string;
  color: string;
  total: number;
  /** Subcategorias com gasto; o próprio grupo entra como "direto no grupo" se tiver gasto nele */
  subs: { id: string | null; name: string; total: number }[];
}

interface CategoriesPanelProps {
  categories: CategorySummary[];
  lookup: CategoryLookup;
  from: string;
  to: string;
}

// Junta as categorias do mês pelo grupo (Comida → Mercado, Pão de queijo); a maior primeiro
function toGroups(categories: CategorySummary[], lookup: CategoryLookup): Group[] {
  const groups = new Map<string, Group>();
  for (const c of categories) {
    const groupId = c.parentId ?? c.categoryId;
    const key = groupId ?? "none";
    let group = groups.get(key);
    if (!group) {
      const info = lookup.get(groupId);
      group = {
        id: groupId,
        name: groupId ? (info?.name ?? (c.parentId ? "Grupo" : (c.name ?? "Categoria"))) : "Sem categoria",
        color: info?.color ?? "var(--faint)",
        total: 0,
        subs: [],
      };
      groups.set(key, group);
    }
    group.total += c.total;
    const isGroupItself = !c.parentId;
    group.subs.push({
      id: c.categoryId,
      name: isGroupItself ? "Direto no grupo" : (c.name ?? lookup.get(c.categoryId)?.name ?? "Categoria"),
      total: c.total,
    });
  }
  const sorted = [...groups.values()].sort((a, b) => b.total - a.total);
  for (const group of sorted) group.subs.sort((a, b) => b.total - a.total);
  return sorted;
}

// "Para onde foi": quanto cada grupo levou do que saiu no mês, abrindo nas subcategorias
export function CategoriesPanel({ categories, lookup, from, to }: CategoriesPanelProps) {
  const [open, setOpen] = useState<ReadonlySet<string>>(new Set());
  const groups = toGroups(categories, lookup);
  const grand = groups.reduce((sum, g) => sum + g.total, 0);
  const max = Math.max(1, ...groups.map((g) => g.total));
  const toggle = (key: string) =>
    setOpen((current) => {
      const next = new Set(current);
      if (next.has(key)) next.delete(key);
      else next.add(key);
      return next;
    });
  const listUrl = (categoryId: string | null) =>
    `/transactions?from=${from}&to=${to}&type=Expense${categoryId ? `&category=${categoryId}` : ""}`;

  return (
    <Panel
      title="Para onde foi"
      subtitle="grupos e subcategorias"
      actions={
        <Link to="/categories" className={pageStyles.navlink}>
          Ver categorias <ArrowRight size={14} aria-hidden />
        </Link>
      }
    >
      <div className={styles.list}>
        {groups.length === 0 && <p className={styles.empty}>Nenhum gasto neste mês.</p>}
        {groups.map((group) => {
          const key = group.id ?? "none";
          const isOpen = open.has(key);
          // Categoria solta (sem subcategorias): nada para abrir
          const expandable = group.subs.length > 1 || group.subs[0]?.id !== group.id;
          return (
            <div
              key={key}
              className={styles.group}
              data-open={isOpen || undefined}
              style={{ "--c": group.color } as CSSProperties}
            >
              <AriaButton
                className={styles.head}
                aria-expanded={expandable ? isOpen : undefined}
                isDisabled={!expandable}
                onPress={() => toggle(key)}
              >
                <span className={styles.chevronBox}>
                  {expandable && <ChevronRight size={14} className={styles.chevron} aria-hidden />}
                </span>
                <span className={styles.name}>
                  <i className={styles.dot} aria-hidden />
                  {group.name}
                </span>
                <span className="num">
                  {formatCents(group.total)}
                  <span className={styles.pct}>{grand > 0 ? Math.round((group.total / grand) * 100) : 0}%</span>
                </span>
              </AriaButton>
              <div className={styles.track} aria-hidden>
                <i style={{ width: `${(group.total / max) * 100}%` }} />
              </div>
              {isOpen && (
                <div className={styles.subs}>
                  {group.subs.map((sub) => (
                    <Link key={sub.id ?? "none"} to={listUrl(sub.id)} className={styles.sub}>
                      <span>{sub.name}</span>
                      <span className="num">{formatCents(sub.total)}</span>
                      <span className={styles.mini} aria-hidden>
                        <i style={{ width: `${(sub.total / group.total) * 100}%` }} />
                      </span>
                    </Link>
                  ))}
                </div>
              )}
            </div>
          );
        })}
      </div>
    </Panel>
  );
}
