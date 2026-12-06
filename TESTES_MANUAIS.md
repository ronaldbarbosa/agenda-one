# Testes manuais — Agenda One

Documento de roteiro para validação manual da API e da aplicação web do Agenda One.

- **Repositórios:** `agenda-one-api` (.NET 10) e `agenda-one-web` (Vue 3 + Vite).
- **API local:** `http://localhost:5158`
- **Swagger:** `http://localhost:5158/swagger`
- **OpenAPI:** `http://localhost:5158/openapi/v1.json`
- **Web local:** `http://localhost:5173` (porta padrão do Vite; o front encaminha `/api` para a API).
- **Banco:** PostgreSQL em `localhost:5432`, banco `agendaone`, usuário `agendaone`, senha `agenda1`.

> Marque cada caso com `[x]` somente após o resultado esperado ser observado. Registre evidências (print, vídeo, resposta HTTP, trace id e horário) para qualquer falha.

---

## 1. Escopo

Este roteiro cobre:

- cadastro, login, sessão, perfil, senha, ativação e exclusão de usuário;
- CRUD de agendas, ativação/desativação e exclusão em cascata;
- compartilhamento e revogação de acesso, incluindo acesso somente leitura;
- CRUD de atividades, validação de duração, conflitos, feriados, status e ocorrências recorrentes;
- criação, edição, encerramento e reativação de recorrências;
- consulta de feriados nacionais;
- configuração, registro e remoção de assinaturas push, além do envio real de lembretes;
- expurgo de dados excluídos, logs e tratamento de erros;
- fluxos da interface web, estados de erro, segurança e responsividade.

Funções **sem tela dedicada** também estão cobertas na seção de API: ativar/desativar/excluir usuário, obter atividade individual, criar/reativar recorrência após encerramento, endpoints de ocorrência, configuração/assinatura push e expurgo.

---

## 2. Preparação do ambiente

### 2.1 Pré-requisitos

- [v] .NET SDK 10 instalado.
- [v] Node.js e npm instalados.
- [v] PostgreSQL em execução.
- [v] Banco e usuário configurados conforme a connection string padrão.
- [v] Acesso à internet para a API de feriados (quando a agenda não permite feriados e a consulta é necessária).
- [v] Navegador Chromium ou Firefox atualizado.
- [v] Opcional: `psql`, `curl` e extensão REST Client/Swagger para os testes de API.

### 2.2 Banco de dados e API

No diretório `agenda-one-api`:

```bash
dotnet ef database update
dotnet run --project AgendaOne.Api
```

- [v] A API inicia sem erro e responde em `http://localhost:5158`.
- [v] `http://localhost:5158/swagger` abre a documentação.
- [v] As migrações estão aplicadas.

> **Atenção:** não use o banco de produção. Para uma base de teste isolada, altere a connection string ou use um banco PostgreSQL exclusivo. Limpezas destrutivas devem ser feitas apenas no ambiente de teste.

### 2.3 Aplicação web

Em outro terminal, no diretório `agenda-one-web`:

```bash
npm install
npm run dev
```

- [v] A web abre em `http://localhost:5173`.
- [v] Requisições para `/api/...` chegam à API em `localhost:5158`.
- [v] Login e listagem inicial funcionam sem erro de CORS.

### 2.4 Notificações push

- [v] A API está com `NotificacoesPush:ChavePublica` e `NotificacoesPush:ChavePrivada` preenchidas.
- [v] O navegador permite notificações para `localhost` (contexto seguro).
- [v] O service worker `/service-worker.js` é registrado ao abrir “Minha conta”.
- [v] Use dois perfis de navegador (normal + anônimo) ou dois navegadores para testar dono e convidado ao mesmo tempo. O token fica em `sessionStorage`.

### 2.5 Massa de dados sugerida

Crie três usuários exclusivos para o teste. Use um sufixo com data/hora para evitar colisão:

| Apelido | Nome | Email | Senha |
|---|---|---|---|
| **A** | Ana Teste | `ana.teste+<timestamp>@example.com` | `Senha@123` |
| **B** | Bruno Teste | `bruno.teste+<timestamp>@example.com` | `Senha@123` |
| **C** | Carla Teste | `carla.teste+<timestamp>@example.com` | `Senha@123` |

Massas principais:

| Item | Dono | Dados |
|---|---|---|
| Agenda A1 | A | `Pessoal A`, sem limites de duração, feriados bloqueados |
| Agenda A2 | A | `Trabalho A`, duração entre 30 e 120 minutos, feriados permitidos |
| Agenda B1 | B | `Pessoal B` |
| Atividade A1-1 | A/A1 | Futura, 60 minutos, sem conflito, sem recorrência |
| Atividade A1-2 | A/A1 | Mesmo horário da A1-1 para teste de conflito |
| Atividade recorrente | A/A2 | Semanal, início futuro, fim da série em data futura |

Datas:

- Use `SEGUNDA_FUTURA` para a semana exibida no painel, sempre no futuro.
- Para feriados, use o próximo feriado nacional futuro (por exemplo, Natal ou Confraternização Universal) e confirme a data em `GET /feriados` antes.
- Nos exemplos JSON, use timestamps ISO 8601 com `Z` (UTC). No painel, o horário é exibido no fuso do navegador.

### 2.6 Limpeza opcional do ambiente

Para recomeçar do zero em um banco de teste:

```bash
cd agenda-one-api
dotnet ef database drop -f
dotnet ef database update
```

> **Destrutivo.** Nunca execute no banco de produção. Alternativamente, crie novos usuários com sufixo e ignore os dados antigos.

---

## 3. Convenções de teste

### 3.1 Autenticação

- Exceto `POST /usuarios` e `POST /autenticacao/login`, todos os endpoints exigem `Authorization: Bearer <token>`.
- Obtenha o token no login e cole no botão **Authorize** do Swagger ou no header das requisições.
- O token expira em 60 minutos (`Jwt:ExpiracaoEmMinutos`).
- No front, a sessão é restaurada do `sessionStorage`; token expirado é descartado e o usuário volta ao login.

### 3.2 Status esperados

| Status | Uso geral |
|---|---|
| **200** | Consulta, criação, atualização e alteração de status bem-sucedidas |
| **204** | Exclusões, alteração de senha, encerramento de recorrência e operações de push sem corpo |
| **400** | Falha de validação (campos), argumento inválido ou período de feriados inválido |
| **401** | Token ausente/inválido/expirado ou credenciais de login inválidas |
| **403** | Usuário autenticado sem permissão (por exemplo, convidado tentando editar) |
| **404** | Recurso inexistente ou inacessível para o usuário |
| **422** | Regra de negócio violada |
| **502** | Resposta inválida do serviço externo de feriados |
| **503** | Serviço externo indisponível ou push desabilitado |

Formato geral de erro:

```json
{
  "titulo": "Regra de negócio violada",
  "status": 422,
  "detalhe": "Mensagem da regra.",
  "traceId": "..."
}
```

Falha de validação:

```json
{
  "titulo": "Requisição inválida",
  "status": 400,
  "erros": {
    "Titulo": ["O título é obrigatório."]
  },
  "traceId": "..."
}
```

> `GET /feriados` com datas válidas, mas período invertido ou acima de 31 dias, retorna **400 em texto puro**, não no formato JSON acima. Datas ausentes/mal formatadas falham antes, no model binding, e retornam `400` no formato de problem details do ASP.NET Core.

### 3.3 Como registrar o resultado

Para cada caso, anote:

- ID do caso (por exemplo, `API-ATI-03`);
- data/hora e ambiente;
- usuário utilizado;
- status HTTP e corpo relevante;
- trace id em caso de erro;
- evidência (print/vídeo);
- resultado: **Aprovado**, **Reprovado** ou **Bloqueado**.

### 3.4 Payloads base

Agenda:

```json
{
  "titulo": "Pessoal A",
  "descricao": "Agenda de testes",
  "permiteFeriados": false,
  "duracaoMinimaAtividade": "00:30:00",
  "duracaoMaximaAtividade": "02:00:00",
  "notificarCompartilhados": false
}
```

Atividade:

```json
{
  "agendaId": "<AGENDA_ID>",
  "titulo": "Consulta de teste",
  "descricao": "Atividade criada no roteiro manual",
  "dataInicio": "2027-01-10T10:00:00Z",
  "dataFim": "2027-01-10T11:00:00Z",
  "permiteConflito": false,
  "antecedenciaNotificacaoMinutos": 10,
  "tipoRecorrencia": null,
  "dataFimRecorrencia": null
}
```

Atividade recorrente:

```json
{
  "agendaId": "<AGENDA_ID>",
  "titulo": "Reunião semanal",
  "descricao": "Série de testes",
  "dataInicio": "2027-01-10T09:00:00Z",
  "dataFim": "2027-01-10T10:00:00Z",
  "permiteConflito": false,
  "antecedenciaNotificacaoMinutos": 5,
  "tipoRecorrencia": 2,
  "dataFimRecorrencia": "2027-02-28T23:59:59Z"
}
```

