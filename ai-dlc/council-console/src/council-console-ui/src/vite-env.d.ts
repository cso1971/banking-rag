/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_CONSOLE_SERVER_URL?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
