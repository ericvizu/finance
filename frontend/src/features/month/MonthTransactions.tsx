import { useState } from "react";
import { Link, useNavigate } from "react-router";
import { ArrowRight } from "lucide-react";
import { ComboBox, type ComboOption } from "../../components/ui/ComboBox";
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
  accountOptions: ComboOption[];
}

// Os lançamentos mais recentes do mês, filtráveis por conta e categoria (um grupo traz as subcategorias);
// clicar num abre a tela de Lançamentos com ele escolhido para editar, com os mesmos filtros
export function MonthTransactions({ from, to, categories, accountOptions }: MonthTransactionsProps) {
  const [accountId, setAccountId] = useState<string | null>(null);
  const [categoryId, setCategoryId] = useState<string | null>(null);
  const transactions = useTransactions({ from, to, type: null, accountId, categoryId, byInvoice: true }, 1, SHOWN);
  const lines = transactions.data?.lines ?? [];
  const items = useExpenseItems(lines);
  const [view, setView] = useState<TransactionView>(loadView);
  const [expanded, setExpanded] = useState<ReadonlySet<string>>(new Set());
  const navigate = useNavigate();
  const listUrl =
    `/transactions?from=${from}&to=${to}&by=invoice` +
    (accountId ? `&account=${accountId}` : "") +
    (categoryId ? `&category=${categoryId}` : "");
  const filtered = accountId !== null || categoryId !== null;
  const emptyText = filtered ? "Nenhum lançamento com esses filtros." : "Nada lançado neste mês.";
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
      <div className={styles.listFilters} role="group" aria-label="Filtros dos lançamentos">
        <ComboBox
          label="Conta"
          options={accountOptions}
          value={accountId}
          onChange={setAccountId}
          placeholder="Todas"
        />
        <ComboBox
          label="Categoria"
          options={categories.options()}
          value={categoryId}
          onChange={setCategoryId}
          placeholder="Todas"
        />
      </div>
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
          emptyText={emptyText}
        />
      ) : (
        <TransactionDays
          variant={view}
          lines={lines}
          items={items}
          categories={categories}
          selected={new Set()}
          onSelect={open}
          emptyText={emptyText}
        />
      )}
    </Panel>
  );
}
