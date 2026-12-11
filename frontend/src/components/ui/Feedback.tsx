import { useState, type ReactNode } from "react";
import { AlertCircle, LoaderCircle } from "lucide-react";
import { Button } from "./Button";
import styles from "./Feedback.module.css";

// Erro de um formulário ou ação (ex.: resposta da API), anunciado pelo leitor de tela
export function InlineError({ children }: { children: ReactNode }) {
  return (
    <div className={styles.error} role="alert">
      <AlertCircle size={14} aria-hidden className={styles.errorIcon} />
      <span>{children}</span>
    </div>
  );
}

export function LoadingState({ children = "Carregando…" }: { children?: ReactNode }) {
  return (
    <div className={styles.state} role="status">
      <LoaderCircle size={16} className={styles.spinner} aria-hidden />
      {children}
    </div>
  );
}

export function ErrorState({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <div className={styles.state} role="alert">
      <span className="neg">{message}</span>
      {onRetry && (
        <Button size="sm" onPress={onRetry}>
          Tentar de novo
        </Button>
      )}
    </div>
  );
}

interface ConfirmDeleteProps {
  /** Texto do botão (ex.: "Excluir") */
  label?: string;
  /** Pergunta mostrada antes de confirmar */
  question?: string;
  /** Botão que confirma (ex.: "Sim, desvincular") */
  confirmLabel?: string;
  isPending?: boolean;
  onConfirm: () => void;
}

// Excluir em dois passos: o primeiro clique pergunta, o segundo confirma
export function ConfirmDelete({
  label = "Excluir",
  question = "Excluir de vez?",
  confirmLabel = "Sim, excluir",
  isPending,
  onConfirm,
}: ConfirmDeleteProps) {
  const [asking, setAsking] = useState(false);
  if (!asking) {
    return (
      <Button size="sm" variant="danger" onPress={() => setAsking(true)}>
        {label}
      </Button>
    );
  }
  return (
    <span className={styles.confirm}>
      <span className={styles.question}>{question}</span>
      <Button size="sm" variant="danger" isPending={isPending} onPress={onConfirm} autoFocus>
        {confirmLabel}
      </Button>
      <Button size="sm" variant="ghost" onPress={() => setAsking(false)}>
        Não
      </Button>
    </span>
  );
}
