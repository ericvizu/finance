import { useId, useState } from "react";
import { Eye, EyeOff } from "lucide-react";
import styles from "./Auth.module.css";

interface PasswordFieldProps {
  label: string;
  autoComplete: "current-password" | "new-password";
  minLength?: number;
  hint?: string;
}

// Campo de senha com botão para mostrar/esconder o que foi digitado
export function PasswordField({ label, autoComplete, minLength, hint }: PasswordFieldProps) {
  const id = useId();
  const [visible, setVisible] = useState(false);

  return (
    <div className={styles.field}>
      <label className={styles.label} htmlFor={id}>
        {label}
      </label>
      <div className={styles.passwordWrap}>
        <input
          id={id}
          name="password"
          type={visible ? "text" : "password"}
          className={styles.input}
          autoComplete={autoComplete}
          required
          minLength={minLength}
          maxLength={50}
          aria-describedby={hint ? `${id}-hint` : undefined}
        />
        <button
          type="button"
          className={styles.reveal}
          onClick={() => setVisible((v) => !v)}
          aria-label={visible ? "Esconder senha" : "Mostrar senha"}
          aria-pressed={visible}
        >
          {visible ? <EyeOff size={16} /> : <Eye size={16} />}
        </button>
      </div>
      {hint && (
        <span id={`${id}-hint`} className={styles.hint}>
          {hint}
        </span>
      )}
    </div>
  );
}