Recorrência:

```json
{
  "tipoRecorrencia": 2,
  "dataFim": "2027-02-28T23:59:59Z"
}
```

Ocorrência:

```json
{
  "atividadeId": "<ATIVIDADE_ID>",
  "dataInicioOriginal": "2027-01-17T09:00:00Z",
  "titulo": "Reunião semanal ajustada",login?redirect=/dashboard
  "descricao": "Somente esta ocorrência",
  "dataInicio": "2027-01-17T14:00:00Z",
  "dataFim": "2027-01-17T15:00:00Z",
  "permiteConflito": false,
  "antecedenciaNotificacaoMinutos": 10
}
```

Assinatura push:

```json
{
  "endpoint": "https://fcm.googleapis.com/fcm/send/<id>",
  "chavePublica": "<p256dh>",
  "chaveAutenticacao": "<auth>"
}
```

---

## 4. Smoke tests

### CT-SMK-01 · API e Swagger sobem
- **Passos:** inicie a API; abra `/swagger`; abra `/openapi/v1.json`.
- **Esperado:** UI do Swagger e documento OpenAPI carregam; não há erro de startup.
- [v] Aprovado

### CT-SMK-02 · Web carrega
- **Passos:** inicie a web; abra `http://localhost:5173`.
- **Esperado:** redireciona para `/login` e exibe o formulário de login.
- [v] Aprovado

### CT-SMK-03 · Cadastro e login do usuário A
- **Passos:** cadastre A; faça login.
- **Esperado:** cadastro retorna sucesso; login entra no `/dashboard`; nome de A aparece no cabeçalho.
- [v] Aprovado

### CT-SMK-04 · Agenda e atividade iniciais
- **Passos:** crie A1; crie uma atividade futura na grade; recarregue a página.
- **Esperado:** agenda e atividade persistem e continuam visíveis.
- [v] Aprovado

### CT-SMK-05 · Convidado lê, mas não edita
- **Passos:** compartilhe A1 com B; entre como B; abra A1.
- **Esperado:** B vê a agenda; botões de gerenciamento/escrita não aparecem; endpoints de escrita retornam 403.
- [v] Aprovado

### CT-SMK-06 · Feriados e push configurados
- **Passos:** consulte `GET /feriados` para a semana atual; abra “Minha conta” como A.
- **Esperado:** feriados retornam lista; seção de lembretes mostra “Ativar neste navegador” e não fica bloqueada por servidor.
- [v] Aprovado

---

## 5. Casos de interface web

### 5.1 Rotas, sessão e autenticação

#### UI-AUT-01 · Rota protegida sem sessão
- **Passos:** limpe o `sessionStorage`; acesse `/dashboard` e `/minha-conta`.
- **Esperado:** redireciona para `/login` com `?redirect=/dashboard` (ou rota original).
- [v] Aprovado

#### UI-AUT-02 · Rota de convidado com sessão ativa
- **Passos:** autenticado, acesse `/login` e `/cadastro`.
- **Esperado:** redireciona para `/dashboard`.
- [v] Aprovado

#### UI-AUT-03 · Rota inexistente
- **Passos:** acesse `/rota-que-nao-existe` sem sessão e com sessão.
- **Esperado:** sem sessão vai para `/login`; com sessão é redirecionado para `/dashboard`.
- [v] Aprovado

#### UI-AUT-04 · Redirecionamento após login
- **Passos:** sem sessão, acesse `/minha-conta`; faça login.
- **Esperado:** após autenticar, abre `/minha-conta`, não o dashboard.
- [v] Aprovado

#### UI-AUT-05 · Login inválido
- **Passos:** informe email válido e senha errada; envie.
- **Esperado:** permanece no login; mensagem de credenciais inválidas; botão sai do loading.
- [v] Aprovado

#### UI-AUT-06 · Validação nativa do login
- **Passos:** tente enviar email vazio, email sem formato ou senha vazia.
- **Esperado:** navegador impede o envio; não há requisição.
- [v] Aprovado

#### UI-AUT-07 · Cadastro com confirmação divergente
- **Passos:** preencha senha e confirmação diferentes.
- **Esperado:** mensagem “As senhas não coincidem.”; botão “Criar minha conta” desabilitado; sem requisição.
- [v] Aprovado

#### UI-AUT-08 · Cadastro com sucesso
- **Passos:** cadastre um usuário novo; após sucesso, faça login.
- **Esperado:** volta ao login com “Conta criada. Entre com seu email e senha.”; email é preenchido; login funciona.
- [v] Aprovado

#### UI-AUT-09 · Cadastro com email duplicado
- **Passos:** tente cadastrar o mesmo email novamente.
- **Esperado:** permanece no cadastro; mensagem de erro da API; nenhum novo usuário é criado.
- [v] Aprovado

#### UI-AUT-10 · Cadastro com senha fraca
- **Passos:** tente cadastrar com senha `123456`.
- **Esperado:** API recusa; mensagem de erro é exibida; usuário não é criado.
- [v] Aprovado

#### UI-AUT-11 · Sair
- **Passos:** autenticado, abra o menu da conta no cabeçalho e clique em “Sair”.
- **Esperado:** volta ao login; `/dashboard` deixa de ser acessível; `sessionStorage` é limpo.
- [v] Aprovado

#### UI-AUT-12 · Token expirado ou inválido
- **Passos:** autenticado, edite o `agenda-one.session` no `sessionStorage` para um token inválido ou `expiraEm` no passado; recarregue ou navegue.
- **Esperado:** sessão é limpa; usuário volta ao login.
- [v] Aprovado

### 5.2 Painel e agendas

#### UI-AGE-01 · Estado inicial sem agendas
- **Passos:** entre com um usuário sem agendas.
- **Esperado:** painel exibe “Comece criando uma agenda” e botão “Criar minha primeira agenda”.
- [v] Aprovado

#### UI-AGE-02 · Criar primeira agenda
- **Passos:** clique em “Criar minha primeira agenda”; preencha nome e descrição; salve.
- **Esperado:** agenda aparece no seletor e fica selecionada; painel carrega a semana.
- [v] Aprovado

#### UI-AGE-03 · Validação de agenda
- **Passos:** deixe o nome vazio; informe duração mínima 0 ou máxima menor que a mínima.
- **Esperado:** botão de salvar desabilitado ou mensagem de validação; nenhuma agenda é criada.
- [v] Aprovado

#### UI-AGE-04 · Limites de duração exibidos na atividade
- **Passos:** crie uma agenda com mínimo 60 e máximo 90 minutos; abra “Nova atividade”.
- **Esperado:** ao escolher o início, a duração inicial sugerida respeita os limites; duração fora da faixa mostra erro no diálogo.
- [v] Aprovado

#### UI-AGE-05 · Editar agenda
- **Passos:** selecione A1; abra “Gerenciar” → “Editar agenda”; altere título/descrição/limites; salve.
- **Esperado:** seletor e cabeçalho refletem os novos dados; dados persistem após recarregar.
- [v] Aprovado

#### UI-AGE-06 · Desativar e reativar agenda
- **Passos:** A1 ativa; “Gerenciar” → “Desativar agenda”; depois “Reativar agenda”.
- **Esperado:** ao desativar, aparece aviso “Esta agenda está inativa...” e “Nova atividade” fica desabilitado; ao reativar, aviso some e criação volta.
- [v] Aprovado

#### UI-AGE-07 · Agenda compartilhada é somente leitura
- **Passos:** entre como B e selecione A1 compartilhada.
- **Esperado:** aviso “Esta agenda foi compartilhada com você...”; botão “Gerenciar” não aparece; “Nova atividade” desabilitado; não é possível editar/excluir atividades.
- [v] Aprovado

#### UI-AGE-08 · Excluir agenda
- **Passos:** como A, selecione A1; “Gerenciar” → “Excluir agenda”; confirme.
- **Esperado:** diálogo avisa que atividades e séries serão excluídas; após confirmar, agenda some da lista e a próxima agenda ativa é selecionada.
- [v] Aprovado

#### UI-AGE-09 · Cancelar exclusão de agenda
- **Passos:** abra o diálogo de exclusão e clique em “Manter agenda”.
- **Esperado:** diálogo fecha; agenda permanece.
- [v] Aprovado

#### UI-AGE-10 · Menu de agenda inativa
- **Passos:** selecione uma agenda inativa e abra “Gerenciar”.
- **Esperado:** aparece “Reativar agenda” e “Editar ou excluir: reative a agenda primeiro” desabilitado.
- [v] Aprovado

#### UI-AGE-11 · Navegação entre semanas e “Hoje”
- **Passos:** use `‹`, `›` e “Hoje” na grade e na lista do dia.
- **Esperado:** o período exibido muda; “Hoje” retorna à semana atual; atividades são recarregadas sem erro.
- [v] Aprovado

#### UI-AGE-12 · Alternar grade horária e lista do dia
- **Passos:** use “Grade horária” e “Lista do dia”; selecione dias na lista.
- **Esperado:** a visualização muda; a lista mostra apenas atividades do dia selecionado e o dia atual é destacado.
- [v] Aprovado

