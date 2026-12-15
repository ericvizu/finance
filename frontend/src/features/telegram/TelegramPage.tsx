import { useEffect, useState } from "react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Button } from "../../components/ui/Button";
import { ConfirmDelete, ErrorState, InlineError, LoadingState } from "../../components/ui/Feedback";
import { Panel } from "../../components/ui/Panel";
import { errorMessage } from "../../lib/api/errors";
import { formatDateTime } from "../../lib/date";
import {
  useCreateTelegramLink,
  useRefreshTelegram,
  useTelegramStatus,
  useUnlinkTelegram,
  type TelegramLinkCode,
} from "./telegramApi";
import styles from "./TelegramPage.module.css";

// Configurações › Telegram: liga o chat onde o bot deixa o resumo do mês fixado
export default function TelegramPage() {
  // O código gerado e o horário do vínculo quando ele foi gerado: o código foi usado quando esse horário muda
  const [code, setCode] = useState<{ link: TelegramLinkCode; linkedAtBefore: string | null } | null>(null);
  const status = useTelegramStatus(code !== null);
  const createLink = useCreateTelegramLink();
  const refresh = useRefreshTelegram();
  const unlink = useUnlinkTelegram();

  const pendingCode = code?.link ?? null;

  // Ligou: o código já foi usado (e a tela para de perguntar)
  const linkedAt = status.data?.linkedAt ?? null;
  useEffect(() => {
    if (code && linkedAt !== code.linkedAtBefore) setCode(null);
  }, [code, linkedAt]);

  const generate = () => {
    const linkedAtBefore = status.data?.linkedAt ?? null;
    createLink.mutate(undefined, { onSuccess: (link) => setCode({ link, linkedAtBefore }) });
  };

  return (
    <>
      <PageHeader section="Configurações" title="Telegram" />
      <Panel title="Resumo no Telegram">
        {status.isPending ? (
          <LoadingState />
        ) : status.isError ? (
          <ErrorState message={errorMessage(status.error)} onRetry={() => status.refetch()} />
        ) : !status.data.enabled ? (
          <div className={styles.body}>
            <p className={styles.text}>
              O servidor ainda não tem um bot do Telegram. Crie um no @BotFather e coloque o token na configuração
              (passo a passo no README, seção Telegram). Depois de reiniciar a API, esta tela libera o vínculo.
            </p>
          </div>
        ) : (
          <div className={styles.body}>
            <div className={styles.state}>
              <span className={styles.dot} data-on={status.data.linked || undefined} aria-hidden />
              {status.data.linked ? "Chat ligado" : "Nenhum chat ligado"}
            </div>

            {status.data.linked ? (
              <p className={styles.text}>
                Ligado em {formatDateTime(status.data.linkedAt)}.{" "}
                {status.data.summarySentAt
                  ? `Resumo atualizado pela última vez em ${formatDateTime(status.data.summarySentAt)}.`
                  : "O resumo chega em alguns segundos."}{" "}
                Um lançamento feito pelo bot atualiza o resumo na hora; um feito aqui, uns minutos depois, enquanto o
                app estiver rodando.
              </p>
            ) : (
              <p className={styles.text}>
                Gere um link, abra no celular e toque em <strong>Iniciar</strong>. O bot fixa o resumo do mês no chat
                (restante, despesas fixas que ainda vêm, faturas e saldos) e mantém ele atualizado.
              </p>
            )}

            {pendingCode && (
              <div className={styles.code} role="status">
                {pendingCode.url ? (
                  <a className={styles.link} href={pendingCode.url} target="_blank" rel="noreferrer">
                    {pendingCode.url}
                  </a>
                ) : (
                  <span>
                    Mande <code className={styles.link}>/start {pendingCode.code}</code> para o bot.
                  </span>
                )}
                <small className={styles.text}>
                  Vale até {formatDateTime(pendingCode.expiresAt)} e só uma vez. Esperando o chat…
                </small>
              </div>
            )}

            <div className={styles.actions}>
              {status.data.linked && (
                <Button
                  variant="primary"
                  isPending={refresh.isPending}
                  onPress={() => refresh.mutate()}
                >
                  Atualizar agora
                </Button>
              )}
              <Button
                variant={status.data.linked ? "default" : "primary"}
                isPending={createLink.isPending}
                onPress={generate}
              >
                {status.data.linked ? "Ligar outro chat" : pendingCode ? "Gerar outro link" : "Gerar link"}
              </Button>
              {status.data.linked && (
                <ConfirmDelete
                  label="Desvincular"
                  question="Desvincular este chat?"
                  confirmLabel="Sim, desvincular"
                  isPending={unlink.isPending}
                  onConfirm={() => unlink.mutate(undefined, { onSuccess: () => setCode(null) })}
                />
              )}
            </div>
            {refresh.isSuccess && <small className={styles.text}>O resumo é atualizado em alguns segundos.</small>}
            {(createLink.error || refresh.error || unlink.error) && (
              <InlineError>{errorMessage(createLink.error ?? refresh.error ?? unlink.error)}</InlineError>
            )}
          </div>
        )}
      </Panel>

      <Panel title="Comandos do bot">
        <div className={styles.body}>
          <dl className={styles.commands}>
            <dt>/resumo</dt>
            <dd>o resumo do mês agora (e atualiza o fixado)</dd>
            <dt>/mes</dt>
            <dd>despesas do mês por categoria</dd>
            <dt>/marcadores</dt>
            <dd>gasto do mês por marcador</dd>
          </dl>
          <p className={styles.text}>
            Para lançar, escreva como no lançamento rápido (ex.: <code>8,75 coca picpay</code>): o bot mostra o que
            entendeu e só salva quando você toca em Salvar. A data é a do dia em que a mensagem foi enviada.
          </p>
          <p className={styles.text}>
            O bot só responde enquanto o app estiver rodando no PC. O que ele já mandou fica no celular.
          </p>
        </div>
      </Panel>
    </>
  );
}
