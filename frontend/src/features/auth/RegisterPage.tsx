import { useState, type FormEvent } from "react";
import { Link, useNavigate } from "react-router";
import { api } from "../../lib/api/client";
import { AuthLayout } from "./AuthLayout";
import { PasswordField } from "./PasswordField";
import styles from "./Auth.module.css";

export default function RegisterPage() {
  const navigate = useNavigate();
  const [error, setError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const name = String(form.get("name")).trim();
    const email = String(form.get("email")).trim();
    const password = String(form.get("password"));
    setPending(true);
    setError(null);
    try {
      const { response } = await api.POST("/api/User", { body: { name, email, password } });
      if (!response.ok) {
        // A API responde 400 com texto quando o e-mail já existe; as outras regras já são checadas no formulário
        setError(
          response.status === 400
            ? "Não foi possível criar a conta. Este e-mail pode já estar em uso."
            : "Não foi possível criar a conta. Tente novamente.",
        );
        return;
      }
      // Conta criada: entra direto, sem pedir os dados de novo
      const login = await api.POST("/api/User/login", { body: { email, password } });
      navigate(login.response.ok ? "/" : "/login");
    } catch {
      setError("Não foi possível conectar ao servidor. Verifique se a API está rodando.");
    } finally {
      setPending(false);
    }
  }

  return (
    <AuthLayout
      title="Criar conta"
      subtitle="Leva menos de um minuto."
      footer={
        <>
          Já tem conta? <Link to="/login">Entrar</Link>
        </>
      }
    >
      <form className={styles.form} onSubmit={handleSubmit}>
        <div className={styles.field}>
          <label className={styles.label} htmlFor="register-name">
            Nome
          </label>
          <input
            id="register-name"
            name="name"
            className={styles.input}
            autoComplete="name"
            required
            minLength={3}
            maxLength={100}
            autoFocus
          />
        </div>
        <div className={styles.field}>
          <label className={styles.label} htmlFor="register-email">
            E-mail
          </label>
          <input
            id="register-email"
            name="email"
            type="email"
            className={styles.input}
            autoComplete="email"
            required
            maxLength={150}
          />
        </div>
        <PasswordField label="Senha" autoComplete="new-password" minLength={5} hint="De 5 a 50 caracteres." />
        {error && (
          <p className={styles.error} role="alert">
            {error}
          </p>
        )}
        <button type="submit" className={styles.submit} disabled={pending}>
          {pending ? "Criando conta…" : "Criar conta"}
        </button>
      </form>
    </AuthLayout>
  );
}