#### UI-AGE-13 · Layout responsivo do painel
- **Passos:** reduza a janela para 360 px e 768 px.
- **Esperado:** toolbar se reorganiza, grade rola horizontalmente, botões permanecem acessíveis e não há sobreposição.
- [v] Aprovado

### 5.3 Atividades

#### UI-ATI-01 · Criar atividade pelo botão
- **Passos:** agenda própria ativa; clique em “Nova atividade”; preencha título, início/fim futuros; salve.
- **Esperado:** atividade aparece no dia/horário corretos; status “Agendada”; persiste após recarregar.
- [v] Aprovado

#### UI-ATI-02 · Criar atividade clicando na grade
- **Passos:** clique em um horário futuro vago.
- **Esperado:** diálogo abre com o horário pré-preenchido e fim calculado; salvar cria a atividade no horário escolhido.
- [v] Aprovado

#### UI-ATI-03 · Início no passado
- **Passos:** em “Nova atividade”, informe início anterior a agora.
- **Esperado:** mensagem “O início precisa estar no futuro.”; botão de criar desabilitado.
- [v] Aprovado

#### UI-ATI-04 · Fim anterior ao início
- **Passos:** informe fim anterior ao início.
- **Esperado:** mensagem de erro; não é possível salvar.
- [v] Aprovado

#### UI-ATI-05 · Título e descrição obrigatórios/limites
- **Passos:** tente salvar sem título; tente título/descrição acima do limite.
- **Esperado:** botão bloqueado para título vazio; campos limitam o tamanho no navegador; API não recebe dados inválidos.
- [v] Aprovado

#### UI-ATI-06 · Duração fora dos limites da agenda
- **Passos:** em agenda com limites, informe início/fim com duração menor/maior.
- **Esperado:** mensagem com os minutos mínimos/máximos; salvar desabilitado.
- [v] Aprovado

#### UI-ATI-07 · Conflito de horário
- **Passos:** crie A1-1; tente criar outra atividade no mesmo horário sem marcar “Permitir conflito”.
- **Esperado:** diálogo permanece aberto com mensagem de conflito; nada é criado.
- [v] Aprovado

#### UI-ATI-08 · Permitir conflito
- **Passos:** repita o caso anterior marcando “Permitir conflito de horário nesta atividade”.
- **Esperado:** atividade é criada sobreposta; ambas aparecem na grade.
- [v] Aprovado - verificado: basta uma das atividades (a nova ou a já existente) permitir conflito para a sobreposição ser aceita (`AtividadeOcorrencias.HaConflito`/handlers).

#### UI-ATI-09 · Adjacência não é conflito
- **Passos:** crie uma atividade que termina exatamente quando outra começa.
- **Esperado:** criação permitida.
- [v] Aprovado

#### UI-ATI-10 · Editar atividade não recorrente
- **Passos:** abra o menu `⋮` de A1-1 → “Editar”; altere título e horário; salve.
- **Esperado:** atividade é atualizada na grade; demais atividades não mudam.
- [v] Aprovado

#### UI-ATI-11 · Excluir atividade
- **Passos:** menu `⋮` → “Excluir”; confirme em “Excluir atividade”.
- **Esperado:** atividade some; diálogo fecha; não reaparece após recarregar.
- [v] Aprovado

#### UI-ATI-12 · Cancelar exclusão
- **Passos:** abra o diálogo de exclusão e clique em “Manter atividade”.
- **Esperado:** atividade permanece.
- [v] Aprovado

#### UI-ATI-13 · Confirmar atividade
- **Passos:** em atividade “Agendada”, menu `⋮` → “Confirmar”.
- **Esperado:** status muda para “Confirmada”; a opção “Concluir” passa a existir.
- [v] Aprovado

#### UI-ATI-14 · Concluir atividade
- **Passos:** em atividade “Confirmada”, menu `⋮` → “Concluir”.
- **Esperado:** status “Concluída”; não há mais ações de confirmar/concluir/cancelar.
- [v] Aprovado

#### UI-ATI-15 · Cancelar atividade
- **Passos:** em atividade “Agendada” ou “Confirmada”, menu `⋮` → “Cancelar atividade”.
- **Esperado:** status “Cancelada”; opções de status incompatíveis desaparecem.
- [v] Aprovado

#### UI-ATI-16 · Concluir ou confirmar em ordem inválida
- **Passos:** tente “Concluir” uma atividade ainda “Agendada”; tente “Confirmar” uma “Concluída”.
- **Esperado:** a opção não aparece no menu. Ao forçar via API, retorna 422.
- [v] Aprovado

#### UI-ATI-17 · Lembrete da atividade
- **Passos:** crie atividade futura com “Lembrete” de 5 minutos.
- **Esperado:** atividade é criada; o valor persiste ao reabrir a edição.
- [v] Aprovado

#### UI-ATI-18 · Atividade em feriado bloqueada na grade
- **Passos:** em agenda com feriados bloqueados, localize um dia de feriado na semana.
- **Esperado:** dia identificado como feriado; clicar nos horários não abre o diálogo.
- [v] Aprovado

#### UI-ATI-19 · Atividade em feriado pela API/UI
- **Passos:** em agenda com feriados bloqueados, tente criar atividade em data de feriado.
- **Esperado:** erro de regra de negócio; nada é criado.
- [v] Aprovado

#### UI-ATI-20 · Agenda permite feriados
- **Passos:** em agenda com “Permitir atividades em feriados nacionais”, crie atividade no feriado.
- **Esperado:** criação permitida; feriado continua destacado no calendário.
- [v] Aprovado

### 5.4 Recorrência

#### UI-REC-01 · Criar atividade recorrente
- **Passos:** em “Nova atividade”, marque “Repetir esta atividade”; escolha “Toda semana” e “Repetir até” futura; salve.
- **Esperado:** atividade original e ocorrências semanais aparecem na semana; menu exibe ações de série.
- [v] Aprovado

#### UI-REC-02 · Fim da recorrência anterior ao início
- **Passos:** marque recorrência e escolha “Repetir até” antes do início.
- **Esperado:** erro de validação; botão de criar desabilitado.
- [v] Aprovado

#### UI-REC-02b · Ocorrência fora do período da série
- **Passos:** edite somente uma ocorrência e defina o início antes do início da série ou depois do fim da recorrência.
- **Esperado:** erro de validação (“A data de início da ocorrência deve estar dentro do período da recorrência.”); a ocorrência não é salva e as demais permanecem visíveis.
- [ ] Aguardando reteste

#### UI-REC-03 · Editar série inteira
- **Passos:** em atividade recorrente, `⋮` → “Editar” → “Editar a série inteira”; altere título/horário; salve.
- **Esperado:** todas as ocorrências refletem a alteração; ajustes individuais anteriores são removidos.
- [x] Aprovado

#### UI-REC-04 · Editar somente uma ocorrência
- **Passos:** `⋮` → “Editar” → “Editar somente esta ocorrência”; altere título/horário; salve.
- **Esperado:** apenas aquela ocorrência muda; demais permanecem iguais.
- [v] Aprovado

#### UI-REC-05 · Excluir somente uma ocorrência
- **Passos:** `⋮` → “Excluir” → “Excluir somente esta ocorrência”; confirme.
- **Esperado:** apenas aquela ocorrência some; série continua.
- [v] Aprovado

#### UI-REC-06 · Excluir série inteira
- **Passos:** `⋮` → “Excluir” → “Excluir a série inteira”; confirme.
- **Esperado:** atividade e todas as ocorrências somem; lista não mostra mais a série.
- [v] Aprovado

#### UI-REC-07 · Editar configuração da recorrência
- **Passos:** em atividade recorrente, `⋮` → “Editar recorrência”; altere frequência/data final; “Salvar série”.
- **Esperado:** ocorrências são recalculadas na semana; dados persistem após recarregar.
- [v] Aprovado

#### UI-REC-08 · Encerrar série
- **Passos:** `⋮` → “Encerrar série”; leia o aviso e confirme.
- **Esperado:** ocorrências futuras deixam de aparecer; atividade original é mantida; menu deixa de exibir ações de recorrência.
- [v] Aprovado

#### UI-REC-09 · Ocorrência em feriado é ignorada
- **Passos:** crie série diária atravessando um feriado em agenda que bloqueia feriados.
- **Esperado:** ocorrências dos feriados não aparecem; demais dias aparecem; série não falha.
- [v] Aprovado

#### UI-REC-10 · Ajuste individual de ocorrência para feriado
- **Passos:** edite uma ocorrência de série para uma data de feriado em agenda bloqueada.
- **Esperado:** erro de regra; ocorrência não é salva.
- [v] Aprovado

#### UI-REC-11 · Reativação de série somente via API
- **Passos:** encerre uma série; `POST /atividades/{id}/recorrencia` com os mesmos dados.
- **Esperado:** recorrência é reativada; ocorrências voltam na UI após recarregar.
- [v] Aprovado

