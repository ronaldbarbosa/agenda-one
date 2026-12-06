# Recursos e tecnologias — AgendaOne Web

Visão resumida dos principais recursos da interface web e das tecnologias usadas
na implementação. A aplicação consome a API do AgendaOne e organiza o frontend
por feature, com estado local para cada tela e autenticação compartilhada.

## Visão geral

- SPA em Vue 3 com TypeScript e Vite.
- Rotas protegidas e carregadas sob demanda.
- Sessão com access token, refresh token e renovação automática.
- Painel semanal com duas visualizações de calendário.
- Componentes visuais com PrimeVue e tema Aura.
- Notificações push via service worker e Web Push.

## Principais recursos

### Autenticação e sessão

- Login com email e senha.
- Cadastro com confirmação e exibição dos requisitos de senha.
- Persistência da sessão em `sessionStorage`.
- Renovação automática do token antes da expiração e após 401.
- Logout manual e limpeza automática da sessão em caso de não autorizado.
- Redirecionamento para o destino original após o login.

### Painel semanal

- Seleção de agenda ativa.
- Navegação entre semanas e retorno para a semana atual.
- Visualização em grade horária ou lista diária, com preferência salva.
- Exibição de feriados nacionais na semana.
- Aviso não bloqueante quando os feriados não podem ser carregados.
- Destaque do dia atual e organização das atividades por horário.

### Agendas e compartilhamentos

- Criação e edição de agendas.
- Ativação, desativação e reativação.
- Exclusão de agenda.
- Listagem de compartilhamentos por email.
- Concessão e revogação de acesso somente leitura.
- Restrição das ações de escrita ao dono da agenda.

### Atividades, ocorrências e recorrências

- Criação de atividade a partir de um horário do calendário.
- Edição e exclusão de atividades.
- Movimentação de atividades por arrastar e soltar, com atualização do horário.
- Alteração de status: confirmação, conclusão e cancelamento.
- Criação, edição e encerramento de séries recorrentes.
- Edição e exclusão de ocorrências individuais.
- Escolha entre alterar apenas a ocorrência ou a série inteira.

### Conta do usuário

- Consulta e atualização de nome e email.
- Alteração de senha com confirmação.
- Ativação e desativação da conta.
- Exclusão da conta com encerramento da sessão.
- Ativação e desativação de notificações push neste navegador.

### Notificações push

- Consulta da disponibilidade e da chave pública configurada na API.
- Registro do service worker.
- Solicitação de permissão ao navegador.
- Assinatura e cancelamento por navegador.
- Sincronização de assinaturas existentes ao abrir a conta.
- Exibição de notificações e abertura do painel ao clicar no lembrete.

### Experiência de uso

- Feedback de carregamento, sucesso e erro nas operações.
- Mensagens de validação agrupadas a partir da resposta da API.
- Layout responsivo com breakpoints para telas menores.
- Rótulos, `aria-*`, `aria-live` e foco visível para acessibilidade.
- Rotas carregadas sob demanda.

## Tecnologias

| Área | Tecnologia |
| --- | --- |
| Framework | Vue 3 |
| Linguagem | TypeScript |
| Build e dev server | Vite |
| Roteamento | Vue Router |
| Estado global | Pinia |
| Componentes visuais | PrimeVue e tema Aura |
| Comunicação HTTP | Fetch API |
| Notificações | Service Worker e Web Push |
| Formatação | Intl |
| Testes | Vitest, Vue Test Utils e jsdom |
| Qualidade | ESLint, Oxlint e Prettier |
| Verificação de tipos | vue-tsc |
