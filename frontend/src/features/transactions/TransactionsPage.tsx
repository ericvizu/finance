import { useEffect, useRef, useState } from "react";
import { useLocation } from "react-router";
import { ChevronLeft, ChevronRight, Plus } from "lucide-react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button, IconButton } from "../../components/ui/Button";
import type { ComboOption } from "../../components/ui/ComboBox";
import { ErrorState, LoadingState } from "../../components/ui/Feedback";
import { Panel } from "../../components/ui/Panel";
import { Select } from "../../components/ui/Select";
import { SidePanelLayout } from "../../components/ui/SidePanel";
import { errorMessage } from "../../lib/api/errors";
import { isWholeMonth, periodLabel, shiftMonth } from "../../lib/date";
import { accountTypeLabel, useAccounts } from "../accounts/accountsApi";
import { useCategoryLookup } from "./categoryLookup";
import { TransactionFiltersBar } from "./TransactionFiltersBar";
import { QuickAdd } from "./QuickAdd";
import { setQuick } from "./quickDraftStore";
import { TransactionDays } from "./TransactionDays";
import { BulkPanel, EditPanel, IdlePanel } from "./TransactionPanel";
import { TransactionTable } from "./TransactionTable";
import { useExpenseItems, useTransactions, type TransactionFilters } from "./transactionsApi";
import { ViewSwitcher } from "./ViewSwitcher";
import { loadView, saveView, type TransactionView } from "./viewStorage";
import { PAGE_SIZES, useTransactionFilters } from "./useTransactionFilters";
import styles from "./TransactionsPage.module.css";

const SIZE_OPTIONS = PAGE_SIZES.map((size) => ({ value: String(size), label: `${size} por página` }));