### 5.5 Compartilhamento

#### UI-COM-01 · Compartilhar com usuário existente
- **Passos:** como A, selecione A1; “Gerenciar” → “Gerenciar compartilhamentos”; informe email de B; “Conceder acesso”.
- **Esperado:** mensagem “Acesso concedido para <email>”; B aparece em “Acessos concedidos” como “Acesso ativo · somente leitura”.
- [v] Aprovado

#### UI-COM-02 · Compartilhar com usuário inexistente
- **Passos:** informe email não cadastrado.
- **Esperado:** erro; nenhum acesso é criado.
- [v] Aprovado

#### UI-COM-03 · Compartilhar consigo mesmo
- **Passos:** informe o próprio email de A.
- **Esperado:** erro “Não é possível compartilhar a agenda consigo mesmo.”; nenhum acesso é criado.
- [v] Aprovado

#### UI-COM-04 · Compartilhar novamente
- **Passos:** conceda acesso a B; repita o mesmo email.
- **Esperado:** operação idempotente; B não é duplicado na lista; mensagem de sucesso.
- [v] Aprovado

#### UI-COM-05 · Revogar acesso
- **Passos:** clique em “Revogar” ao lado de B.
- **Esperado:** B aparece como “Acesso revogado”; B deixa de ver a agenda; ao entrar como B, A1 não aparece.
- [v] Aprovado

#### UI-COM-06 · Reativar acesso revogado
- **Passos:** em “Acesso revogado”, clique em “Reativar”.
- **Esperado:** B volta a ver A1 como somente leitura.
- [v] Aprovado

#### UI-COM-07 · Convidado não acessa o gerenciador
- **Passos:** como B, abra A1.
- **Esperado:** botão de compartilhamentos/gerenciar não aparece; tentativa via API retorna 403.
- [v] Aprovado

#### UI-COM-08 · Compartilhamento de agenda inativa
- **Passos:** desative A1; tente gerenciar compartilhamentos.
- **Esperado:** ação indisponível ou erro 422; nenhum compartilhamento é alterado.
- [v] Aprovado

#### UI-COM-09 · Agenda compartilhada não aparece para terceiros
- **Passos:** compartilhe A1 somente com B; entre como C.
- **Esperado:** C não vê A1 em `/agendas` e recebe 404 ao tentar abrir.
- [v] Aprovado

### 5.6 Minha conta

#### UI-USU-01 · Abrir minha conta
- **Passos:** autenticado, menu da conta → “Minha conta”.
- **Esperado:** página exibe nome/email atuais e seções de dados, senha e notificações.
- [v] Aprovado

#### UI-USU-02 · Atualizar dados pessoais
- **Passos:** altere nome e email para valores válidos; “Salvar dados”.
- **Esperado:** mensagem “Seus dados foram atualizados.”; cabeçalho do painel reflete o novo nome; persiste após recarregar.
- [v] Aprovado

#### UI-USU-03 · Email inválido ou vazio
- **Passos:** tente salvar nome vazio, email vazio ou email sem formato.
- **Esperado:** validação; não há requisição válida; dados anteriores permanecem.
- [v] Aprovado

#### UI-USU-04 · Login após troca de email
- **Passos:** altere o email de A; saia; tente login com o email antigo e com o novo.
- **Esperado:** email antigo falha; email novo funciona; a sessão aberta antes da troca continua válida até expirar.
- [v] Aprovado

#### UI-USU-05 · Alterar senha com dados válidos
- **Passos:** informe senha atual correta, nova senha forte e confirmação; “Alterar senha”.
- **Esperado:** sucesso; campos são limpos; login com a nova senha funciona; senha antiga falha.
- [v] Aprovado

#### UI-USU-06 · Senha atual incorreta
- **Passos:** informe senha atual errada.
- **Esperado:** erro; senha não é alterada.
- [v] Aprovado

#### UI-USU-07 · Confirmação de senha divergente
- **Passos:** digite nova senha e confirmação diferentes.
- **Esperado:** mensagem “As senhas informadas não coincidem.”; botão desabilitado.
- [v] Aprovado

#### UI-USU-08 · Nova senha fraca
- **Passos:** tente trocar para uma senha que não atenda à política do Identity.
- **Esperado:** API recusa; mensagem de erro; senha atual continua funcionando.
- [v] Aprovado

#### UI-USU-09 · Ativar lembretes push
- **Passos:** “Minha conta” → “Ativar neste navegador”; permita notificações.
- **Esperado:** botão muda para “Desativar neste navegador”; estado “Lembretes push ativados neste navegador.”; assinatura registrada.
- [v] Aprovado

#### UI-USU-10 · Desativar lembretes push
- **Passos:** clique em “Desativar neste navegador”.
- **Esperado:** mensagem de desativação; botão volta a “Ativar neste navegador”; assinatura removida.
- [v] Aprovado

#### UI-USU-11 · Permissão de notificação negada
- **Passos:** bloqueie notificações para `localhost` nas configurações do navegador; recarregue “Minha conta”.
- **Esperado:** estado informa bloqueio; botão de ativar desabilitado.
- [v] Aprovado

#### UI-USU-12 · Navegador sem suporte a push
- **Passos:** use navegador sem `PushManager`/service worker (ou emule).
- **Esperado:** estado “Este navegador não oferece notificações push.”; botão desabilitado; restante da conta funciona.
- [v] Aprovado

#### UI-USU-13 · Servidor com push desabilitado
- **Passos:** remova as chaves VAPID do `appsettings` e reinicie a API; abra “Minha conta”.
- **Esperado:** estado informa que o envio não está configurado; botão desabilitado; API de registro retorna 503.
- [v] Aprovado

### 5.7 Estados de erro, segurança e acessibilidade

#### UI-GER-01 · API indisponível
- **Passos:** pare a API; recarregue o painel ou tente salvar.
- **Esperado:** mensagem “Não foi possível conectar à API...”; a UI não quebra; é possível tentar novamente após religar a API.
- [v] Aprovado

#### UI-GER-02 · Erro ao carregar agendas
- **Passos:** force erro na listagem de agendas (por exemplo, API parada) e abra o painel.
- **Esperado:** painel “Não foi possível carregar suas agendas” com botão “Tentar novamente”.
- [v] Aprovado

#### UI-GER-03 · Erro de feriados não bloqueia atividades
- **Passos:** force falha na consulta de feriados (token inválido ou API externa indisponível); abra a semana.
- **Esperado:** aviso “Não foi possível carregar os feriados desta semana...”; atividades continuam sendo exibidas; API ainda valida ao salvar.
- [v] Aprovado

#### UI-GER-04 · Erro de regra em diálogo
- **Passos:** provoque conflito/duração inválida/feriado.
- **Esperado:** mensagem dentro do diálogo; diálogo permanece aberto; dados preenchidos não são perdidos.
- [v] Aprovado

#### UI-GER-05 · XSS em título/descrição
- **Passos:** crie agenda/atividade com título `<img src=x onerror=alert(1)>`.
- **Esperado:** texto é exibido literalmente; nenhum script executa.
- [v] Aprovado

#### UI-GER-06 · Navegação por teclado
- **Passos:** use Tab/Shift+Tab/Enter/Espaço nos formulários, menus de atividade e diálogos.
- **Esperado:** foco visível; controles acessíveis; diálogos podem ser fechados; nenhum elemento inacessível apenas por mouse.
- [v] Aprovado

#### UI-GER-07 · Zoom e textos longos
- **Passos:** aplique zoom de 200%; use nome/email/título/descrição longos.
- **Esperado:** layout continua utilizável; textos não estouram botões/cartões.
- [v] Aprovado

#### UI-GER-08 · Sessão em outra aba
- **Passos:** abra o painel em duas abas; saia em uma.
- **Esperado:** a outra aba mantém a sessão até expirar ou até receber 401; comportamento documentado.
- [v] Aprovado

---

## 6. Casos de API

### 6.1 Autenticação e usuários

#### API-AUT-01 · Criar usuário
- **Requisição:** `POST /usuarios` sem token.
- **Corpo:** `{"nome":"Ana Teste","email":"ana...@example.com","senha":"Senha@123"}`
- **Esperado:** `200`; retorna `id`, `nome`, `email`, `ativo=true`; senha não aparece.
- [v] Aprovado

#### API-AUT-02 · Criar usuário com email duplicado
- **Requisição:** repita o cadastro do mesmo email.
- **Esperado:** `422`; erro de email já utilizado; não cria segundo usuário.
- [v] Aprovado

#### API-AUT-03 · Criar usuário com senha fraca
- **Requisição:** `POST /usuarios` com senha `123456`.
- **Esperado:** `422`; mensagens da política do Identity; usuário não é criado.
- [v] Aprovado

#### API-AUT-04 · Validação de cadastro
- **Casos:** nome vazio; email vazio; email inválido; nome > 150; email > 256; senha vazia.
- **Esperado:** `400`; `erros` contém as chaves correspondentes; nenhum usuário é criado.
- [v] Aprovado

