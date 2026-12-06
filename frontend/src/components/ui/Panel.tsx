import type { ReactNode } from "react";
import styles from "./Panel.module.css";

interface PanelProps {
  title?: ReactNode;
  /** Texto menor ao lado do título (ex.: "58 lançamentos") */
  subtitle?: ReactNode;
  /** Ações à direita do título */
  actions?: ReactNode;
  children: ReactNode;
}

// Cartão de conteúdo das páginas: título opcional e o conteúdo (tabela, lista, formulário)
export function Panel({ title, subtitle, actions, children }: PanelProps) {
  return (
    <section className={styles.panel}>
      {(title || actions) && (
        <header className={styles.header}>
          {title && <h2 className={styles.title}>{title}</h2>}
          {subtitle && <small className={styles.subtitle}>{subtitle}</small>}
          {actions && <div className={styles.actions}>{actions}</div>}
        </header>
      )}
      {children}
    </section>
  );
}
