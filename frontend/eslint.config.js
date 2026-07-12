import js from '@eslint/js'
import globals from 'globals'
import reactHooks from 'eslint-plugin-react-hooks'
import reactRefresh from 'eslint-plugin-react-refresh'
import tseslint from 'typescript-eslint'
import eslintConfigPrettier from 'eslint-config-prettier'

export default tseslint.config(
  { ignores: ['dist', 'coverage'] },
  {
    files: ['**/*.{ts,tsx}'],
    extends: [js.configs.recommended, ...tseslint.configs.recommended],
    languageOptions: { globals: globals.browser },
    // plugins aqui: em flat config, as regras "react-hooks/*" e "react-refresh/*"
    // só existem se o plugin estiver registado no mesmo objeto de config
    plugins: {
      'react-hooks': reactHooks,
      'react-refresh': reactRefresh,
    },
    rules: {
      ...reactHooks.configs.recommended.rules,
      'react-refresh/only-export-components': ['warn', { allowConstantExport: true }],
      '@typescript-eslint/no-unused-vars': ['warn', { argsIgnorePattern: '^_', varsIgnorePattern: '^_' }],
      '@typescript-eslint/no-explicit-any': 'warn',
      'prefer-const': 'error',
      'no-var': 'error',
      "react-refresh/only-export-components": [
      "warn",
      {
        "allowConstantExport": true,
        "allowExportNames": ["buttonVariants"]
      },
    ]},
  },
  // desliga regras de formatação que colidem com o Prettier —
  // ESLint fica com a qualidade de código, Prettier com a formatação (npm run format)
  eslintConfigPrettier,
)