#### API-AUT-05 · Login válido
- **Requisição:** `POST /autenticacao/login` sem token.
- **Corpo:** `{"email":"ana...@example.com","senha":"Senha@123"}`
- **Esperado:** `200`; retorna `token`, `expiraEm` (~60 min) e `usuario`; token acessa endpoints protegidos.
- [v] Aprovado

#### API-AUT-06 · Login com email em caixa diferente
- **Requisição:** login com `ANA...@EXAMPLE.COM`.
- **Esperado:** `200`; usuário é o mesmo.
- [v] Aprovado

#### API-AUT-07 · Login inválido
- **Casos:** senha errada; email inexistente.
- **Esperado:** `401`; detalhe “Email ou senha inválidos.”; nenhum token é retornado.
- [v] Aprovado

#### API-AUT-08 · Validação de login
- **Casos:** email vazio; email inválido; senha vazia.
- **Esperado:** `400`; erros de validação.
- [v] Aprovado

#### API-AUT-09 · Acesso sem token
- **Requisição:** `GET /usuarios/perfil` sem header.
- **Esperado:** `401`.
- [v] Aprovado

#### API-AUT-10 · Token inválido/adulterado
- **Requisição:** `GET /usuarios/perfil` com token alterado.
- **Esperado:** `401`; sessão do front é limpa se o erro ocorrer pela web.
- [v] Aprovado

#### API-AUT-11 · Token expirado
- **Passos:** aguarde a expiração ou gere token com expiração curta em ambiente de teste.
- **Esperado:** `401`; front redireciona ao login.
- [v] Aprovado

#### API-AUT-12 · Obter perfil
- **Requisição:** `GET /usuarios/perfil` como A.
- **Esperado:** `200`; dados de A; não expõe credenciais.
- [v] Aprovado

#### API-AUT-13 · Atualizar perfil
- **Requisição:** `PUT /usuarios/perfil` com nome/email válidos.
- **Esperado:** `200`; dados atualizados e persistidos.
- [v] Aprovado

#### API-AUT-14 · Atualizar perfil com email duplicado
- **Requisição:** altere o email de A para o email de B.
- **Esperado:** `422`; perfil não é alterado (ou transação íntegra).
- [v] Aprovado

#### API-AUT-15 · Validar atualização de perfil
- **Casos:** nome vazio; nome > 150; email inválido; email > 256.
- **Esperado:** `400`; erros de validação.
- [v] Aprovado

#### API-AUT-16 · Alterar senha
- **Requisição:** `PUT /usuarios/senha` com `{"senhaAtual":"Senha@123","novaSenha":"NovaSenha@456"}`.
- **Esperado:** `204`; login antigo falha; login novo funciona.
- [v] Aprovado

#### API-AUT-17 · Alterar senha com senha atual errada
- **Esperado:** `422`; senha não muda.
- [v] Aprovado

#### API-AUT-18 · Alterar senha com dados vazios
- **Esperado:** `400`; erros de validação.
- [v] Aprovado

#### API-AUT-19 · Desativar usuário
- **Requisição:** `PATCH /usuarios/ativacao` com `{"ativo":false}`.
- **Esperado:** `200`; `ativo=false`; login e leitura continuam, mas edição de perfil retorna `422` (somente leitura).
- [v] Aprovado

#### API-AUT-20 · Reativar usuário
- **Requisição:** `PATCH /usuarios/ativacao` com `{"ativo":true}`.
- **Esperado:** `200`; `ativo=true`; edição de perfil volta a funcionar.
- [v] Aprovado

#### API-AUT-21 · Excluir usuário
- **Requisição:** `DELETE /usuarios/perfil`.
- **Esperado:** `204`; `GET /usuarios/perfil` com o mesmo token retorna `404`; usuário não aparece mais em consultas; novo cadastro com o mesmo email falha até o expurgo.
- [v] Aprovado

#### API-AUT-22 · Excluir usuário já inativo
- **Pré:** usuário inativo.
- **Esperado:** `422`; não exclui.
- [v] Aprovado

#### API-AUT-23 · Excluir usuário novamente
- **Esperado:** `404`; operação idempotente do ponto de vista de recurso inexistente.
- [v] Aprovado

### 6.2 Agendas

#### API-AGE-01 · Criar agenda
- **Requisição:** `POST /agendas` autenticado.
- **Esperado:** `200`; `usuarioId` é o usuário do token; `ativo=true`.
- [v] Aprovado

#### API-AGE-02 · Criar agenda com valores padrão
- **Corpo:** apenas `titulo`, `descricao`, `permiteFeriados`.
- **Esperado:** `200`; durações nulas; `notificarCompartilhados=false`.
- [v] Aprovado

#### API-AGE-03 · Validação de criação
- **Casos:** título vazio; título > 150; descrição > 1000; duração mínima/máxima ≤ 0; máxima < mínima.
- **Esperado:** `400`; erros de validação.
- [v] Aprovado

#### API-AGE-04 · Listar agendas próprias e compartilhadas
- **Requisição:** `GET /agendas` como B após compartilhamento.
- **Esperado:** `200`; B vê suas agendas e A1; não vê agendas de C.
- [v] Aprovado

#### API-AGE-05 · Filtrar agendas
- **Requisições:** `?titulo=pessoal`, `?ativo=false`, `?pagina=1&tamanhoPagina=5`.
- **Esperado:** filtros e paginação corretos; `total`, `totalPaginas` coerentes.
- [v] Aprovado

#### API-AGE-06 · Paginação inválida
- **Requisições:** `pagina=0`; `tamanhoPagina=0`; `tamanhoPagina=101`.
- **Esperado:** `400`.
- [v] Aprovado

#### API-AGE-07 · Obter agenda própria
- **Requisição:** `GET /agendas/{id}` como dono.
- **Esperado:** `200`; dados da agenda.
- [v] Aprovado

#### API-AGE-08 · Obter agenda compartilhada
- **Requisição:** como B.
- **Esperado:** `200`; leitura permitida.
- [v] Aprovado

#### API-AGE-09 · Obter agenda sem acesso
- **Requisição:** como C.
- **Esperado:** `404`; não revela existência.
- [v] Aprovado

#### API-AGE-10 · Atualizar agenda própria ativa
- **Requisição:** `PUT /agendas/{id}`.
- **Esperado:** `200`; dados atualizados.
- [v] Aprovado

#### API-AGE-11 · Atualizar agenda compartilhada
- **Requisição:** como B.
- **Esperado:** `403`.
- [v] Aprovado

#### API-AGE-12 · Atualizar agenda inativa
- **Esperado:** `422`; reative antes.
- [v] Aprovado

#### API-AGE-13 · Desativar e reativar agenda
- **Requisições:** `PATCH /agendas/{id}/ativacao` com `{"ativo":false}` e depois `true`.
- **Esperado:** `200` nos dois; `ativo` refletido.
- [v] Aprovado

#### API-AGE-14 · Ativação por não dono
- **Esperado:** `403`.
- [v] Aprovado

#### API-AGE-15 · Excluir agenda e cascata
- **Passos:** crie atividade/recorrência/compartilhamento; `DELETE /agendas/{id}`.
- **Esperado:** `204`; agenda, atividades e recorrências deixam de aparecer; compartilhamentos deixam de conceder acesso; atividades retornam `404`.
- [v] Aprovado

#### API-AGE-16 · Excluir agenda compartilhada/inativa
- **Esperado:** `403` para não dono; `422` para inativa do dono.
- [v] Aprovado

#### API-AGE-17 · Excluir agenda inexistente
- **Esperado:** `404`.
- [v] Aprovado

### 6.3 Compartilhamentos

#### API-COM-01 · Compartilhar agenda
- **Requisição:** `POST /agendas/{id}/compartilhamentos` com `{"email":"bruno...@example.com"}`.
- **Esperado:** `200`; `AgendaCompartilhamentoDto` com `ativo=true`.
- [v] Aprovado

#### API-COM-02 · Compartilhamento idempotente
- **Passos:** repita o mesmo email.
- **Esperado:** `200`; mesmo `id` ou registro único; lista sem duplicatas.
- [v] Aprovado

#### API-COM-03 · Compartilhar com si mesmo
- **Esperado:** `422`; mensagem específica.
- [v] Aprovado

#### API-COM-04 · Compartilhar com email inexistente
- **Esperado:** `404`.
- [v] Aprovado

#### API-COM-05 · Validação do compartilhamento
- **Casos:** email vazio; email inválido; email > 256.
- **Esperado:** `400`.
- [v] Aprovado

#### API-COM-06 · Compartilhar agenda de outro usuário
- **Requisição:** como B tentando compartilhar A1.
- **Esperado:** `403`.
- [v] Aprovado

#### API-COM-07 · Compartilhar agenda inativa
- **Esperado:** `422`.
- [v] Aprovado

#### API-COM-08 · Listar compartilhamentos
- **Requisição:** como dono.
- **Esperado:** `200`; lista com email e `ativo`; inclui revogados.
- [v] Aprovado

