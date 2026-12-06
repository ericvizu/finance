// "Sign in with Google" (Google Identity Services): carrega o script do Google uma vez e expõe só o que o app usa.
// O botão devolve um ID token (credential) que a API valida em POST /api/User/google

export const googleClientId = import.meta.env.VITE_GOOGLE_CLIENT_ID?.trim() ?? "";

interface CredentialResponse {
  credential: string;
}

export interface GoogleButtonOptions {
  type?: "standard" | "icon";
  theme?: "outline" | "filled_blue" | "filled_black";
  size?: "large" | "medium" | "small";
  text?: "signin_with" | "signup_with" | "continue_with" | "signin";
  shape?: "rectangular" | "pill" | "circle" | "square";
  logo_alignment?: "left" | "center";
  width?: number;
  locale?: string;
}

interface GoogleIdentity {
  accounts: {
    id: {
      initialize(config: {
        client_id: string;
        callback: (response: CredentialResponse) => void;
        ux_mode?: "popup" | "redirect";
        auto_select?: boolean;
        cancel_on_tap_outside?: boolean;
      }): void;
      renderButton(parent: HTMLElement, options: GoogleButtonOptions): void;
      disableAutoSelect(): void;
    };
  };
}

declare global {
  interface Window {
    google?: GoogleIdentity;
  }
}

const SCRIPT_URL = "https://accounts.google.com/gsi/client";
let loading: Promise<GoogleIdentity> | null = null;

export function loadGoogle(): Promise<GoogleIdentity> {
  if (window.google) return Promise.resolve(window.google);
  loading ??= new Promise((resolve, reject) => {
    const script = document.createElement("script");
    script.src = SCRIPT_URL;
    script.async = true;
    script.onload = () =>
      window.google ? resolve(window.google) : reject(new Error("Google script loaded without API"));
    script.onerror = () => {
      // Deixa tentar de novo na próxima vez que o botão aparecer (ex.: estava sem internet)
      loading = null;
      script.remove();
      reject(new Error("Could not load the Google script"));
    };
    document.head.appendChild(script);
  });
  return loading;
}
