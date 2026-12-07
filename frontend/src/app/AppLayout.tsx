import { Outlet } from "react-router";
import { Sidebar } from "../components/Sidebar/Sidebar";
import { useGenerateRecurringIncomesOnOpen } from "../features/recurring-incomes/recurringIncomesApi";
import { QuickDraftPill } from "../features/transactions/QuickDraftPill";
import styles from "./AppLayout.module.css";

// Estrutura das páginas logadas: menu lateral fixo + conteúdo (e as receitas fixas do mês lançadas ao abrir)
export function AppLayout() {
  useGenerateRecurringIncomesOnOpen();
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
