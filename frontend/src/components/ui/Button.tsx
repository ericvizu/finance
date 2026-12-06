import type { ReactNode } from "react";
import { Button as AriaButton, type ButtonProps as AriaButtonProps } from "react-aria-components";
import { LoaderCircle } from "lucide-react";
import styles from "./Button.module.css";

type Variant = "default" | "primary" | "danger" | "ghost";

export interface ButtonProps extends Omit<AriaButtonProps, "className" | "children"> {
  variant?: Variant;
  size?: "md" | "sm";
  children?: ReactNode;
}

// Botão do app: padrão (contorno), principal (cor de destaque), perigo e sem borda.
// isPending mostra o carregando e bloqueia novos cliques sem perder o foco.
export function Button({ variant = "default", size = "md", children, ...props }: ButtonProps) {
  return (
    <AriaButton {...props} className={styles.button} data-variant={variant} data-size={size}>
      {({ isPending }) => (
        <>
          {isPending && <LoaderCircle size={14} className={styles.spinner} aria-hidden />}
          {children}
        </>
      )}
    </AriaButton>
  );
}

export interface IconButtonProps extends Omit<AriaButtonProps, "className" | "children"> {
  /** Texto lido pelo leitor de tela e mostrado ao passar o mouse */
  label: string;
  size?: "md" | "sm";
  children: ReactNode;
}

// Botão quadrado só com ícone (fechar painel, voltar mês…); o rótulo é obrigatório para acessibilidade
export function IconButton({ label, size = "md", children, ...props }: IconButtonProps) {
  return (
    <AriaButton {...props} aria-label={label} className={styles.icon} data-size={size}>
      <span title={label} className={styles.iconInner}>
        {children}
      </span>
    </AriaButton>
  );
}
