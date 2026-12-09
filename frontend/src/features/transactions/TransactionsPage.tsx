import { useEffect, useState } from "react";
import { useLocation } from "react-router";
import { ArrowLeftRight, ChevronLeft, ChevronRight, Layers, Plus } from "lucide-react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button, IconButton } from "../../components/ui/Button";
import type { ComboOption } from "../../components/ui/ComboBox";
import { ErrorState, LoadingState } from "../../components/ui/Feedback";
import { Currency } from "../../components/ui/Currency";
import { Panel } from "../../components/ui/Panel";
import { Select } from "../../components/ui/Select";
import { SidePanelLayout } from "../../components/ui/SidePanel";
import { errorMessage } from "../../lib/api/errors";
import { isWholeMonth, periodLabel, shiftMonth } from "../../lib/date";
import { accountTypeLabel, useAccounts } from "../accounts/accountsApi";
import { useCategoryLookup } from "./categoryLookup";
import { TransactionFiltersBar } from "./TransactionFiltersBar";
import { QuickAdd } from "./QuickAdd";
import { TransactionDays } from "./TransactionDays";
import { BulkPanel, EditPanel, IdlePanel } from "./TransactionPanel";
import { RefundEditPanel } from "./RefundPanel";
import { TransactionTable } from "./TransactionTable";
import {
  useExpenseItems,
  useTransactions,
  useTransactionTotal,
  type EntryType,
  type TransactionFilters,
  type TransactionLine,
} from "./transactionsApi";
import { NewTransferPanel, TransferEditPanel } from "./TransferPanel";
import { useInvoices } from "../invoices/invoicesApi";
import { INSTALLMENT_DRAFT, InstallmentEditPanel, NewInstallmentPanel } from "../installments/InstallmentPanel";
import { readResumeDraft } from "../../lib/formDraft";
import { useQuickAdd } from "./useQuickAdd";
import { ViewSwitcher } from "./ViewSwitcher";
import { loadView, saveView, type TransactionView } from "./viewStorage";
import { PAGE_SIZES, useTransactionFilters } from "./useTransactionFilters";
import styles from "./TransactionsPage.module.css";

const SIZE_OPTIONS = PAGE_SIZES.map((size) => ({ value: String(size), label: `${size} por página` }));

