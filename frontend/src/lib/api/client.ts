import createClient from "openapi-fetch";
import type { paths } from "./schema";
import { endSession, getAccessToken, refreshSession } from "../auth/session";

// Cliente tipado da API: rotas, parâmetros e respostas vêm do Swagger (npm run gen:api).
// credentials "include" envia o cookie do refresh token, que o navegador só manda para /api/User.
export const api = createClient<paths>({
  baseUrl: import.meta.env.VITE_API_URL,
  credentials: "include",
});

// Rotas de autenticação respondem 401 por motivos próprios (senha errada, cookie inválido): não repetem
const authPaths = new Set(["/api/User/login", "/api/User/refresh", "/api/User/logout"]);

// Cópia de cada chamada autenticada em andamento, para poder repeti-la (o corpo de um Request só pode ser lido uma vez)
const inFlight = new Map<string, Request>();

api.use({
  // Toda chamada leva o access token da sessão, se houver
  onRequest({ request, schemaPath, id }) {
    const token = getAccessToken();
    if (!token) return request;
    request.headers.set("Authorization", `Bearer ${token}`);
    if (!authPaths.has(schemaPath)) inFlight.set(id, request.clone());
    return request;
  },

  // Access token vencido (dura 15 min): renova uma vez e repete a chamada, sem a tela perceber.
  // Várias chamadas falhando juntas esperam o mesmo refresh (refreshSession faz só um pedido por vez).
  async onResponse({ response, id }) {
    const original = inFlight.get(id);
    inFlight.delete(id);
    if (!original || response.status !== 401) return response;

    // Outra chamada pode já ter renovado o token enquanto esta estava a caminho: aí basta repetir
    const current = getAccessToken();
    const alreadyRenewed = current !== null && original.headers.get("Authorization") !== `Bearer ${current}`;
    if (!alreadyRenewed && !(await refreshSession())) {
      endSession();
      return response;
    }

    original.headers.set("Authorization", `Bearer ${getAccessToken()}`);
    return fetch(original);
  },

  onError({ id }) {
    inFlight.delete(id);
  },
});
