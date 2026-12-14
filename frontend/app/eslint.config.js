// Configuration ESLint 9 (format « flat »), mêmes règles que l'ancien .eslintrc.cjs
import js from "@eslint/js";
import globals from "globals";
import react from "eslint-plugin-react";
import reactHooks from "eslint-plugin-react-hooks";
import reactRefresh from "eslint-plugin-react-refresh";
import prettier from "eslint-config-prettier";

export default [
  {
    ignores: [
      "dist",
      "coverage",
      "playwright-report",
      "playwright-report-fullstack",
      "test-results",
      "test-results-fullstack",
    ],
  },

  js.configs.recommended,
  react.configs.flat.recommended,
  react.configs.flat["jsx-runtime"],

  {
    files: ["**/*.{js,jsx,cjs,mjs}"],
    languageOptions: {
      ecmaVersion: "latest",
      globals: {
        ...globals.browser,
        ...globals.es2020,
        ...globals.node, // module.exports dans les fichiers de configuration
        ...globals.jest, // describe, it, expect dans les tests (vi s'importe depuis vitest)
      },
      parserOptions: { ecmaFeatures: { jsx: true } },
    },
    settings: { react: { version: "18.2" } },
    plugins: {
      "react-hooks": reactHooks,
      "react-refresh": reactRefresh,
    },
    rules: {
      // Règles recommandées de react-hooks (identiques à la v4)
      "react-hooks/rules-of-hooks": "error",
      "react-hooks/exhaustive-deps": "warn",

      "react/prop-types": "off",
      "react/jsx-no-target-blank": "off",
      "react-refresh/only-export-components": ["warn", { allowConstantExport: true }],
    },
  },

  // Toujours en dernier : éteint les règles de mise en forme, laissées à Prettier
  prettier,
];
