import type { components } from "../api/schema";

type AuthResponse = components["schemas"]["AuthResponse"];

// O access token fica só na memória: não vai para localStorage, então um script injetado na página não o
// encontra guardado, e ao recarregar a página ele some. O refresh token fica num cookie httpOnly (o JavaScript
// nem consegue lê-lo) e serve para pedir um access token novo.
let accessToken: string | null = null;

export function getAccessToken() {
  return accessToken;
}

export function setAccessToken(token: string | null) {
  accessToken = token;
}

// Quem precisa saber que a sessão acabou (ex.: o AuthProvider, para voltar ao login)
const endListeners = new Set<() => void>();

export function onSessionEnd(listener: () => void) {
  endListeners.add(listener);
  return () => {
    endListeners.delete(listener);
  };
}

// Descarta o token e avisa o app: acontece quando o refresh falha (cookie vencido ou revogado)
export function endSession() {
  accessToken = null;
  endListeners.forEach((listener) => listener());
}

let refreshing: Promise<boolean> | null = null;

// Troca o cookie por um access token novo. Só um pedido por vez: quem chamar enquanto um está em andamento
// recebe a mesma resposta. Isso importa porque a API troca o refresh token a cada uso e, se o mesmo cookie
// for usado duas vezes, entende que ele foi roubado e encerra todas as sessões do usuário.
export function refreshSession(): Promise<boolean> {
  refreshing ??= withTabLock(requestNewToken).finally(() => {
    refreshing = null;
  });
  return refreshing;
}

async function requestNewToken(): Promise<boolean> {
  try {
    const response = await fetch(`${import.meta.env.VITE_API_URL}/api/User/refresh`, {
      method: "POST",
      credentials: "include",
    });
    if (!response.ok) {
      accessToken = null;
      return false;
    }
    const data = (await response.json()) as AuthResponse;
    accessToken = data.token ?? null;
    return accessToken !== null;
  } catch {
    // API fora do ar: sem sessão por enquanto (a tela de login mostra o erro de conexão ao tentar entrar)
    accessToken = null;
    return false;
  }
}

// Com o app aberto em várias abas, todas usam o mesmo cookie. A trava (Web Locks API) faz uma aba esperar a
// outra terminar; quando chega a vez dela, o navegador já tem o cookie novo.
function withTabLock<T>(task: () => Promise<T>): Promise<T> {
  if (!("locks" in navigator)) return task();
  return navigator.locks.request("finance-refresh", task);
}
