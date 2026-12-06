import { useState } from "react";
import { Link, useNavigate } from "react-router";
import { ArrowRight } from "lucide-react";
import { ErrorState, LoadingState } from "../../components/ui/Feedback";
import { Panel } from "../../components/ui/Panel";
import { errorMessage } from "../../lib/api/errors";
import type { CategoryLookup } from "../transactions/categoryLookup";
import { TransactionDays } from "../transactions/TransactionDays";
import { TransactionTable } from "../transactions/TransactionTable";
import { useExpenseItems, useTransactions } from "../transactions/transactionsApi";
import { ViewSwitcher } from "../transactions/ViewSwitcher";
import { loadView, saveView, type TransactionView } from "../transactions/viewStorage";
import styles from "./MonthPage.module.css";

const SHOWN = 15;

interface MonthTransactionsProps {
  from: string;
  to: string;
  categories: CategoryLookup;
}

// Os lançamentos mais recentes do mês; clicar num abre a tela de Lançamentos com ele escolhido para editar
export function MonthTransactions({ from, to, categories }: MonthTransactionsProps) {
  const transactions = useTransactions({ from, to, type: null, accountId: null, categoryId: null }, 1, SHOWN);
  const lines = transactions.data?.lines ?? [];
  const items = useExpenseItems(lines);
  const [view, setView] = useState<TransactionView>(loadView);
  const [expanded, setExpanded] = useState<ReadonlySet<string>>(new Set());
  const navigate = useNavigate();
  const listUrl = `/transactions?from=${from}&to=${to}`;
  const open = (key: string) => navigate(listUrl, { state: { select: key } });
  const total = transactions.data?.totalCount ?? 0;

  function toggleExpanded(key: string) {
    setExpanded((current) => {
      const next = new Set(current);
      if (next.has(key)) next.delete(key);
      else next.add(key);
      return next;
    });
  }

  return (
    <Panel
      title="Lançamentos"
      subtitle={transactions.data && (total > lines.length ? `${lines.length} de ${total}` : `${total}`)}
      actions={
        <>
          <ViewSwitcher
            value={view}
            onChange={(next) => {
              setView(next);
              saveView(next);
            }}
          />
          <Link to={listUrl} className={styles.navlink}>
            Ver todos <ArrowRight size={14} aria-hidden />
          </Link>
        </>
      }
    >
      {transactions.isPending ? (
        <LoadingState />
      ) : transactions.isError ? (
        <ErrorState message={errorMessage(transactions.error)} onRetry={() => transactions.refetch()} />
      ) : view === "table" ? (
        <TransactionTable
          lines={lines}
          items={items}
          categories={categories}
          expanded={expanded}
          onToggleExpanded={toggleExpanded}
          selectionMode="single"
          selected={new Set()}
          onSelectionChange={(keys) => {
            const [key] = keys;
            if (key) open(key);
          }}
          emptyText="Nada lançado neste mês."
        />
      ) : (
        <TransactionDays
          variant={view}
          lines={lines}
          items={items}
          categories={categories}
          selected={new Set()}
          onSelect={open}
          emptyText="Nada lançado neste mês."
        />
      )}
    </Panel>
  );
}
