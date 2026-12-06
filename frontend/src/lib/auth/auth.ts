import { createContext, useContext } from "react";
import type { components } from "../api/schema";

export type User = components["schemas"]["UserResponse"];

// loading: ainda verificando se existe sessão (ao abrir o app)
export type AuthStatus = "loading" | "authenticated" | "anonymous";

// Resultado de login/cadastro: status HTTP da falha, para a tela escolher a mensagem
export type AuthResult = { ok: true } | { ok: false; status: number };

export interface AuthContextValue {
  status: AuthStatus;
  user: User | null;
  login: (email: string, password: string) => Promise<AuthResult>;
  /** Entra (ou cria a conta no primeiro acesso) com o ID token do botão do Google */
  loginWithGoogle: (idToken: string) => Promise<AuthResult>;
  register: (name: string, email: string, password: string) => Promise<AuthResult>;
  logout: () => Promise<void>;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) throw new Error("useAuth must be used inside <AuthProvider>");
  return context;
}
