import { useState, type CSSProperties, type ReactNode } from "react";
import { Link } from "react-router";
import { Button as AriaButton } from "react-aria-components";
import { ArrowRight, ChevronRight } from "lucide-react";
import { LoadingState } from "../../components/ui/Feedback";
import { Panel } from "../../components/ui/Panel";
import { formatCents } from "../../lib/money";
import { shortPeriod } from "../../lib/date";
import { accountTypeLabel } from "../accounts/accountsApi";
import type { CategoryLookup } from "../transactions/categoryLookup";
import { useExpenseItems, useTransactions } from "../transactions/transactionsApi";
import type { AccountSummary } from "./summaryApi";
import pageStyles from "./MonthPage.module.css";
import styles from "./AccountsPanel.module.css";

interface AccountsPanelProps {
  accounts: AccountSummary[];
  from: string;
  to: string;
  categories: CategoryLookup;
  /** Seção a mais no fim (ex.: pessoas) */
  children?: ReactNode;
}

// "Por conta": quanto saiu (e entrou) em cada cartão ou conta no mês; abrir mostra para onde foi. Um cartão
// conta pela fatura do mês (ex.: Picpay de dezembro = 26/11 a 28/12), como na planilha
export function AccountsPanel({ accounts, from, to, categories, children }: AccountsPanelProps) {
  const [open, setOpen] = useState<ReadonlySet<string>>(new Set());
  const toggle = (id: string) =>
    setOpen((current) => {
      const next = new Set(current);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
  const banks = accounts.filter((a) => a.type !== "Person");

  return (
    <Panel
      title="Por conta"
      subtitle="clique numa conta para ver as categorias"
      actions={
        <Link to="/accounts" className={pageStyles.navlink}>
          Ver contas <ArrowRight size={14} aria-hidden />
        </Link>
      }
    >
      <div className={styles.group}>Cartões e contas</div>
      {banks.length === 0 && <p className={styles.empty}>Nenhum gasto em conta neste mês.</p>}
      {banks.map((account) => (
        <AccountRow
          key={account.accountId}
          name={account.name}
          badge={accountTypeLabel(account.type)}
          value={
            account.expense > 0 ? (
              <span className="num neg">−{formatCents(account.expense)}</span>
            ) : (
              <span className="num pos">+{formatCents(account.income)}</span>
            )
          }
          note={[
            account.periodFrom && account.periodTo && `fatura ${shortPeriod(account.periodFrom, account.periodTo)}`,
            account.expense > 0 && account.income > 0 && `entrou +${formatCents(account.income)}`,
          ]
            .filter(Boolean)
            .join(" · ")}
          open={open.has(account.accountId)}
          onToggle={() => toggle(account.accountId)}
        >
          <AccountDetails
            accountId={account.accountId}
            from={account.periodFrom ?? from}
            to={account.periodTo ?? to}
            invoice={account.periodFrom !== null}
            categories={categories}
          />
        </AccountRow>
      ))}
      {children}
    </Panel>
  );
}

interface AccountRowProps {
  name: string;
  badge: string;
  value: ReactNode;
  note?: string;
  open: boolean;
  onToggle: () => void;
  children: ReactNode;
}

// Linha que abre e fecha (também usada para as pessoas)
export function AccountRow({ name, badge, value, note, open, onToggle, children }: AccountRowProps) {
  return (
    <div className={styles.row} data-open={open || undefined}>
      <AriaButton className={styles.head} aria-expanded={open} onPress={onToggle}>
        <ChevronRight size={14} className={styles.chevron} aria-hidden />
        <span className={styles.name}>
          {name}
          <span className={styles.badge}>{badge}</span>
        </span>
        <span className={styles.value}>{value}</span>
        {note && <small className={styles.note}>{note}</small>}
      </AriaButton>
      {open && <div className={styles.body}>{children}</div>}
    </div>
  );
}

// Para onde foi o dinheiro da conta: categorias do mês (compra mista pelos itens), a maior primeiro
function AccountDetails({
  accountId,
  from,
  to,
  invoice,
  categories,
}: {
  accountId: string;
  from: string;
  to: string;
  /** Período da fatura do cartão, não o mês do calendário */
  invoice: boolean;
  categories: CategoryLookup;
}) {
  const transactions = useTransactions({ from, to, type: null, accountId, categoryId: null }, 1, 100);
  const lines = transactions.data?.lines ?? [];
  const items = useExpenseItems(lines);
  if (transactions.isPending) return <LoadingState />;

  const totals = new Map<string | null, number>();
  const add = (categoryId: string | null, cents: number) =>
    totals.set(categoryId, (totals.get(categoryId) ?? 0) + cents);
  let income = 0;
  for (const line of lines) {
    // Transferência não é gasto nem entrada: só muda o dinheiro de conta
    if (line.type === "Transfer") continue;
    if (line.type === "Income") income += line.amount;
    else if (line.itemCount > 0) for (const item of items[line.id] ?? []) add(item.categoryId, item.amount);
    else add(line.categoryId, line.amount);
  }
  const bars = [...totals].sort((a, b) => b[1] - a[1]);
  const max = Math.max(1, ...bars.map(([, cents]) => cents));
  const count = transactions.data?.totalCount ?? 0;

  return (
    <>
      {bars.map(([categoryId, cents]) => {
        const category = categories.get(categoryId);
        return (
          <div
            key={categoryId ?? "none"}
            className={styles.bar}
            style={{ "--c": category?.color ?? "var(--faint)" } as CSSProperties}
          >
            <span>{category?.name ?? "Sem categoria"}</span>
            <span className="num">{formatCents(cents)}</span>
            <span className={styles.track} aria-hidden>
              <i style={{ width: `${(cents / max) * 100}%` }} />
            </span>
          </div>
        );
      })}
      {income > 0 && (
        <div className={styles.line}>
          <span>Entradas</span>
          <span className="num pos">+{formatCents(income)}</span>
        </div>
      )}
      <Link to={`/transactions?from=${from}&to=${to}&account=${accountId}`} className={styles.more}>
        {count} {count === 1 ? "lançamento" : "lançamentos"} {invoice ? "na fatura" : "no mês"}
        {count > lines.length && ` (detalhe dos ${lines.length} mais recentes)`} <ArrowRight size={12} aria-hidden />
      </Link>
    </>
  );
}
