import { useEffect, useRef, useState } from "react";
import { useAuth } from "../../lib/auth/auth";
import { googleClientId, loadGoogle } from "../../lib/auth/google";
import styles from "./Auth.module.css";

interface GoogleButtonProps {
  /** "Fazer login com o Google" no login, "Inscrever-se com o Google" no cadastro */
  text: "signin_with" | "signup_with";
}

// Botão oficial do Google (desenhado pelo script deles) + "ou" separando do formulário.
// Sem VITE_GOOGLE_CLIENT_ID configurado, não aparece nada: o login por e-mail e senha continua igual
export function GoogleButton({ text }: GoogleButtonProps) {
  if (!googleClientId) return null;
  return <GoogleButtonInner text={text} />;
}

function GoogleButtonInner({ text }: GoogleButtonProps) {
  const { loginWithGoogle } = useAuth();
  const container = useRef<HTMLDivElement>(null);
  const [error, setError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  // O callback é registrado uma vez no script do Google; a ref mantém a versão atual do login
  const login = useRef(loginWithGoogle);
  useEffect(() => {
    login.current = loginWithGoogle;
  }, [loginWithGoogle]);

  useEffect(() => {
    let cancelled = false;
    loadGoogle()
      .then((google) => {
        if (cancelled || !container.current) return;
        google.accounts.id.initialize({
          client_id: googleClientId,
          callback: async ({ credential }) => {
            setPending(true);
            setError(null);
            try {
              const result = await login.current(credential);
              if (result.ok) return;
              setError(
                result.status === 401
                  ? "O Google não confirmou esta conta. Tente de novo ou use e-mail e senha."
                  : result.status === 503
                    ? "O login com Google não está configurado na API."
                    : "Não foi possível entrar com o Google. Tente novamente.",
              );
            } catch {
              setError("Não foi possível conectar ao servidor. Verifique se a API está rodando.");
            } finally {
              setPending(false);
            }
          },
        });
        const dark = document.documentElement.dataset.theme === "dark";
        google.accounts.id.renderButton(container.current, {
          type: "standard",
          theme: dark ? "filled_black" : "outline",
          size: "large",
          text,
          shape: "rectangular",
          logo_alignment: "center",
          // Largura do cartão (o Google aceita de 200 a 400 px)
          width: Math.min(400, Math.max(200, container.current.clientWidth)),
          locale: "pt-BR",
        });
      })
      .catch(() => {
        if (!cancelled) setError("Não foi possível carregar o login com Google. Verifique a internet.");
      });
    return () => {
      cancelled = true;
    };
  }, [text]);

  return (
    <div className={styles.google}>
      <div className={styles.divider}>
        <span>ou</span>
      </div>
      <div ref={container} className={styles.googleButton} aria-busy={pending || undefined} />
      {pending && (
        <p className={styles.hint} role="status">
          Entrando com o Google…
        </p>
      )}
      {error && (
        <p className={styles.error} role="alert">
          {error}
        </p>
      )}
    </div>
  );
}
