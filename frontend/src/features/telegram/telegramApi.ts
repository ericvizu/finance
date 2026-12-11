import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../lib/api/client";
import { unwrap } from "../../lib/api/errors";

// O chat do Telegram onde o bot deixa o resumo do mês fixado
export interface TelegramStatus {
  /** false: o servidor não tem token de bot (Telegram:BotToken) */
  enabled: boolean;
  botUsername: string | null;
  linked: boolean;
  linkedAt: string | null;
  summarySentAt: string | null;
}

export interface TelegramLinkCode {
  code: string;
  /** t.me/<bot>?start=<código>; null se o servidor não sabe o nome do bot */
  url: string | null;
  expiresAt: string;
}

const keys = { status: ["telegram"] as const };

/** Pergunta a cada 3 s enquanto espera: o chat ser ligado (código pendente) ou o primeiro resumo chegar */
export function useTelegramStatus(waitingLink = false) {
  return useQuery({
    queryKey: keys.status,
    queryFn: async (): Promise<TelegramStatus> => {
      const r = await unwrap(api.GET("/api/Telegram"));
      return {
        enabled: r.enabled ?? false,
        botUsername: r.botUsername ?? null,
        linked: r.linked ?? false,
        linkedAt: r.linkedAt ?? null,
        summarySentAt: r.summarySentAt ?? null,
      };
    },
    refetchInterval: (query) =>
      waitingLink || (query.state.data?.linked && !query.state.data.summarySentAt) ? 3000 : false,
  });
}

export function useCreateTelegramLink() {
  return useMutation({
    mutationFn: async (): Promise<TelegramLinkCode> => {
      const r = await unwrap(api.POST("/api/Telegram/link"));
      return { code: r.code ?? "", url: r.url ?? null, expiresAt: r.expiresAt ?? "" };
    },
  });
}

export function useRefreshTelegram() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async () => {
      await unwrap(api.POST("/api/Telegram/refresh"));
    },
    // O bot atualiza na próxima volta (segundos): busca o horário novo depois
    onSuccess: () => setTimeout(() => queryClient.invalidateQueries({ queryKey: keys.status }), 20000),
  });
}

export function useUnlinkTelegram() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async () => {
      await unwrap(api.DELETE("/api/Telegram"));
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.status }),
  });
}
