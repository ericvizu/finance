import type { CSSProperties } from "react";
import { dayLabel, weekdayShort } from "../../lib/date";
import type { CategoryLookup } from "./categoryLookup";
import { lineAccountText, lineCategoryText, lineColor, signedText } from "./format";
import { LineCategory } from "./LineCategory";
import { SignedAmount } from "./SignedAmount";
import { lineNet, type ExpenseItem, type TransactionLine } from "./transactionsApi";
import styles from "./TransactionDays.module.css";
import { InstallmentTag } from "./InstallmentTag";
import { TagBadge } from "../tags/TagBadge";
import { RefundTag } from "./RefundTag";

interface TransactionDaysProps {
  variant: "day" | "timeline";
  lines: TransactionLine[];
  items: Record<string, ExpenseItem[] | undefined>;
  categories: CategoryLookup;
  selected: ReadonlySet<string>;
  /** Clique escolhe só este lançamento (seleção múltipla só na tabela) */
  onSelect: (key: string) => void;
  emptyText: string;
}

// Lançamentos agrupados por dia (a lista já vem do mais novo para o mais antigo)
function byDay(lines: TransactionLine[]): [string, TransactionLine[]][] {
  const days = new Map<string, TransactionLine[]>();
  for (const line of lines) {
    const day = days.get(line.date);
    if (day) day.push(line);
    else days.set(line.date, [line]);
  }
  return [...days];
}

// Saldo do dia em centavos: receitas somam, despesas subtraem (transferências não mudam)
const dayNet = (lines: TransactionLine[]) => lines.reduce((sum, l) => sum + lineNet(l), 0);

// Visualizações "Por dia" (cabeçalho com o saldo do dia) e "Linha do tempo" (bolinha com a cor da categoria)
export function TransactionDays({
  variant,
  lines,
  items,
  categories,
  selected,
  onSelect,
  emptyText,
}: TransactionDaysProps) {
  if (lines.length === 0) return <div className={styles.empty}>{emptyText}</div>;
  const days = byDay(lines);

  if (variant === "timeline") {
    return (
      <ol className={styles.timeline} aria-label="Linha do tempo">
        {days.map(([date, dayLines]) => (
          <li key={date} className={styles.tlDay}>
            <div className={styles.when}>
              <b className="num">{Number(date.slice(8))}</b>
              {weekdayShort(date)}
            </div>
            <ul className={styles.tlItems}>
              {dayLines.map((line) => (
                <li key={line.key}>
                  <button
                    type="button"
                    className={styles.tlItem}
                    aria-pressed={selected.has(line.key)}
                    onClick={() => onSelect(line.key)}
                    style={{ "--c": lineColor(line, items[line.id], categories) } as CSSProperties}
                  >
                    <div>
                      {line.description || <span className="muted">Sem descrição</span>}
                      <TagBadge name={line.tagName} quantity={line.quantity} />
                      <InstallmentTag line={line} />
                      <RefundTag line={line} />
                      <div className={styles.meta}>
                        {lineCategoryText(line, items[line.id], categories)} · {lineAccountText(line)}
                      </div>
                    </div>
                    <SignedAmount line={line} />
                  </button>
                </li>
              ))}
            </ul>
          </li>
        ))}
      </ol>
    );
  }

  return (
    <div className={styles.days}>
      {days.map(([date, dayLines]) => {
        const net = dayNet(dayLines);
        return (
          <section key={date} aria-label={dayLabel(date)}>
            <h3 className={styles.dayHeader}>
              <b>{dayLabel(date)}</b>
              <span className={`num ${net < 0 ? "neg" : "pos"}`}>
                {signedText(net < 0 ? "Expense" : "Income", net)}
              </span>
            </h3>
            <ul className={styles.dayRows}>
              {dayLines.map((line) => (
                <li key={line.key}>
                  <button
                    type="button"
                    className={styles.dayRow}
                    aria-pressed={selected.has(line.key)}
                    onClick={() => onSelect(line.key)}
                  >
                    <span className={styles.dayDesc}>
                      {line.description || <span className="muted">Sem descrição</span>}
                      <TagBadge name={line.tagName} quantity={line.quantity} />
                      <InstallmentTag line={line} />
                      <RefundTag line={line} />
                      {line.itemCount > 0 && <span className={styles.itemTag}>{line.itemCount} itens</span>}
                    </span>
                    <LineCategory line={line} items={items[line.id]} categories={categories} />
                    <span className={styles.account}>{lineAccountText(line)}</span>
                    <span className={styles.value}>
                      <SignedAmount line={line} />
                    </span>
                  </button>
                </li>
              ))}
            </ul>
          </section>
        );
      })}
    </div>
  );
}
