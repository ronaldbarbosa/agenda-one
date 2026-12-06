# Rastreabilidade — Requisitos, Implementação e Testes

Este material relaciona os requisitos da interface web com os arquivos que os
implementam e os testes que os cobrem. As regras de negócio do domínio estão em
`../agenda-one-api/REQUISITOS.md` e `../agenda-one-api/RASTREABILIDADE.md`.

## Como executar

```bash
# instalar dependências
npm install

# ambiente de desenvolvimento
npm run dev

# testes em modo watch
npm run test:unit

# testes uma vez
npx vitest run

# cobertura
npx vitest run --coverage

# verificação de tipos
npm run type-check

# lint e formatação
npm run lint
npm run format

# build de produção
npm run build
```

## Visão geral

| Área | Implementação | Testes |
| --- | --- | --- |
| Bootstrap e plugins | `src/main.ts`, `src/app/plugins/index.ts` | `src/app/plugins/__tests__/plugins.spec.ts`, `src/__tests__/App.spec.ts` |
| Rotas e guards | `src/app/router/index.ts`, `routes.ts` de cada feature | `src/app/router/__tests__/router.spec.ts`, `src/features/auth/__tests__/routes.spec.ts` |
| Autenticação | `src/features/auth/**` | testes de API, store, composables, formulários e páginas |
| Painel | `src/features/dashboard/**` | testes de API, composable, componentes, página e utilitários |
| Infraestrutura compartilhada | `src/shared/lib/**`, `src/shared/types/**` | `httpClient.spec.ts`, `session.spec.ts` |
| Push | `useNotificacoesPush`, `notificacoesApi`, `public/service-worker.js` | `useNotificacoesPush.spec.ts`, `notificacoesApi.spec.ts` |

## 1. Requisitos funcionais