// Lançamentos: despesas e receitas numa lista só, com filtros e paginação (tudo guardado na URL)
export default function TransactionsPage() {
  const { filters, page, pageSize, update, setPage, clear, hasFilters } = useTransactionFilters();
  const transactions = useTransactions(filters, page, pageSize);
  const accounts = useAccounts();
  const categories = useCategoryLookup();
  const [view, setView] = useState<TransactionView>(loadView);
  const quickInput = useRef<HTMLInputElement>(null);
  const location = useLocation();

  // Voltando de um cadastro aberto pelo lançamento rápido (ou do aviso "Voltar a ele"): foco no texto
  const focusQuick = (location.state as { focusQuick?: boolean } | null)?.focusQuick === true;
  useEffect(() => {
    if (focusQuick) requestAnimationFrame(() => quickInput.current?.focus());
  }, [focusQuick, location.key]);

  // Abre o lançamento rápido com o foco no texto (o campo só existe depois de abrir)
  function openQuick() {
    setQuick({ open: true });
    requestAnimationFrame(() => quickInput.current?.focus());
  }

  // Atalho N: abre o lançamento rápido, desde que não esteja digitando em outro campo
  useEffect(() => {
    function onKeyDown(e: KeyboardEvent) {
      if (e.key.toLowerCase() !== "n" || e.ctrlKey || e.metaKey || e.altKey) return;
      const target = e.target as HTMLElement | null;
      if (target?.closest("input, textarea, select, [contenteditable=true]")) return;
      e.preventDefault();
      setQuick({ open: true });
      requestAnimationFrame(() => quickInput.current?.focus());
    }
    document.addEventListener("keydown", onKeyDown);
    return () => document.removeEventListener("keydown", onKeyDown);
  }, []);
  // Compras mistas abertas na tabela (mostram os itens embaixo)
  const [expanded, setExpanded] = useState<ReadonlySet<string>>(new Set());
  const items = useExpenseItems(transactions.data?.lines ?? []);
  // Lançamentos escolhidos (chaves das linhas); só valem os que estão na página atual
  const [selected, setSelected] = useState<ReadonlySet<string>>(new Set());

  function changeView(next: TransactionView) {
    setView(next);
    saveView(next);
    // Fora da tabela não há seleção múltipla: fica só o primeiro
    if (next !== "table" && selected.size > 1) setSelected(new Set([...selected].slice(0, 1)));
  }

  function toggleExpanded(key: string) {
    setExpanded((current) => {
      const next = new Set(current);
      if (next.has(key)) next.delete(key);
      else next.add(key);
      return next;
    });
  }

  const accountOptions: ComboOption[] = (accounts.data ?? []).map((a) => ({
    id: a.id,
    name: a.name,
    group: accountTypeLabel(a.type),
  }));
  const categoryOptions = categories.options(filters.type ?? undefined);

  // Trocar o tipo tira a categoria escolhida se ela for do outro tipo
  function changeFilters(changes: Partial<TransactionFilters>) {
    const type = "type" in changes ? changes.type : filters.type;
    const categoryId = "categoryId" in changes ? changes.categoryId : filters.categoryId;
    const category = categories.get(categoryId);
    if (type && category && category.type !== type) changes = { ...changes, categoryId: null };
    update(changes);
  }

  const emptyText = hasFilters ? "Nenhum lançamento com esses filtros." : "Nenhum lançamento neste período.";
  const wholeMonth = isWholeMonth(filters.from, filters.to);
  const moveMonth = (delta: number) => update(shiftMonth(filters.from, delta));

  const data = transactions.data;
  const lines = data?.lines ?? [];
  const selectedLines = lines.filter((l) => selected.has(l.key));
  const clearSelection = () => setSelected(new Set());
  const select = (key: string) => setSelected(new Set([key]));
  const shared = {
    accountOptions,
    categories,
    multiSelectNote: view !== "table",
    onClose: clearSelection,
  };
  let panel;
  if (selectedLines.length === 1) {
    panel = <EditPanel key={selectedLines[0].key} line={selectedLines[0]} onSelect={select} {...shared} />;
  } else if (selectedLines.length > 1) {
    panel = <BulkPanel key={selectedLines.map((l) => l.key).join()} lines={selectedLines} {...shared} />;
  } else {
    panel = <IdlePanel />;
  }
  const totalPages = Math.max(1, data?.totalPages ?? 1);
  // Página que deixou de existir (ex.: depois de excluir): volta para a última
  const lastPage = data ? totalPages : null;
  useEffect(() => {
    if (lastPage !== null && page > lastPage) setPage(lastPage);
  }, [lastPage, page, setPage]);

  return (
    <>
      <PageHeader
        section="Lançamentos"
        title="Lançamentos"
        actions={
          <div className={styles.period}>
            <IconButton label={wholeMonth ? "Mês anterior" : "Mês anterior ao início"} onPress={() => moveMonth(-1)}>
              <ChevronLeft size={16} />
            </IconButton>
            <span className={`${styles.periodLabel} num`} aria-live="polite">
              {periodLabel(filters.from, filters.to)}
            </span>
            <IconButton label={wholeMonth ? "Próximo mês" : "Mês seguinte ao início"} onPress={() => moveMonth(1)}>
              <ChevronRight size={16} />
            </IconButton>
            <Button variant="primary" onPress={openQuick}>
              <Plus size={16} aria-hidden />
              Lançar <kbd className={styles.kbd}>N</kbd>
            </Button>
          </div>
        }
      />
      <SidePanelLayout panel={panel}>
        <QuickAdd
          accounts={accounts.data ?? []}
          accountOptions={accountOptions}
          categories={categories}
          inputRef={quickInput}
        />
        <Panel
          title={periodLabel(filters.from, filters.to)}
          subtitle={data && `${data.totalCount} ${data.totalCount === 1 ? "lançamento" : "lançamentos"}`}
          actions={<ViewSwitcher value={view} onChange={changeView} />}
        >
          <TransactionFiltersBar
            filters={filters}
            accountOptions={accountOptions}
            categoryOptions={categoryOptions}
            hasFilters={hasFilters}
            onChange={changeFilters}
            onClear={clear}
          />
          {transactions.isPending ? (
            <LoadingState />
          ) : transactions.isError ? (
            <ErrorState message={errorMessage(transactions.error)} onRetry={() => transactions.refetch()} />
          ) : (
            <>
              {view === "table" ? (
                <TransactionTable
                  lines={lines}
                  items={items}
                  categories={categories}
                  expanded={expanded}
                  onToggleExpanded={toggleExpanded}
                  selected={selected}
                  onSelectionChange={setSelected}
                  emptyText={emptyText}
                />
              ) : (
                <TransactionDays
                  variant={view}
                  lines={lines}
                  items={items}
                  categories={categories}
                  selected={selected}
                  onSelect={select}
                  emptyText={emptyText}
                />
              )}
              <footer className={styles.pager}>
                <span>
                  Página <b className="num">{Math.min(page, totalPages)}</b> de{" "}
                  <span className="num">{totalPages}</span>
                </span>
                <span className={styles.pagerActions}>
                  <div className={styles.pageSize}>
                    <Select
                      aria-label="Lançamentos por página"
                      options={SIZE_OPTIONS}
                      value={String(pageSize)}
                      onChange={(value) => value && update({ pageSize: Number(value) })}
                    />
                  </div>
                  <Button size="sm" isDisabled={page <= 1} onPress={() => setPage(page - 1)}>
                    Anterior
                  </Button>
                  <Button size="sm" isDisabled={page >= totalPages} onPress={() => setPage(page + 1)}>
                    Próxima
                  </Button>
                </span>
              </footer>
            </>
          )}
        </Panel>
      </SidePanelLayout>
    </>
  );
}
