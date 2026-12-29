import { ChevronLeft, ChevronRight, Plus } from "lucide-react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button, IconButton } from "../../components/ui/Button";
import type { ComboOption } from "../../components/ui/ComboBox";
import { ErrorState } from "../../components/ui/Feedback";
import { errorMessage } from "../../lib/api/errors";
import { accountTypeLabel, useAccounts } from "../accounts/accountsApi";
import { useCategoryLookup } from "../transactions/categoryLookup";
import { QuickAdd } from "../transactions/QuickAdd";
import { useTransactions } from "../transactions/transactionsApi";
import { useQuickAdd } from "../transactions/useQuickAdd";
import { AccountsPanel } from "./AccountsPanel";
import { CategoriesPanel } from "./CategoriesPanel";
import { MonthStats } from "./MonthStats";
import { MonthTransactions } from "./MonthTransactions";
import { PeopleSection, PeopleStat } from "./PeopleSection";
import { useMonthlySummary, usePeopleBalance } from "./summaryApi";
import { useMonthParam } from "./useMonthParam";
import styles from "./MonthPage.module.css";

// Tela principal: o mês (a coluna "Restante" da planilha) com o que entrou, saiu e sobrou
export default function MonthPage() {
  const { year, month, from, to, label, current, shift, goToCurrent } = useMonthParam();
  const summary = useMonthlySummary(year, month);
  const people = usePeopleBalance(year, month);
  // Só a contagem de despesas do mês (uma linha basta: o total vem junto)
  const expenses = useTransactions(
    { from, to, type: "Expense", accountId: null, categoryId: null, byInvoice: true },
    1,
    1,
  );
  const accounts = useAccounts();
  const categories = useCategoryLookup();
  const quick = useQuickAdd();

  const accountOptions: ComboOption[] = (accounts.data ?? []).map((a) => ({
    id: a.id,
    name: a.name,
    group: accountTypeLabel(a.type),
  }));

  return (
    <>
      <PageHeader
        section="Início"
        title={label}
        actions={
          <div className={styles.headerActions}>
            <IconButton label="Mês anterior" onPress={() => shift(-1)}>
              <ChevronLeft size={16} />
            </IconButton>
            <IconButton label="Próximo mês" onPress={() => shift(1)}>
              <ChevronRight size={16} />
            </IconButton>
            {!current && <Button onPress={goToCurrent}>Mês atual</Button>}
            <Button variant="primary" onPress={quick.open}>
              <Plus size={16} aria-hidden />
              Lançar <kbd className={styles.kbd}>N</kbd>
            </Button>
          </div>
        }
      />
      {summary.isError ? (
        <ErrorState message={errorMessage(summary.error)} onRetry={() => summary.refetch()} />
      ) : (
        <MonthStats summary={summary.data} expenseCount={expenses.data?.totalCount} showSavingsPreview={current}>
          {people.data && people.data.length > 0 && <PeopleStat people={people.data} />}
        </MonthStats>
      )}
      <div className={styles.grid}>
        <div className={styles.col}>
          <MonthTransactions from={from} to={to} categories={categories} accountOptions={accountOptions} />
        </div>
        <div className={styles.col}>
          <QuickAdd
            accounts={accounts.data ?? []}
            accountOptions={accountOptions}
            categories={categories}
            inputRef={quick.inputRef}
          />
          {summary.data && (
            <>
              <AccountsPanel accounts={summary.data.accounts} from={from} to={to} categories={categories}>
                {people.data && people.data.length > 0 && (
                  <PeopleSection people={people.data} from={from} to={to} label={label} categories={categories} />
                )}
              </AccountsPanel>
              <CategoriesPanel groups={summary.data.expenseGroups} lookup={categories} from={from} to={to} />
            </>
          )}
        </div>
      </div>
    </>
  );
}
