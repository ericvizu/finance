import { Navigate, Outlet, useLocation } from "react-router";
import { useAuth } from "../lib/auth/auth";
import { SplashScreen } from "../components/SplashScreen/SplashScreen";

// Página que a pessoa tentou abrir antes de ser mandada para o login
interface FromState {
  from?: string;
}

// Páginas do app: sem sessão, vai para o login lembrando de onde veio
export function RequireAuth() {
  const { status } = useAuth();
  const location = useLocation();

  if (status === "loading") return <SplashScreen />;
  if (status === "anonymous") {
    return <Navigate to="/login" replace state={{ from: location.pathname + location.search } satisfies FromState} />;
  }
  return <Outlet />;
}

// Login e cadastro: quem já está logado (ou acabou de entrar) segue para o app
export function GuestOnly() {
  const { status } = useAuth();
  const location = useLocation();

  if (status === "loading") return <SplashScreen />;
  if (status === "authenticated") {
    const from = (location.state as FromState | null)?.from;
    return <Navigate to={from ?? "/"} replace />;
  }
  return <Outlet />;
}
