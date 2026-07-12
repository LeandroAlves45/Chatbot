/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** URL base da API backend (ex.: http://localhost:5000) */
  readonly VITE_API_URL: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}