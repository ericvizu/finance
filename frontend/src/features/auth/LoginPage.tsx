import { useState, type FormEvent } from "react";
import { Link, useNavigate } from "react-router";
import { api } from "../../lib/api/client";
import { AuthLayout } from "./AuthLayout";
import { PasswordField } from "./PasswordField";
import styles from "./Auth.module.css";

export default function LoginPage() {
  const navigate = useNavigate();
  const [error, setError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    setPending(true);
    setError(null);
    try {
      const { response } = await api.POST("/api/User/login", {
        body: { email: String(form.get("email")), password: String(form.get("password")) },
      });
      if (response.ok) {
        navigate("/");
        return;
      }
      setError(response.status === 401 ? "E-mail ou senha inválidos." : "Não foi possível entrar. Tente novamente.");
    } catch {
      setError("Não foi possível conectar ao servidor. Verifique se a API está rodando.");
    } finally {
      setPending(false);
    }
  }

  return (
    <AuthLayout
      title="Entrar"
      subtitle="Acesse suas finanças."
      footer={
        <>
          Ainda não tem conta? <Link to="/register">Criar conta</Link>
        </>
      }
    >
      <form className={styles.form} onSubmit={handleSubmit}>
        <div className={styles.field}>
          <label className={styles.label} htmlFor="login-email">
            E-mail
          </label>
          <input
            id="login-email"
            name="email"
            type="email"
            className={styles.input}
            autoComplete="username"
            required
            autoFocus
          />
        </div>
        <PasswordField label="Senha" autoComplete="current-password" />
        {error && (
          <p className={styles.error} role="alert">
            {error}
          </p>
        )}
        <button type="submit" className={styles.submit} disabled={pending}>
          {pending ? "Entrando…" : "Entrar"}
        </button>
      </form>
    </AuthLayout>
  );
}