#### API-COM-09 · Listar compartilhamentos sem permissão
- **Requisição:** como convidado ou terceiro.
- **Esperado:** `403`.
- [v] Aprovado

#### API-COM-10 · Revogar compartilhamento
- **Requisição:** `DELETE /agendas/{id}/compartilhamentos?email=...`
- **Esperado:** `204`; convidado perde acesso; lista mostra `ativo=false`.
- [v] Aprovado

#### API-COM-11 · Revogar compartilhamento inexistente
- **Esperado:** `404`.
- [v] Aprovado

#### API-COM-12 · Revogar por não dono
- **Esperado:** `403`.
- [v] Aprovado

#### API-COM-13 · Reativar compartilhamento revogado
- **Passos:** compartilhe novamente com o mesmo email.
- **Esperado:** `200`; `ativo=true`; acesso volta.
- [v] Aprovado

#### API-COM-14 · Convidado não escreve
- **Passos:** como B, tente `POST/PUT/PATCH/DELETE` em A1, atividades, recorrência e compartilhamentos.
- **Esperado:** `403` nas operações de escrita; leitura permitida.
- [v] Aprovado

### 6.4 Atividades

#### API-ATI-01 · Criar atividade
- **Requisição:** `POST /atividades` autenticado, corpo base.
- **Esperado:** `200`; status `Agendado`; `recorrente=false`; `ocorrencias=[]`.
- [v] Aprovado

#### API-ATI-02 · Criar atividade no passado
- **Requisição:** `dataInicio` anterior a agora.
- **Esperado:** `422`; mensagem “A data de início da atividade deve ser futura.”
- [v] Aprovado

#### API-ATI-03 · Validação de criação
- **Casos:** agenda ausente; título vazio; título > 150; descrição > 1000; início ausente; fim ausente; fim ≤ início; antecedência negativa; tipo de recorrência inválido; fim de recorrência sem tipo e vice-versa.
- **Esperado:** `400`; erros de validação; nada é criado.
- [v] Aprovado

#### API-ATI-04 · Criar em agenda inexistente
- **Esperado:** `404`.
- [v] Aprovado

#### API-ATI-05 · Criar em agenda de outro usuário
- **Esperado:** `403`.
- [v] Aprovado

#### API-ATI-06 · Criar em agenda inativa
- **Esperado:** `422`; mensagem de agenda inativa.
- [v] Aprovado

#### API-ATI-07 · Duração abaixo do mínimo
- **Pré:** agenda com mínimo 60 min; atividade de 30 min.
- **Esperado:** `400`; detalhe sobre duração fora dos limites.
- [v] Aprovado

#### API-ATI-08 · Duração acima do máximo
- **Esperado:** `400`; detalhe sobre duração fora dos limites.
- [v] Aprovado

#### API-ATI-09 · Conflito com atividade sem permissão de conflito
- **Pré:** A1-1 existente; novo `permiteConflito=false` no mesmo intervalo.
- **Esperado:** `422`; mensagem “Já existe atividade em conflito...”; nada é criado.
- [v] Aprovado

#### API-ATI-10 · Conflito permitido
- **Passos:** novo `permiteConflito=true` no mesmo intervalo.
- **Esperado:** `200`; atividade sobreposta criada.
- [v] Aprovado

#### API-ATI-11 · Atividade existente permite conflito
- **Pré:** atividade existente com `permiteConflito=true`; nova com `false` sobreposta.
- **Esperado:** `200`; a existente não bloqueia.
- [v] Aprovado

#### API-ATI-12 · Adjacência
- **Passos:** nova atividade começa exatamente no fim de outra.
- **Esperado:** `200`; sem conflito.
- [v] Aprovado

#### API-ATI-13 · Listar atividades
- **Requisição:** `GET /atividades?agendaId=...`
- **Esperado:** `200`; `PagedResult`; somente atividades não excluídas da agenda.
- [v] Aprovado

#### API-ATI-14 · Filtros de atividades
- **Requisições:** `?status=1`, `?titulo=consulta`, período completo.
- **Esperado:** filtros combinam corretamente; período considera ocorrências de séries.
- [v] Aprovado

#### API-ATI-15 · Período incompleto ou invertido
- **Requisições:** só `dataInicio`; só `dataFim`; `dataFim < dataInicio`.
- **Esperado:** `400`.
- [v] Aprovado

#### API-ATI-16 · Listar atividades de agenda sem acesso
- **Esperado:** `404`.
- [v] Aprovado

#### API-ATI-17 · Obter atividade
- **Requisição:** `GET /atividades/{id}` como dono ou convidado.
- **Esperado:** `200`; atividade; para série, aceita período.
- [v] Aprovado

#### API-ATI-18 · Obter atividade sem acesso
- **Esperado:** `404`.
- [v] Aprovado

#### API-ATI-19 · Atualizar atividade
- **Requisição:** `PUT /atividades/{id}` com dados válidos.
- **Esperado:** `200`; dados atualizados; `atualizadoEm` preenchido.
- [v] Aprovado

#### API-ATI-20 · Atualizar atividade compartilhada/inativa
- **Esperado:** `403` para convidado; `422` para agenda inativa.
- [v] Aprovado

#### API-ATI-21 · Atualizar com conflito/feriado/duração inválida
- **Esperado:** `422` para conflito e feriado; `400` para duração fora dos limites.
- [v] Aprovado

#### API-ATI-22 · Atualizar série inteira remove ajustes individuais
- **Pré:** série com ocorrência editada/excluída.
- **Passos:** `PUT /atividades/{id}` alterando a série.
- **Esperado:** `200`; ajustes individuais são limpos; ocorrências seguem a série.
- [v] Aprovado

#### API-ATI-23 · Excluir atividade
- **Requisição:** `DELETE /atividades/{id}` como dono.
- **Esperado:** `204`; `GET` retorna `404`; some da listagem; recorrência também fica inativa/excluída.
- [v] Aprovado

#### API-ATI-24 · Excluir atividade compartilhada/inativa
- **Esperado:** `403` para convidado; `422` para agenda inativa.
- [v] Aprovado

#### API-ATI-25 · Excluir atividade inexistente
- **Esperado:** `404`.
- [v] Aprovado

### 6.5 Status da atividade

#### API-STA-01 · Confirmar agendada
- **Requisição:** `PATCH /atividades/{id}/confirmacao`.
- **Esperado:** `200`; status `Confirmado`.
- [v] Aprovado

#### API-STA-02 · Concluir confirmada
- **Requisição:** `PATCH /atividades/{id}/conclusao`.
- **Esperado:** `200`; status `Concluido`.
- [v] Aprovado

#### API-STA-03 · Cancelar agendada
- **Requisição:** `PATCH /atividades/{id}/cancelamento`.
- **Esperado:** `200`; status `Cancelado`.
- [v] Aprovado

#### API-STA-04 · Cancelar confirmada
- **Esperado:** `200`; status `Cancelado`.
- [v] Aprovado

#### API-STA-05 · Confirmar já confirmada
- **Esperado:** `422`; mensagem “Somente atividades agendadas podem ser confirmadas.”
- [v] Aprovado

#### API-STA-06 · Concluir agendada/cancelada
- **Esperado:** `422`; mensagem “Somente atividades confirmadas podem ser concluídas.”
- [v] Aprovado

#### API-STA-07 · Cancelar concluída
- **Esperado:** `422`; mensagem “Somente atividades agendadas ou confirmadas podem ser canceladas.”
- [v] Aprovado

#### API-STA-08 · Status por convidado/agenda inativa/inexistente
- **Esperado:** `403`, `422` e `404`, respectivamente.
- [v] Aprovado

### 6.6 Recorrência e ocorrências

#### API-REC-01 · Obter recorrência
- **Requisição:** `GET /atividades/{atividadeId}/recorrencia` como dono.
- **Esperado:** `200`; `tipoRecorrencia`, `dataFim`, `ativo`.
- [v] Aprovado

#### API-REC-02 · Obter recorrência sem permissão
- **Esperado:** convidado/terceiro recebe `403`; inexistente `404`.
- [v] Aprovado

#### API-REC-03 · Criar recorrência avulsa
- **Pré:** atividade sem recorrência.
- **Requisição:** `POST /atividades/{atividadeId}/recorrencia`.
- **Esperado:** `200`; recorrência ativa.
- [v] Aprovado

#### API-REC-04 · Criar recorrência duplicada
- **Pré:** recorrência já ativa.
- **Esperado:** `422`; mensagem “Atividade já possui recorrência ativa.”
- [v] Aprovado

#### API-REC-05 · Reativar recorrência encerrada
- **Pré:** recorrência inativa.
- **Esperado:** `200`; mesma recorrência é reativada.
- [v] Aprovado

#### API-REC-06 · Criar recorrência para atividade de outro usuário
- **Esperado:** `403`.
- [v] Aprovado

#### API-REC-07 · Criar recorrência em agenda inativa
- **Esperado:** `422`.
- [v] Aprovado

#### API-REC-08 · Validar criação de recorrência
- **Casos:** tipo inválido; `dataFim` ausente.
- **Esperado:** `400`.
- [v] Aprovado