| ID | Implementação | Testes |
| --- | --- | --- |
| RF-WEB-01 | `PaginaLogin`, `FormularioLogin`, `useAuth`, `authStore`, `authApi`, `router` | `FormularioLogin.spec.ts`, `PaginaLogin.spec.ts`, `useAuth.spec.ts`, `authStore.spec.ts`, `authApi.spec.ts`, `router.spec.ts` |
| RF-WEB-02 | `PaginaCadastro`, `FormularioCadastro`, `useAuth`, `authStore`, `authApi` | `FormularioCadastro.spec.ts`, `PaginaCadastro.spec.ts`, `useAuth.spec.ts`, `authStore.spec.ts` |
| RF-WEB-03 | `FormularioCadastro` com requisitos de senha e confirmação | `FormularioCadastro.spec.ts` |
| RF-WEB-04 | `session.ts`, `httpClient.ts`, `authStore` | `session.spec.ts`, `httpClient.spec.ts`, `authStore.spec.ts` |
| RF-WEB-05 | `src/app/router/index.ts` e `routes.ts` com `requiresAuth` e `guestOnly` | `router.spec.ts`, `routes.spec.ts` |
| RF-WEB-06 | `PaginaPainel`, `CalendarioSemanal`, `ListaAgendaSemanal`, `useDashboard`, `dashboardApi`, `utils` | `PaginaPainel.spec.ts`, `CalendarioSemanal.spec.ts`, `ListaAgendaSemanal.spec.ts`, `useDashboard.spec.ts`, `dashboardApi.spec.ts`, `utils.spec.ts` |
| RF-WEB-07 | `PaginaPainel` com preferência em `localStorage` e alternância de visualização | `PaginaPainel.spec.ts`, `CalendarioSemanal.spec.ts`, `ListaAgendaSemanal.spec.ts` |
| RF-WEB-08 | `useDashboard`, `dashboardApi`, `DialogoAgenda`, `DialogoExcluirAgenda` | `useDashboard.spec.ts`, `dashboardApi.spec.ts`, `DialogoAgenda.spec.ts`, `DialogosConfirmacao.spec.ts`, `PaginaPainel.spec.ts` |
| RF-WEB-09 | `DialogoCompartilhamentosAgenda`, `useDashboard`, `dashboardApi` | `DialogosRecorrenciaCompartilhamento.spec.ts`, `useDashboard.spec.ts`, `dashboardApi.spec.ts` |
| RF-WEB-10 | `PaginaPainel`, `DialogoAtividade`, `CalendarioSemanal`, `useDashboard`, `dashboardApi` | `PaginaPainel.spec.ts`, `DialogoAtividade.spec.ts`, `CalendarioSemanal.spec.ts`, `useDashboard.spec.ts`, `dashboardApi.spec.ts` |
| RF-WEB-11 | `MenuAcoesAtividade`, `CalendarioSemanal`, `useDashboard`, `dashboardApi` | `MenuAcoesAtividade.spec.ts`, `CalendarioSemanal.spec.ts`, `useDashboard.spec.ts` |
| RF-WEB-12 | `DialogoRecorrencia`, `DialogoEncerrarRecorrencia`, `useDashboard`, `dashboardApi` | `DialogosRecorrenciaCompartilhamento.spec.ts`, `useDashboard.spec.ts`, `dashboardApi.spec.ts` |
| RF-WEB-13 | `DialogoEscopoAtividade`, `DialogoExcluirAtividade`, `useDashboard`, `dashboardApi` | `DialogosConfirmacao.spec.ts`, `PaginaPainel.spec.ts`, `useDashboard.spec.ts` |
| RF-WEB-14 | `PaginaPainel`, `CalendarioSemanal`, `ListaAgendaSemanal`, `useDashboard`, `dashboardApi` | `PaginaPainel.spec.ts`, `CalendarioSemanal.spec.ts`, `ListaAgendaSemanal.spec.ts`, `useDashboard.spec.ts` |
| RF-WEB-15 | `PaginaPainel` e componentes com `podeGerenciar`, `podeCriarAtividade` e menu do dono | `PaginaPainel.spec.ts`, `MenuAcoesAtividade.spec.ts`, `CalendarioSemanal.spec.ts` |
| RF-WEB-16 | `PaginaMinhaConta`, `authStore`, `authApi` | `PaginaMinhaConta.spec.ts`, `authStore.spec.ts`, `authApi.spec.ts` |
| RF-WEB-17 | `useNotificacoesPush`, `notificacoesApi`, `PaginaMinhaConta`, `public/service-worker.js` | `useNotificacoesPush.spec.ts`, `notificacoesApi.spec.ts`, `PaginaMinhaConta.spec.ts` |
| RF-WEB-18 | `useAuth`, `useDashboard`, `httpClient` e componentes de mensagem | `useAuth.spec.ts`, `useDashboard.spec.ts`, `httpClient.spec.ts`, testes de páginas e diálogos |

## 2. Requisitos não funcionais

| ID | Implementação | Evidência |
| --- | --- | --- |
| RNF-WEB-01 | `tsconfig.app.json` com TypeScript e `noUncheckedIndexedAccess`; `vue-tsc` | `npm run type-check` e `npm run build` |
| RNF-WEB-02 | `vitest.config.ts`, Vue Test Utils e `jsdom` | 185 testes em 28 arquivos |
| RNF-WEB-03 | `eslint.config.ts`, `.oxlintrc.json` e `.prettierrc.json` | `npm run lint` e `npm run format` |
| RNF-WEB-04 | `session.ts` usando `sessionStorage`; tokens não são logados | `session.spec.ts`, `httpClient.spec.ts` |
| RNF-WEB-05 | Breakpoints `@media` em layouts, painel, calendário e diálogos | Verificação manual |
| RNF-WEB-06 | Rótulos, `aria-*`, `aria-live` e estados de foco | Parcialmente coberto por testes de componentes |
| RNF-WEB-07 | Rotas com `import()` dinâmico | `routes.spec.ts`, `router.spec.ts` |
| RNF-WEB-08 | `apiRequest` e composables normalizando mensagens de erro | `httpClient.spec.ts`, `useAuth.spec.ts`, `useDashboard.spec.ts` |
| RNF-WEB-09 | `useNotificacoesPush` verifica `serviceWorker`, `PushManager` e `Notification` | `useNotificacoesPush.spec.ts` |

