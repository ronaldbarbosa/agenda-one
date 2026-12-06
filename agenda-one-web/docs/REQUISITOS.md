# Requisitos da interface web

Este documento descreve o escopo da aplicação web. As regras de negócio do
domínio permanecem definidas em `../agenda-one-api/REQUISITOS.md`; aqui estão os
requisitos de interação, navegação e apresentação.

## 1. Escopo

Aplicação SPA para autenticação, organização semanal de atividades, gestão de
agendas, conta do usuário e notificações push no navegador.

## 2. Telas e rotas

| Tela | Rota | Acesso |
| --- | --- | --- |
| Login | `/login` | Apenas visitantes |
| Cadastro | `/cadastro` | Apenas visitantes |
| Painel semanal | `/dashboard` | Autenticado |
| Minha conta | `/minha-conta` | Autenticado |
| Rota raiz | `/` | Redireciona para o painel |
| Rota inexistente | `*` | Redireciona para o login |

## 3. Requisitos funcionais

| ID | Requisito |
| --- | --- |
| RF-WEB-01 | Autenticar usuário com email e senha, retornando ao destino solicitado |
| RF-WEB-02 | Cadastrar usuário com nome, email, senha e confirmação de senha |
| RF-WEB-03 | Exibir os requisitos de senha durante o cadastro |
| RF-WEB-04 | Persistir a sessão, renovar o token automaticamente e encerrar a sessão quando expirada |
| RF-WEB-05 | Proteger rotas autenticadas e impedir acesso de usuários logados às telas de login e cadastro |
| RF-WEB-06 | Exibir painel semanal com seleção de agenda, navegação entre semanas e retorno para a semana atual |
| RF-WEB-07 | Alternar entre visualização em grade horária e lista diária, preservando a preferência |
| RF-WEB-08 | Criar, editar, ativar, desativar, reativar e excluir agendas |
| RF-WEB-09 | Gerenciar compartilhamentos de agenda por email, incluindo listagem e revogação |
| RF-WEB-10 | Criar, editar, excluir e mover atividades no calendário |
| RF-WEB-11 | Alterar o status de atividades entre confirmação, conclusão e cancelamento |
| RF-WEB-12 | Criar, editar e encerrar recorrências de atividades |
| RF-WEB-13 | Editar ou excluir uma ocorrência específica, escolhendo entre ocorrência e série |
| RF-WEB-14 | Exibir feriados nacionais na semana sem bloquear o uso do painel em caso de falha |
| RF-WEB-15 | Exibir a agenda compartilhada em modo somente leitura para quem não é o dono |
| RF-WEB-16 | Atualizar perfil, alterar senha, ativar/desativar e excluir a própria conta |
| RF-WEB-17 | Ativar e desativar notificações push por navegador |
| RF-WEB-18 | Exibir estados de carregamento, sucesso e erro nas operações |

## 4. Requisitos não funcionais

| ID | Requisito |
| --- | --- |
| RNF-WEB-01 | Tipagem estática com TypeScript e verificação via `vue-tsc` |
| RNF-WEB-02 | Testes automatizados com Vitest, Vue Test Utils e `jsdom` |
| RNF-WEB-03 | Lint e formatação com ESLint, Oxlint e Prettier |
| RNF-WEB-04 | Tokens de sessão armazenados em `sessionStorage` e nunca expostos em logs |
| RNF-WEB-05 | Interface responsiva para diferentes larguras de tela |
| RNF-WEB-06 | Acessibilidade básica com rótulos, `aria-*`, `aria-live` e foco visível |
| RNF-WEB-07 | Rotas carregadas sob demanda para reduzir o bundle inicial |
| RNF-WEB-08 | Tratamento centralizado de erros e mensagens amigáveis |
| RNF-WEB-09 | Push disponível apenas em navegadores com service worker, PushManager e Notification |

## 5. Regras de interface

- A sessão só é considerada autenticada enquanto o access token estiver válido ou
  houver refresh token válido.
- Um 401 limpa a sessão e redireciona o usuário para o login.
- Apenas o dono da agenda pode criar, editar, compartilhar ou excluir agendas e
  atividades; usuários compartilhados têm acesso somente leitura.
- Agenda inativa não recebe novas atividades e precisa ser reativada antes de ser
  editada ou excluída.
- Ao editar ou excluir uma ocorrência recorrente, o usuário escolhe entre alterar
  apenas aquela ocorrência ou a série inteira, quando aplicável.
- Falhas ao carregar feriados exibem aviso, mas não impedem a visualização nem a
  edição das atividades.
- As notificações push dependem de configuração habilitada no servidor, permissão
  do navegador e assinatura ativa naquele navegador.
- A exclusão da conta encerra a sessão e leva o usuário ao login.

## 6. Referências

- Regras de negócio e requisitos da API: `../agenda-one-api/REQUISITOS.md`.
- Arquitetura do frontend: `ARQUITETURA.md`.
- Recursos e tecnologias: `RECURSOS.md`.
- Rastreabilidade de implementação e testes: `RASTREABILIDADE.md`.
