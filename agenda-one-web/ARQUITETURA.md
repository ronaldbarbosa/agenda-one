# Arquitetura

**Justificativa:** Vue 3 + TypeScript + Vite, com organização por feature.

## 1. Organização por feature

- `src/app`: bootstrap da aplicação, plugins e configuração do router.
- `src/features/auth`: login, cadastro, sessão, conta e notificações push.
- `src/features/dashboard`: painel semanal, agendas, atividades e recorrências.
- `src/shared`: componentes de UI, layouts, estilos, cliente HTTP, sessão e tipos
  compartilhados.
- Cada feature concentra pages, components, composables, stores, API e tipos
  próprios, mantendo o domínio visual próximo de quem o utiliza.

## 2. Camadas internas

- **Pages:** declaram as rotas e coordenam os componentes da tela.
- **Components:** concentram apresentação, formulários e diálogos.
- **Composables:** mantêm estado e ações de uma feature, como `useAuth`,
  `useDashboard` e `useNotificacoesPush`.
- **Stores:** guardam estado global. Hoje o principal é o `authStore`, com a
  sessão e o usuário autenticado.
- **API:** módulos por feature que traduzem as chamadas para o backend.
- **Shared:** cliente HTTP, persistência de sessão, tipos e componentes
  reutilizáveis.

## 3. Estado e sessão

- O `authStore` (Pinia) expõe sessão, usuário, estado de autenticação e ações de
  login, cadastro, perfil, senha, ativação e exclusão de conta.
- A sessão é persistida em `sessionStorage`, reduzindo a exposição dos tokens em
  relação ao `localStorage`.
- A sessão é restaurada na navegação e validada pela expiração do access token e
  do refresh token.
- O cliente HTTP renova o token automaticamente quando o access token está
  próximo de expirar ou quando a API responde 401.
- Eventos globais (`agenda-one:unauthorized` e `agenda-one:session-updated`)
  mantêm o store sincronizado com o cliente HTTP.

## 4. Roteamento e proteção de acesso

- Vue Router com rotas lazy-loaded por feature.
- `meta.requiresAuth` redireciona visitantes para o login, preservando o destino
  original.
- `meta.guestOnly` impede que usuários autenticados acessem login e cadastro.
- Rota raiz redireciona para o painel; rotas inexistentes redirecionam para o
  login.

## 5. Comunicação com a API

- `apiRequest` centraliza chamadas `fetch`, monta a URL base, injeta o Bearer
  token e trata respostas.
- O refresh token é renovado uma única vez por vez, evitando requisições
  concorrentes de renovação.
- Após um 401, a requisição original é repetida uma vez com o novo token.
- Erros de validação da API são agrupados e exibidos ao usuário; os demais erros
  são convertidos em mensagens amigáveis.
- Em desenvolvimento, o Vite faz proxy de `/api` para a API local.

## 6. Interface

- PrimeVue com tema Aura para componentes de formulário, diálogos, menus e
  feedback.
- Estilos globais em `src/assets/styles` e estilos específicos por componente.
- Layout responsivo com breakpoints para telas menores.
- Uso de rótulos, `aria-*`, `aria-live` e estados de foco para melhorar a
  acessibilidade.
- Preferência de visualização do calendário (grade horária ou lista diária)
  persistida em `localStorage`.

## 7. Notificações push

- O service worker em `public/service-worker.js` recebe eventos `push` e
  `notificationclick`.
- O composable `useNotificacoesPush` consulta a configuração, registra o service
  worker, solicita permissão e gerencia a assinatura do navegador.
- Assinaturas existentes são sincronizadas com a API ao abrir a página de conta.
- Ao desativar, a assinatura é removida na API e cancelada no navegador.

## 8. Testes

- Vitest com Vue Test Utils e ambiente `jsdom`.
- Testes de componentes, composables, stores, API, router e cliente HTTP.
- Chamadas externas são simuladas com mocks de `fetch`.
- Cobertura atual: 185 testes em 28 arquivos, com 98,14% de statements.

## 9. Decisões

- Estado do painel fica no composable da feature; apenas autenticação é global.
- Sessão em `sessionStorage`, com renovação automática e limpeza em caso de 401.
- Tipos da API ficam próximos de cada feature para facilitar a leitura do fluxo.
- Testes focados no comportamento visível ao usuário, não em detalhes internos.