// Lançamentos: despesas, receitas e transferências numa lista só, com filtros e paginação (tudo guardado na URL)
export default function TransactionsPage() {
  const { filters, page, pageSize, update, setPage, clear, hasFilters } = useTransactionFilters();
  const transactions = useTransactions(filters, page, pageSize);
  const total = useTransactionTotal(filters);
  const accounts = useAccounts();
  const invoices = useInvoices();
  const categories = useCategoryLookup();
  const [view, setView] = useState<TransactionView>(loadView);
  const quick = useQuickAdd();
  const location = useLocation();

  // Compras mistas abertas na tabela (mostram os itens embaixo)
  const [expanded, setExpanded] = useState<ReadonlySet<string>>(new Set());
  const items = useExpenseItems(transactions.data?.lines ?? []);
  // Lançamentos escolhidos (chaves das linhas); só valem os que estão na página atual.
  // Vindo da tela do Mês com um lançamento clicado, ele já chega escolhido
  const [selected, setSelected] = useState<ReadonlySet<string>>(() => {
    const select = (location.state as { select?: string } | null)?.select;
    return new Set(select ? [select] : []);
  });
  // Painel de nova transferência aberto (escolher um lançamento troca o painel)
  const [creatingTransfer, setCreatingTransfer] = useState(false);
  // Painel de compra parcelada: nova ({}) ou a que acabou de ser salva ({ id }); escolher um lançamento troca o painel
  // (voltando do cadastro de categoria, a compra nova abre de novo, com o rascunho)
  const [installmentPanel, setInstallmentPanel] = useState<{ id?: string } | null>(() =>
    readResumeDraft(location.state) === INSTALLMENT_DRAFT ? {} : null,
  );
  const changeSelection = (keys: ReadonlySet<string>) => {
    setCreatingTransfer(false);
    setInstallmentPanel(null);
    setSelected(keys);
  };

  function changeView(next: TransactionView) {
    setView(next);
    saveView(next);
    // Fora da tabela não há seleção múltipla: fica só o primeiro
    if (next !== "table" && selected.size > 1) changeSelection(new Set([...selected].slice(0, 1)));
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
  // Transferência com a conta de uma pessoa é o acerto (o pix para ela ou dela)
  const transferAccountOptions = accountOptions;
  // Transferência não tem categoria: filtrando por ela, a lista de categorias fica vazia
  const categoryOptions = filters.type === "Transfer" ? [] : categories.options(filters.type ?? undefined);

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
  const clearSelection = () => changeSelection(new Set());
  const select = (key: string) => changeSelection(new Set([key]));
  const shared = {
    accountOptions,
    categories,
    multiSelectNote: view !== "table",
    onClose: clearSelection,
  };
  const transferShared = {
    accountOptions: transferAccountOptions,
    multiSelectNote: shared.multiSelectNote,
    onClose: clearSelection,
    onSelect: select,
  };
  const installmentShared = {
    accountOptions,
    categories,
    onClose: clearSelection,
    // As parcelas são refeitas (ids novos): o painel continua na compra, não na linha
    onSaved: (saved: { id: string }) => {
      changeSelection(new Set());
      setInstallmentPanel({ id: saved.id });
    },
    onDeleted: clearSelection,
  };
  const single = selectedLines.length === 1 ? selectedLines[0] : null;
  let panel;
  if (single?.installmentId) {
    panel = (
      <InstallmentEditPanel
        key={single.key}
        id={single.installmentId}
        number={single.installmentNumber ?? undefined}
        {...installmentShared}
      />
    );
  } else if (single?.refundOfExpenseId) {
    panel = (
      <RefundEditPanel
        key={single.key}
        id={single.id}
        accountOptions={accountOptions}
        multiSelectNote={shared.multiSelectNote}
        onClose={clearSelection}
      />
    );
  } else if (single?.type === "Transfer") {
    panel = <TransferEditPanel key={single.key} id={single.id} {...transferShared} />;
  } else if (single) {
    panel = (
      <EditPanel
        key={single.key}
        line={single as TransactionLine & { type: EntryType }}
        onSelect={select}
        {...shared}
      />
    );
  } else if (selectedLines.length > 1) {
    panel = <BulkPanel key={selectedLines.map((l) => l.key).join()} lines={selectedLines} {...shared} />;
  } else if (creatingTransfer) {
    panel = <NewTransferPanel {...transferShared} />;
  } else if (installmentPanel?.id) {
    panel = <InstallmentEditPanel key={installmentPanel.id} id={installmentPanel.id} {...installmentShared} />;
  } else if (installmentPanel) {
    panel = <NewInstallmentPanel {...installmentShared} />;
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
            <Button
              onPress={() => {
                changeSelection(new Set());
                setCreatingTransfer(true);
              }}
            >
              <ArrowLeftRight size={16} aria-hidden />
              Transferir
            </Button>
            <Button
              onPress={() => {
                changeSelection(new Set());
                setInstallmentPanel({});
              }}
            >
              <Layers size={16} aria-hidden />
              Parcelar
            </Button>
            <Button variant="primary" onPress={quick.open}>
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
          inputRef={quick.inputRef}
        />
        <Panel
          title={periodLabel(filters.from, filters.to)}
          subtitle={
            data && (
              <>
                {data.totalCount} {data.totalCount === 1 ? "lançamento" : "lançamentos"}
                {total.data && data.totalCount > 0 && (
                  <>
                    {" · soma "}
                    <span className={`num ${total.data.total < 0 ? "neg" : total.data.total > 0 ? "pos" : ""}`}>
                      <Currency cents={total.data.total} signed />
                    </span>
                  </>
                )}
              </>
            )
          }
          actions={<ViewSwitcher value={view} onChange={changeView} />}
        >
          <TransactionFiltersBar
            filters={filters}
            accountOptions={accountOptions}
            categoryOptions={categoryOptions}
            invoices={invoices.data ?? []}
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
                  onSelectionChange={changeSelection}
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
