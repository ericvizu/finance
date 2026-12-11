import { createBrowserRouter } from "react-router";
import { AppLayout } from "./AppLayout";
import { GuestOnly, RequireAuth } from "./routeGuards";
import MonthPage from "../features/month/MonthPage";
import TransactionsPage from "../features/transactions/TransactionsPage";
import YearPage from "../features/year/YearPage";
import AccountsPage from "../features/accounts/AccountsPage";
import CategoriesPage from "../features/categories/CategoriesPage";
import TagsPage from "../features/tags/TagsPage";
import ShortcutsPage from "../features/shortcuts/ShortcutsPage";
import TelegramPage from "../features/telegram/TelegramPage";
import PeoplePage from "../features/people/PeoplePage";
import SalaryPage from "../features/salary/SalaryPage";
import RecurringIncomesPage from "../features/recurring-incomes/RecurringIncomesPage";
import RecurringExpensesPage from "../features/recurring-expenses/RecurringExpensesPage";
import RecurringTransfersPage from "../features/recurring-transfers/RecurringTransfersPage";
import SavingsGoalsPage from "../features/savings-goals/SavingsGoalsPage";
import InvoicesPage from "../features/invoices/InvoicesPage";
import InstallmentsPage from "../features/installments/InstallmentsPage";
import ImportPage from "../features/import/ImportPage";
import NotFoundPage from "../features/not-found/NotFoundPage";
import LoginPage from "../features/auth/LoginPage";
import RegisterPage from "../features/auth/RegisterPage";

// Rotas em inglês (código); textos da interface em português
export const router = createBrowserRouter([
  {
    // Páginas do app: só com sessão
    element: <RequireAuth />,
    children: [
      {
        path: "/",
        element: <AppLayout />,
        children: [
          { index: true, element: <MonthPage /> },
          { path: "transactions", element: <TransactionsPage /> },
          { path: "year", element: <YearPage /> },
          { path: "invoices", element: <InvoicesPage /> },
          { path: "installments", element: <InstallmentsPage /> },
          { path: "goals", element: <SavingsGoalsPage /> },
          { path: "import", element: <ImportPage /> },
          { path: "accounts", element: <AccountsPage /> },
          { path: "categories", element: <CategoriesPage /> },
          { path: "tags", element: <TagsPage /> },
          { path: "shortcuts", element: <ShortcutsPage /> },
          { path: "telegram", element: <TelegramPage /> },
          { path: "people", element: <PeoplePage /> },
          { path: "salary", element: <SalaryPage /> },
          { path: "recurring-incomes", element: <RecurringIncomesPage /> },
          { path: "recurring-expenses", element: <RecurringExpensesPage /> },
          { path: "recurring-transfers", element: <RecurringTransfersPage /> },
          // Vitrine dos componentes do kit: só em desenvolvimento (fica fora do build de produção)
          ...(import.meta.env.DEV
            ? [
                {
                  path: "ui-kit",
                  lazy: async () => ({ Component: (await import("../features/ui-kit/UiKitPage")).default }),
                },
              ]
            : []),
        ],
      },
    ],
  },
  {
    // Entrada: só sem sessão
    element: <GuestOnly />,
    children: [
      { path: "login", element: <LoginPage /> },
      { path: "register", element: <RegisterPage /> },
    ],
  },
  { path: "*", element: <NotFoundPage /> },
]);
