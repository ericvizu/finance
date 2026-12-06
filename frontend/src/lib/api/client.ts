import createClient from "openapi-fetch";
import type { paths } from "./schema";

// Cliente tipado da API: rotas, parâmetros e respostas vêm do Swagger (npm run gen:api).
// credentials "include" envia o cookie do refresh token, que o navegador só manda para /api/User.
export const api = createClient<paths>({
  baseUrl: import.meta.env.VITE_API_URL,
  credentials: "include",
});
