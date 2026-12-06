import { useCallback, useEffect, useMemo, useState, type ReactNode } from "react";
import { api } from "../api/client";
import { AuthContext, type AuthResult, type AuthStatus, type User } from "./auth";
import { queryClient } from "../api/queryClient";
import { endSession, onSessionEnd, refreshSession, setAccessToken } from "./session";

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<AuthStatus>("loading");
  const [user, setUser] = useState<User | null>(null);

  // Sessão encerrada pelo cliente da API (refresh falhou): volta a anônimo e apaga os dados em cache do usuário
  useEffect(
    () =>
      onSessionEnd(() => {
        setUser(null);
        setStatus("anonymous");
        queryClient.clear();
      }),
    [],
  );

  // Com um access token válido, busca quem é o usuário
  const loadUser = useCallback(async () => {
    const { data } = await api.GET("/api/User/me");
    if (!data) {
      setAccessToken(null);
      setUser(null);
      setStatus("anonymous");
      return;
    }
    setUser(data);
    setStatus("authenticated");
  }, []);

  // Ao abrir (ou recarregar) o app não há token na memória: o cookie, se ainda for válido, recupera a sessão
  useEffect(() => {
    let cancelled = false;
    refreshSession().then((ok) => {
      if (cancelled) return;
      if (ok) loadUser();
      else setStatus("anonymous");
    });
    return () => {
      cancelled = true;
    };
  }, [loadUser]);

  const login = useCallback(
    async (email: string, password: string): Promise<AuthResult> => {
      const { data, response } = await api.POST("/api/User/login", { body: { email, password } });
      if (!data?.token) return { ok: false, status: response.status };
      setAccessToken(data.token);
      await loadUser();
      return { ok: true };
    },
    [loadUser],
  );

  const loginWithGoogle = useCallback(
    async (idToken: string): Promise<AuthResult> => {
      const { data, response } = await api.POST("/api/User/google", { body: { idToken } });
      if (!data?.token) return { ok: false, status: response.status };
      setAccessToken(data.token);
      await loadUser();
      return { ok: true };
    },
    [loadUser],
  );

  // Cria a conta e já entra com ela
  const register = useCallback(
    async (name: string, email: string, password: string): Promise<AuthResult> => {
      const { response } = await api.POST("/api/User", { body: { name, email, password } });
      if (!response.ok) return { ok: false, status: response.status };
      return login(email, password);
    },
    [login],
  );

  // Revoga o refresh token na API e descarta o access token da memória. Mesmo se a API não responder,
  // a sessão local acaba (o token antigo ainda valeria até 15 min, mas não fica guardado em lugar nenhum)
  const logout = useCallback(async () => {
    try {
      await api.POST("/api/User/logout");
    } catch {
      // Sem conexão com a API: encerra só a sessão local
    }
    endSession();
  }, []);

  const value = useMemo(
    () => ({ status, user, login, loginWithGoogle, register, logout }),
    [status, user, login, loginWithGoogle, register, logout],
  );
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
