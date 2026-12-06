import { QueryClient } from "@tanstack/react-query";

// Cache das chamadas à API: dados ficam "frescos" por 30s e as telas atualizam depois de salvar
export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      retry: 1,
      refetchOnWindowFocus: false,
    },
  },
});
