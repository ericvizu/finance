import { Outlet } from "react-router";
import { Sidebar } from "../components/Sidebar/Sidebar";
import { QuickDraftPill } from "../features/transactions/QuickDraftPill";
import styles from "./AppLayout.module.css";

// Estrutura das páginas logadas: menu lateral fixo + conteúdo
export function AppLayout() {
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