## 3. Mapa de testes por arquivo

| Arquivo | Cobertura |
| --- | --- |
| `src/app/plugins/__tests__/plugins.spec.ts` | Instalação de Pinia, PrimeVue e router |
| `src/app/router/__tests__/router.spec.ts` | Guards de autenticação, redirecionamentos e rota inexistente |
| `src/__tests__/App.spec.ts` | Montagem da aplicação |
| `src/features/auth/api/__tests__/authApi.spec.ts` | Login, cadastro, perfil, senha, ativação e exclusão |
| `src/features/auth/api/__tests__/notificacoesApi.spec.ts` | Configuração e assinaturas push |
| `src/features/auth/composables/__tests__/useAuth.spec.ts` | Estados de carregamento e erro de login/cadastro |
| `src/features/auth/composables/__tests__/useNotificacoesPush.spec.ts` | Suporte, permissão, assinatura e cancelamento |
| `src/features/auth/stores/__tests__/authStore.spec.ts` | Sessão, perfil, ativação, senha e logout |
| `src/features/auth/__tests__/FormularioCadastro.spec.ts` | Validação de senha e confirmação |
| `src/features/auth/__tests__/FormularioLogin.spec.ts` | Envio do formulário de login |
| `src/features/auth/__tests__/PaginaCadastro.spec.ts` | Fluxo de cadastro e redirecionamento |
| `src/features/auth/__tests__/PaginaLogin.spec.ts` | Login, mensagem de sucesso e destino |
| `src/features/auth/__tests__/PaginaMinhaConta.spec.ts` | Perfil, senha, ativação, exclusão e push |
| `src/features/auth/__tests__/routes.spec.ts` | Metadados das rotas de autenticação |
| `src/features/dashboard/api/__tests__/dashboardApi.spec.ts` | Agendas, atividades, recorrências, compartilhamentos e feriados |
| `src/features/dashboard/composables/__tests__/useDashboard.spec.ts` | Carregamento e operações do painel |
| `src/features/dashboard/__tests__/CabecalhoPainel.spec.ts` | Cabeçalho, usuário e logout |
| `src/features/dashboard/__tests__/CalendarioSemanal.spec.ts` | Grade, navegação, status, arrastar e soltar |
| `src/features/dashboard/__tests__/DialogoAgenda.spec.ts` | Criação e edição de agenda |
| `src/features/dashboard/__tests__/DialogoAtividade.spec.ts` | Criação e edição de atividade |
| `src/features/dashboard/__tests__/DialogosConfirmacao.spec.ts` | Confirmações de exclusão |
| `src/features/dashboard/__tests__/DialogosRecorrenciaCompartilhamento.spec.ts` | Recorrência e compartilhamentos |
| `src/features/dashboard/__tests__/ListaAgendaSemanal.spec.ts` | Visualização em lista diária |
| `src/features/dashboard/__tests__/MenuAcoesAtividade.spec.ts` | Ações e permissões do menu de atividade |
| `src/features/dashboard/__tests__/PaginaPainel.spec.ts` | Integração da página do painel |
| `src/features/dashboard/__tests__/utils.spec.ts` | Expansão de ocorrências, datas e formatação |
| `src/shared/lib/__tests__/httpClient.spec.ts` | Bearer, renovação, retry e mensagens de erro |
| `src/shared/lib/__tests__/session.spec.ts` | Persistência, expiração e limpeza da sessão |

## 4. Cobertura atual

- 185 testes aprovados em 28 arquivos.
- Statements: 98,14%.
- Branches: 95,61%.
- Functions: 98,87%.
- Lines: 99,07%.

## 5. Lacunas

- Não há testes end-to-end em navegador real.
- A responsividade é verificada manualmente.
- A acessibilidade tem cobertura parcial, sem testes automatizados dedicados.
- O fluxo real de push depende de permissão e service worker do navegador.