#### API-REC-09 · Recorrência com data final anterior ao início
- **Requisição:** `dataFim` anterior a `dataInicio` da atividade.
- **Esperado:** recusar com `400`/`422`; não criar série sem ocorrências.
- [v] Aprovado

#### API-REC-10 · Recorrência ignora feriados
- **Pré:** agenda com `permiteFeriados=false`; série diária atravessando feriado.
- **Esperado:** `200`; ocorrências do feriado ficam marcadas como removidas e não aparecem na listagem.
- [v] Aprovado

#### API-REC-11 · Atualizar recorrência
- **Requisição:** `PUT /atividades/{atividadeId}/recorrencia`.
- **Esperado:** `200`; nova frequência/data final; recorrência ativa.
- [v] Aprovado

#### API-REC-12 · Atualizar recorrência com conflito
- **Esperado:** `422`; nada é alterado.
- [v] Aprovado

#### API-REC-13 · Encerrar recorrência
- **Requisição:** `DELETE /atividades/{atividadeId}/recorrencia`.
- **Esperado:** `204`; `GET` retorna `ativo=false`; ocorrências futuras não aparecem.
- [v] Aprovado

#### API-REC-14 · Encerrar recorrência inexistente
- **Esperado:** `404`.
- [v] Aprovado

#### API-REC-15 · Atualizar ocorrência
- **Preparação:** série ativa; capture `dataInicioOriginal` de uma ocorrência.
- **Requisição:** `PUT /atividades/{id}/ocorrencias` com `dataInicioOriginal` exato.
- **Esperado:** `200`; `OcorrenciaDto` com novos dados; listagem no período reflete o ajuste.
- [v] Aprovado

#### API-REC-16 · Atualizar ocorrência com data original inexistente
- **Esperado:** `404`; mensagem de ocorrência não encontrada.
- [v] Aprovado

#### API-REC-17 · Atualizar ocorrência não recorrente
- **Esperado:** `404`; a atividade não possui série ativa.
- [v] Aprovado

#### API-REC-18 · Atualizar ocorrência para feriado
- **Pré:** agenda bloqueia feriados.
- **Esperado:** `422`; ajuste não é salvo.
- [v] Aprovado

#### API-REC-19 · Atualizar ocorrência com conflito
- **Preparação:** ajuste uma ocorrência para sobrepor outra atividade sem permissão de conflito.
- **Esperado:** `422`.
- [v] Aprovado

#### API-REC-20 · Excluir ocorrência
- **Requisição:** `DELETE /atividades/{id}/ocorrencias?dataInicioOriginal=...`
- **Esperado:** `204`; ocorrência some da listagem; série continua.
- [v] Aprovado

#### API-REC-21 · Excluir ocorrência inexistente/não recorrente
- **Esperado:** `404`.
- [v] Aprovado

#### API-REC-22 · Restaurar ocorrência removida via atualização
- **Passos:** remova a ocorrência; depois `PUT` na mesma `dataInicioOriginal`.
- **Esperado:** `200`; ocorrência volta a aparecer com os dados ajustados.
- [v] Aprovado

#### API-REC-23 · Ocorrência por usuário sem permissão
- **Esperado:** convidado/terceiro recebe `403`/`404`.
- [v] Aprovado

### 6.7 Feriados

#### API-FER-01 · Listar feriados em período válido
- **Requisição:** `GET /feriados?dataInicio=2026-12-01&dataFim=2026-12-31`.
- **Esperado:** `200`; lista de `{data,nome}`; datas dentro do período.
- [v] Aprovado

#### API-FER-02 · Período exatamente 31 dias
- **Requisição:** intervalo com diferença de 30 dias.
- **Esperado:** `200`.
- [v] Aprovado

#### API-FER-03 · Período maior que 31 dias
- **Requisição:** diferença de 31 dias ou mais.
- **Esperado:** `400` em texto puro: “Informe um período válido de até 31 dias.”
- [v] Aprovado

#### API-FER-04 · Período invertido
- **Requisição:** `dataFim < dataInicio`.
- **Esperado:** `400` em texto puro.
- [v] Aprovado

#### API-FER-05 · Datas ausentes
- **Requisição:** sem `dataInicio`/`dataFim`.
- **Esperado:** `400`; falha de model binding do ASP.NET Core (não é a mensagem do controller).
- [v] Aprovado

#### API-FER-06 · Sem token
- **Esperado:** `401`.
- [v] Aprovado

#### API-FER-07 · Falha do serviço externo
- **Passos:** em ambiente de teste, configure token inválido (e limpe/reinicie para evitar cache).
- **Esperado:** `503` ao consultar; criação de atividade sem permissão de feriados também retorna `503`.
- [v] Aprovado

#### API-FER-08 · Resposta inválida do serviço externo
- **Passos:** simule resposta não JSON/estrutura inválida em ambiente controlado.
- **Esperado:** `502`; log de aviso com ano e status.
- [v] Aprovado

### 6.8 Notificações push

#### API-NOT-01 · Configuração habilitada
- **Requisição:** `GET /notificacoes/configuracao` autenticado.
- **Esperado:** `200`; `habilitado=true`; `chavePublica` preenchida.
- [v] Aprovado

#### API-NOT-02 · Configuração desabilitada
- **Passos:** remova as chaves VAPID e reinicie.
- **Esperado:** `200`; `habilitado=false`; `chavePublica=null`; registro retorna `503`.
- [v] Aprovado

#### API-NOT-03 · Registrar assinatura real
- **Requisição:** `POST /notificacoes/assinaturas` com a assinatura obtida pelo navegador.
- **Esperado:** `204`; assinatura persistida para o usuário.
- [v] Aprovado

#### API-NOT-04 · Registrar assinatura com endpoint HTTP
- **Esperado:** `400`; mensagem “O endpoint da assinatura deve usar HTTPS.”
- [v] Aprovado

#### API-NOT-05 · Registrar assinatura com domínio não permitido
- **Requisição:** endpoint HTTPS de domínio arbitrário.
- **Esperado:** `400`; mesma mensagem de endpoint.
- [v] Aprovado

#### API-NOT-06 · Chaves ausentes
- **Requisição:** endpoint válido, mas `chavePublica`/`chaveAutenticacao` vazias.
- **Esperado:** `400`; mensagem de chaves obrigatórias.
- [v] Aprovado

#### API-NOT-07 · Registro repetido
- **Passos:** registre a mesma assinatura duas vezes.
- **Esperado:** `204` nas duas; sem duplicação; assinatura atualizada.
- [v] Aprovado

#### API-NOT-08 · Remover assinatura
- **Requisição:** `DELETE /notificacoes/assinaturas` com o endpoint.
- **Esperado:** `204`; assinatura removida; registro inexistente também retorna `204`.
- [v] Aprovado

#### API-NOT-09 · Remover assinatura de outro usuário
- **Passos:** B tenta remover o endpoint de A.
- **Esperado:** `204`, mas a assinatura de A permanece.
- [v] Aprovado

#### API-NOT-10 · Envio de lembrete ao dono
- **Preparação:** A com assinatura ativa; atividade futura em ~3 minutos, lembrete de 3 minutos.
- **Passos:** aguarde até 30 segundos (intervalo padrão de 15 s).
- **Esperado:** notificação “Lembrete de atividade”; corpo com o título e horário; clique abre `/dashboard`; nenhuma duplicata no ciclo seguinte.
- [v] Aprovado

#### API-NOT-11 · Lembrete para compartilhados
- **Preparação:** A1 com `notificarCompartilhados=true`; B com assinatura ativa; atividade futura com lembrete.
- **Esperado:** A e B recebem; se `notificarCompartilhados=false`, somente A recebe.
- [v] Aprovado

#### API-NOT-12 · Atividade cancelada/concluída não notifica
- **Passos:** agende lembrete e cancele/conclua antes do disparo.
- **Esperado:** nenhuma notificação é enviada.
- [v] Aprovado

#### API-NOT-13 · Ocorrência removida não notifica
- **Passos:** remova a ocorrência antes do disparo.
- **Esperado:** nenhuma notificação daquela ocorrência.
- [v] Aprovado

#### API-NOT-14 · Ajuste individual no lembrete
- **Passos:** edite a ocorrência com novo título/antecedência/horário.
- **Esperado:** notificação usa os dados da ocorrência.
- [v] Aprovado

#### API-NOT-15 · Assinatura expirada é removida
- **Passos:** em ambiente de teste, registre endpoint permitido com chaves inválidas que provoquem 404/410.
- **Esperado:** assinatura é removida; log registra assinaturas expiradas; envio continua para as demais.
- [v] Aprovado

### 6.9 Segurança, autorização e logs

#### API-SEG-01 · IDOR de leitura
- **Passos:** como C, informe IDs de A1/atividades de A em `GET`.
- **Esperado:** `404`; não vaza dados.
- [v] Aprovado

