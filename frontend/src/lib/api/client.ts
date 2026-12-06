import createClient from "openapi-fetch";
import type { paths } from "./schema";
import { getAccessToken } from "../auth/session";

// Cliente tipado da API: rotas, parâmetros e respostas vêm do Swagger (npm run gen:api).
// credentials "include" envia o cookie do refresh token, que o navegador só manda para /api/User.
export const api = createClient<paths>({
  baseUrl: import.meta.env.VITE_API_URL,
  credentials: "include",
});

// Toda chamada leva o access token da sessão, se houver
api.use({
  onRequest({ request }) {
    const token = getAccessToken();
    if (token) request.headers.set("Authorization", `Bearer ${token}`);
    return request;
  },
});
