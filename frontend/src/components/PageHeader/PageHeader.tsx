import type { ReactNode } from "react";
import styles from "./PageHeader.module.css";

interface PageHeaderProps {
  section: string;
  title: string;
  actions?: ReactNode;
}

// Cabeçalho padrão das páginas: caminho ("Finance / Seção"), título e ações à direita
export function PageHeader({ section, title, actions }: PageHeaderProps) {
  return (
    <header className={styles.header}>
      <span className={styles.crumb}>Finance / {section}</span>
      <h1 className={styles.title}>{title}</h1>
      <span className={styles.spacer} />
      {actions}
    </header>
  );
}
