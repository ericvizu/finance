/// <reference types="vite/client" />

/** Versão do app (package.json), igual à tag do Git: "1.0.0" */
declare const __APP_VERSION__: string;

interface ImportMetaEnv {
  readonly VITE_API_URL: string;
  /** OAuth Client ID do Google; sem ele o botão "Entrar com Google" não aparece */
  readonly VITE_GOOGLE_CLIENT_ID?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