#### API-SEG-02 · IDOR de escrita
- **Passos:** como C, tente `PUT/PATCH/DELETE` nos recursos de A.
- **Esperado:** `403`; nada é alterado.
- [v] Aprovado

#### API-SEG-03 · Feriado sem token
- **Esperado:** `401`.
- [v] Aprovado

#### API-SEG-04 · Push sem token
- **Requisições:** `GET /notificacoes/configuracao`, `POST/DELETE /notificacoes/assinaturas`.
- **Esperado:** `401`.
- [v] Aprovado

#### API-SEG-05 · SQL injection em filtros
- **Passos:** use `titulo=' OR 1=1 --` em agendas/atividades.
- **Esperado:** consulta tratada como texto; sem erro 500; sem vazamento.
- [v] Aprovado

#### API-SEG-06 · XSS armazenado
- **Passos:** crie título/descrição com HTML/script e visualize na web.
- **Esperado:** conteúdo escapado; script não executa.
- [v] Aprovado

#### API-SEG-07 · Trace id e erro interno
- **Passos:** provoque erro inesperado em ambiente controlado.
- **Esperado:** resposta `500` com `traceId`; log de erro contém método, rota, usuário e trace id.
- [v] Aprovado

#### API-SEG-08 · Log de acesso negado
- **Passos:** provoque um `403`.
- **Esperado:** log warning com usuário e escopo da requisição; corpo não expõe detalhes internos.
- [v] Aprovado

#### API-SEG-09 · Escopo de log por requisição
- **Passos:** observe logs de uma requisição autenticada.
- **Esperado:** logs incluem `TraceId`, `RequestMethod` e `RequestPath`; senha/token não aparecem.
- [v] Aprovado

#### API-SEG-10 · Redirecionamento HTTPS
- **Passos:** acesse via HTTP local com perfil `http`.
- **Esperado:** desenvolvimento continua utilizável; em produção, redirecionamento/infra HTTPS configurado.
- [v] Aprovado

### 6.10 Expurgo e retenção

> Executar apenas em banco de teste. O expurgo é um `BackgroundService`, não um endpoint.

#### CT-EXP-01 · Expurgo não executa ao iniciar por padrão
- **Passos:** suba a API com `Expurgo:ExecutarAoIniciar=false`.
- **Esperado:** nenhum dado é removido no startup; o serviço permanece agendado e o primeiro expurgo ocorre após `Expurgo:IntervaloHoras`.
- [v] Aprovado

#### CT-EXP-02 · Expurgo de usuário excluído
- **Preparação:** exclua A; em ambiente de teste, configure `Expurgo__RetencaoDias=0` e `Expurgo__ExecutarAoIniciar=true`, reinicie.
- **Esperado:** log “Expurgo concluído...” com contagens de usuário/credencial/agendas/atividades/recorrências/compartilhamentos; registros de A e dados vinculados removidos fisicamente.
- [v] Aprovado

#### CT-EXP-03 · Expurgo de agenda/atividade excluída
- **Preparação:** exclua uma agenda/atividade; force `ExcluidoEm` para data antiga no banco de teste; execute expurgo.
- **Esperado:** agendas, atividades, recorrências e compartilhamentos vencidos são removidos em lote; ocorrências vinculadas são removidas por cascata.
- [v] Aprovado

#### CT-EXP-04 · Retenção respeitada
- **Preparação:** mantenha um registro excluído recentemente e outro antigo.
- **Esperado:** somente o antigo é expurgado; o recente permanece.
- [v] Aprovado

#### CT-EXP-05 · Tamanho de lote
- **Preparação:** crie mais registros vencidos que `TamanhoLote`.
- **Esperado:** expurgo processa em lotes até esgotar; contagens e duração são registradas.
- [v] Aprovado

#### CT-EXP-06 · Falha no expurgo
- **Passos:** provoque falha de banco em ambiente controlado.
- **Esperado:** log “Falha ao executar o expurgo de dados.”; serviço não derruba a API; próxima execução tenta novamente.
- [v] Aprovado

---

## 7. Matriz de cobertura de endpoints

| Método | Endpoint | Casos principais |
|---|---|---|
| POST | `/usuarios` | API-AUT-01 a 04, UI-AUT-08 a 10 |
| POST | `/autenticacao/login` | API-AUT-05 a 08, UI-AUT-04 a 06 |
| GET | `/usuarios/perfil` | API-AUT-12, API-AUT-21 |
| PUT | `/usuarios/perfil` | API-AUT-13 a 15, UI-USU-02 a 04 |
| PATCH | `/usuarios/ativacao` | API-AUT-19, API-AUT-20 |
| DELETE | `/usuarios/perfil` | API-AUT-21 a 23 |
| PUT | `/usuarios/senha` | API-AUT-16 a 18, UI-USU-05 a 08 |
| POST | `/agendas` | API-AGE-01 a 03, UI-AGE-02 a 04 |
| GET | `/agendas` | API-AGE-04 a 06, UI-AGE-01 |
| GET | `/agendas/{id}` | API-AGE-07 a 09 |
| PUT | `/agendas/{id}` | API-AGE-10 a 12, UI-AGE-05 |
| PATCH | `/agendas/{id}/ativacao` | API-AGE-13, API-AGE-14, UI-AGE-06 |
| DELETE | `/agendas/{id}` | API-AGE-15 a 17, UI-AGE-08, UI-AGE-09 |
| POST | `/agendas/{id}/compartilhamentos` | API-COM-01 a 07, API-COM-13, UI-COM-01 a 04 |
| GET | `/agendas/{id}/compartilhamentos` | API-COM-08, API-COM-09, UI-COM-01 |
| DELETE | `/agendas/{id}/compartilhamentos` | API-COM-10 a 12, UI-COM-05, UI-COM-06 |
| POST | `/atividades` | API-ATI-01 a 12, UI-ATI-01 a 09 |
| GET | `/atividades` | API-ATI-13 a 16 |
| GET | `/atividades/{id}` | API-ATI-17, API-ATI-18 |
| PUT | `/atividades/{id}` | API-ATI-19 a 22, UI-ATI-10 |
| PUT | `/atividades/{id}/ocorrencias` | API-REC-15 a 19, UI-REC-04 |
| DELETE | `/atividades/{id}` | API-ATI-23 a 25, UI-ATI-11, UI-REC-06 |
| DELETE | `/atividades/{id}/ocorrencias` | API-REC-20 a 23, UI-REC-05 |
| PATCH | `/atividades/{id}/confirmacao` | API-STA-01, API-STA-05, UI-ATI-13 |
| PATCH | `/atividades/{id}/conclusao` | API-STA-02, API-STA-06, UI-ATI-14 |
| PATCH | `/atividades/{id}/cancelamento` | API-STA-03, API-STA-04, API-STA-07, UI-ATI-15 |
| GET | `/atividades/{atividadeId}/recorrencia` | API-REC-01, API-REC-02 |
| POST | `/atividades/{atividadeId}/recorrencia` | API-REC-03 a 10, UI-REC-11 |
| PUT | `/atividades/{atividadeId}/recorrencia` | API-REC-11, API-REC-12, UI-REC-07 |
| DELETE | `/atividades/{atividadeId}/recorrencia` | API-REC-13, API-REC-14, UI-REC-08 |
| GET | `/feriados` | API-FER-01 a 08, UI-ATI-18 a 20, UI-GER-03 |
| GET | `/notificacoes/configuracao` | API-NOT-01, API-NOT-02, UI-USU-09 a 13 |
| POST | `/notificacoes/assinaturas` | API-NOT-03 a 07, UI-USU-09 |
| DELETE | `/notificacoes/assinaturas` | API-NOT-08, API-NOT-09, UI-USU-10 |
| Background | Envio push | API-NOT-10 a 15 |
| Background | Expurgo | CT-EXP-01 a 06 |

---

## 8. Encerramento

### 8.1 Critérios de aceite

- [ ] Todos os casos aplicáveis executados.
- [ ] Nenhum caso **Reprovado** sem análise de impacto.
- [ ] Casos **Bloqueados** justificados (por exemplo, serviço externo indisponível).
- [ ] Evidências anexadas aos defeitos.
- [ ] Regressão dos fluxos principais (cadastro, login, agenda, atividade, recorrência, compartilhamento) aprovada.
- [ ] Logs sem senha, token ou dados sensíveis.
- [ ] Limpeza dos dados de teste realizada.

### 8.2 Modelo de registro de defeito

```text
ID do caso:
Título:
Ambiente:
Usuário:
Data/hora:
Passos:
Resultado atual:
Resultado esperado:
Status HTTP / traceId:
Evidência:
Severidade sugerida:
```

### 8.3 Limpeza final

- [ ] Remover usuários/agendas/atividades criados para o teste.
- [ ] Remover assinaturas push dos navegadores utilizados.
- [ ] Revogar compartilhamentos de teste.
- [ ] Restaurar configurações de teste (`appsettings`, VAPID, expurgo) usadas temporariamente.
- [ ] Se aplicável, recriar o banco de teste com `dotnet ef database drop -f` e `dotnet ef database update`.
