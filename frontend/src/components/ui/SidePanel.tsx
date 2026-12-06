import type { ReactNode } from "react";
import { X } from "lucide-react";
import { IconButton } from "./Button";
import styles from "./SidePanel.module.css";

// Página com lista + painel lateral (edição do item escolhido). Em telas estreitas o painel flutua por cima, à direita.
export function SidePanelLayout({ children, panel }: { children: ReactNode; panel?: ReactNode }) {
  return (
    <div className={styles.layout} data-with-panel={panel ? true : undefined}>
      <div className={styles.content}>{children}</div>
      {panel}
    </div>
  );
}

interface SidePanelProps {
  title: ReactNode;
  /** Selo ao lado do título (ex.: "editando", "3 selecionados") */
  badge?: ReactNode;
  /** Mostra o botão de fechar; Esc dentro do painel também fecha */
  onClose?: () => void;
  /** Nada escolhido ainda: painel apagado, só com a explicação */
  idle?: boolean;
  children: ReactNode;
}

export function SidePanel({ title, badge, onClose, idle, children }: SidePanelProps) {
  return (
    <aside
      className={styles.panel}
      data-idle={idle || undefined}
      aria-label={typeof title === "string" ? title : undefined}
      onKeyDown={(e) => {
        if (e.key === "Escape" && onClose && !e.defaultPrevented) onClose();
      }}
    >
      <header className={styles.header}>
        <h2 className={styles.title}>{title}</h2>
        {badge && <span className={styles.badge}>{badge}</span>}
        {onClose && (
          <span className={styles.close}>
            <IconButton label="Fechar painel" size="sm" onPress={onClose}>
              <X size={14} />
            </IconButton>
          </span>
        )}
      </header>
      <div className={styles.body}>{children}</div>
    </aside>
  );
}

// Explicação do painel vazio e avisos curtos dentro dele
export function PanelNote({ children }: { children: ReactNode }) {
  return <div className={styles.note}>{children}</div>;
}

// Linha de botões no fim do painel (salvar, duplicar, excluir…)
export function PanelActions({ children }: { children: ReactNode }) {
  return <div className={styles.actions}>{children}</div>;
}
