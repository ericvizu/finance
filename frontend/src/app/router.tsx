import { createBrowserRouter } from "react-router";
import { AppLayout } from "./AppLayout";
import MonthPage from "../features/month/MonthPage";
import TransactionsPage from "../features/transactions/TransactionsPage";
import YearPage from "../features/year/YearPage";
import AccountsPage from "../features/accounts/AccountsPage";
import CategoriesPage from "../features/categories/CategoriesPage";
import PeoplePage from "../features/people/PeoplePage";
import SalaryPage from "../features/salary/SalaryPage";
import NotFoundPage from "../features/not-found/NotFoundPage";

// Rotas em inglês (código); textos da interface em português
export const router = createBrowserRouter([
  {
    path: "/",
    element: <AppLayout />,
    children: [
      { index: true, element: <MonthPage /> },
      { path: "transactions", element: <TransactionsPage /> },
      { path: "year", element: <YearPage /> },
      { path: "accounts", element: <AccountsPage /> },
      { path: "categories", element: <CategoriesPage /> },
      { path: "people", element: <PeoplePage /> },
      { path: "salary", element: <SalaryPage /> },
    ],
  },
  { path: "*", element: <NotFoundPage /> },
]);
