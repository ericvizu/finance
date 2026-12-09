import type { ReactNode } from "react";
import {
  FieldError,
  Input,
  Label,
  Text,
  TextField as AriaTextField,
  type TextFieldProps as AriaTextFieldProps,
} from "react-aria-components";
import styles from "./field.module.css";

export interface FieldBaseProps {
  label?: string;
  /** Ajuda curta embaixo do campo */
  description?: ReactNode;
  /** Erro vindo de fora (ex.: resposta da API); some quando o campo volta a ser válido */
  errorMessage?: string;
}

// Rótulo com o asterisco de obrigatório (o asterisco é só visual; o leitor de tela já anuncia "obrigatório")
export function FieldLabel({ label, isRequired }: { label?: string; isRequired?: boolean }) {
  if (!label) return null;
  return (
    <Label className={styles.label}>
      {label}
      {isRequired && (
        <span className={styles.required} aria-hidden>
          *
        </span>
      )}
    </Label>
  );
}

// Ajuda e erro do campo, sempre na mesma ordem
export function FieldHelp({ description, errorMessage }: FieldBaseProps) {
  return (
    <>
      {description && (
        <Text slot="description" className={styles.description}>
          {description}
        </Text>
      )}
      <FieldError className={styles.error}>{errorMessage}</FieldError>
    </>
  );
}

export interface TextFieldProps
  extends FieldBaseProps, Omit<AriaTextFieldProps, "className" | "children" | "isInvalid"> {
  placeholder?: string;
  /** Ícone no começo do campo */
  icon?: ReactNode;
  /** No fim do campo, dentro da borda (ex.: o "×" de limpar) */
  end?: ReactNode;
}

// Campo de texto: rótulo, controle e ajuda/erro ligados por acessibilidade
export function TextField({ label, description, errorMessage, placeholder, icon, end, ...props }: TextFieldProps) {
  return (
    <AriaTextField {...props} isInvalid={errorMessage ? true : undefined} className={styles.field}>
      <FieldLabel label={label} isRequired={props.isRequired} />
      <div className={styles.control}>
        {icon && <span className={styles.icon}>{icon}</span>}
        <Input className={styles.input} placeholder={placeholder} />
        {end}
      </div>
      <FieldHelp description={description} errorMessage={errorMessage} />
    </AriaTextField>
  );
}

// Formulário em duas colunas (rótulo à esquerda), como no painel lateral do mockup
export function FormGrid({ children }: { children: ReactNode }) {
  return <div className={styles.grid}>{children}</div>;
}
