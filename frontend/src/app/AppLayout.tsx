import { Outlet } from "react-router";
import { Sidebar } from "../components/Sidebar/Sidebar";
import { useGenerateRecurringExpensesOnOpen } from "../features/recurring-expenses/recurringExpensesApi";
import { useGenerateRecurringIncomesOnOpen } from "../features/recurring-incomes/recurringIncomesApi";
import { QuickDraftPill } from "../features/transactions/QuickDraftPill";
import styles from "./AppLayout.module.css";

// Estrutura das páginas logadas: menu lateral fixo + conteúdo (e as receitas, transferências e despesas fixas do mês
// lançadas ao abrir)
export function AppLayout() {
  useGenerateRecurringIncomesOnOpen();
  useGenerateRecurringExpensesOnOpen();
  return (
    <div className={styles.app}>
      <Sidebar />
      <main className={styles.main}>
        <Outlet />
      </main>
      <QuickDraftPill />
    </div>
  );
}
