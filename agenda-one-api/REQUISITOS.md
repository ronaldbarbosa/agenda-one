# Requisitos

## 1. Requisitos

**Escopo:** desenvolver uma agenda para ajudar no gerenciamento de atividades.

### Requisitos funcionais

| ID | Requisito |
| --- | --- |
| RF01 | Cadastrar atividade |
| RF02 | Listar atividades, com filtro e paginação |
| RF03 | Consultar atividade por id |
| RF04 | Atualizar atividade |
| RF05 | Remover atividade |
| RF06 | Notificar usuário sobre a atividade via push |
| RF07 | Cadastrar usuário |
| RF08 | Autenticar usuário (login) |
| RF09 | Recuperar/redefinir senha (fora de escopo) |
| RF10 | Criar agenda |
| RF11 | Listar agendas, com filtro e paginação |
| RF12 | Consultar agenda por id |
| RF13 | Atualizar agenda |
| RF14 | Remover agenda |
| RF15 | Compartilhar agenda (conceder acesso somente leitura) |
| RF16 | Revogar compartilhamento de agenda |
| RF17 | Gerenciar recorrência de atividade (criar/editar/encerrar) |

### Requisitos não funcionais

| ID | Requisito |
| --- | --- |
| RNF01 | Validação de dados de entrada |
| RNF02 | Respostas padronizadas |
| RNF03 | Autenticação/autorização |
| RNF04 | Logs da aplicação |
| RNF05 | Expurgo de dados |

## 2. Entidades

### Usuario

- `Id`
- `Nome`
- `Email`
- `Senha`
- `Ativo`
- `FoiExcluido`
- `CriadoEm`
- `AtualizadoEm`
- `ExcluidoEm`

### Atividade

- `Id`
- `AgendaId`
- `Titulo`
- `Descricao`
- `DataInicio`
- `DataFim`
- `Status`
  - Agendado
  - Confirmado
  - Cancelado
  - Concluido
- `PermiteConflito`
- `AntecedenciaNotificacaoMinutos`
- `FoiExcluido`
- `CriadoEm`
- `AtualizadoEm`
- `ExcluidoEm`

### RecorrenciaAtividade

- `Id`
- `AtividadeId`
- `TipoRecorrencia`
  - Diaria
  - Semanal
  - Quinzenal
  - Mensal
- `DataFim`
- `Ativo`
- `FoiExcluido`
- `CriadoEm`
- `AtualizadoEm`
- `ExcluidoEm`

### Agenda

- `Id`
- `UsuarioId`
- `Titulo`
- `Descricao`
- `PermiteFeriados`
- `DuracaoMinimaAtividade`
- `DuracaoMaximaAtividade`
- `Ativo`
- `FoiExcluido`
- `CriadoEm`
- `AtualizadoEm`
- `ExcluidoEm`

### AgendaCompartilhamento

- `Id`
- `AgendaId`
- `UsuarioId`
- `Ativo`
- `FoiExcluido`
- `CriadoEm`
- `AtualizadoEm`
- `ExcluidoEm`

## 3. Regras de negócio

### Gerais

- Registro com `Ativo = false` é somente leitura: continua visível nas consultas,
  não permite edição nem novas operações de escrita, e pode ser reativado pelo
  usuário.
- Registro com `FoiExcluido = true` não aparece mais para o usuário e entra na
  fila de expurgo (remoção física após o tempo definido).
- A exclusão é sempre lógica (`FoiExcluido = true`) para manter o histórico; o
  expurgo físico ocorre depois, conforme o tempo definido.
- Definir limites de caracteres para os campos.

### Usuário

- No cadastro, nome, email e senha são obrigatórios.
- O email deve estar em formato válido.
- O email deve ser único: não permitir dois usuários com o mesmo email.
- A senha deve obedecer a critérios de segurança e ser armazenada de forma segura
  (hash).
- As operações exigem usuário autenticado, exceto cadastro, login e recuperação
  de senha.

### Agenda

- Título obrigatório, descrição opcional.
- A agenda pertence a um usuário (dono, `UsuarioId`) e somente o dono pode
  editá-la ou removê-la.
- Duração mínima e máxima são opcionais por agenda e aplicadas somente quando
  configuradas; sem limites, atividades podem ter qualquer duração válida.
- Ao remover (logicamente) uma agenda, suas atividades são removidas logicamente
  em cascata.
- Agenda com `Ativo = false` é somente leitura e pode ser reativada; enquanto
  inativa, não permite cadastrar nem editar atividades.

### Compartilhamento

- Compartilhar agenda cria um vínculo em `AgendaCompartilhamento`
  (`Ativo = true`) entre a agenda e o usuário convidado.
- O vínculo só pode ser criado ou revogado pelo dono da agenda.
- Usuário com vínculo ativo tem acesso somente leitura à agenda e às suas
  atividades (não edita, não remove e não compartilha).
- Revogar compartilhamento significa definir `Ativo = false` no vínculo.

### Atividade

- Título obrigatório, descrição opcional.
- Data/hora de início obrigatória; a exigência de ser posterior à data atual vale
  apenas no cadastro (permitindo editar atividades que já iniciaram ou passaram).
- Data/hora de fim deve ser maior que o início (duração positiva).
- A duração da atividade deve respeitar a duração mínima e máxima configuradas na
  agenda.
- Atividade pertence a uma agenda e só pode ser criada em agenda ativa e não
  excluída.
- O status segue o fluxo linear Agendado → Confirmado → Concluído; Cancelado pode
  ser aplicado a partir de Agendado ou Confirmado; Concluído e Cancelado são
  estados finais.

### Conflito

- Por padrão, não permitir duas ou mais atividades com sobreposição de horário na
  mesma agenda.
- Se a atividade tiver `PermiteConflito = true`, é permitida a coexistência de
  duas ou mais atividades no mesmo intervalo de tempo.
- Atividades com `FoiExcluido = true` são ignoradas na checagem de conflito.
- A checagem de conflito considera cada ocorrência gerada pelas atividades
  recorrentes.

### Recorrência

- Se a atividade se repete, definir `TipoRecorrencia` (diária, semanal, quinzenal
  ou mensal) e `DataFim` da recorrência.
- As ocorrências são geradas virtualmente na consulta (não são gravadas como
  novas atividades) até a `DataFim`.
- Em agendas com `PermiteFeriados = false`, ocorrências recorrentes que coincidam
  com feriados nacionais são ignoradas; as datas seguintes mantêm a cadência
  original, sem deslocamento.
- A data inicial da recorrência segue a mesma regra e pode ser ignorada se cair
  em feriado nacional.
- Encerrar a recorrência: definir `Ativo = false` (para de gerar ocorrências) ou
  atingir a `DataFim`.
- Remover a atividade remove logicamente a sua recorrência em cascata.

### Feriados

- Os feriados nacionais são obtidos da API externa Invertexto.
- Feriados estaduais não são considerados nesta versão.
- Se a agenda tiver `PermiteFeriados = false`, atividades únicas não podem
  ocorrer em feriados; ocorrências de séries recorrentes que coincidam com
  feriados nacionais são omitidas sem deslocar a série.
- Se `PermiteFeriados = true`, permitir atividades em feriados.

### Notificação

- Enviar notificação push como lembrete antes do início da atividade.
- A antecedência do lembrete é configurável por atividade
  (`AntecedenciaNotificacaoMinutos`).
- A pessoa dona da agenda recebe os lembretes; usuários compartilhados só recebem
  quando `NotificarCompartilhados` estiver habilitado na agenda (desligado por
  padrão).
- Cada usuário ativa ou desativa notificações para cada navegador/dispositivo na
  área Minha conta.

## 4. Recursos incorporados posteriormente

Os recursos abaixo foram implementados depois da versão inicial deste documento e
passam a fazer parte do escopo efetivo da API. A numeração original de RF01–RF17
e RNF01–RNF05 foi mantida.

| Área | Recurso incorporado |
| --- | --- |
| Autenticação | Renovação do token de acesso por refresh token |
| Conta do usuário | Consulta e atualização do perfil |
| Conta do usuário | Ativação e inativação da conta |
| Conta do usuário | Exclusão lógica da conta |
| Conta do usuário | Alteração de senha |
| Agendas | Reativação de agenda inativa |
| Agendas | Listagem dos compartilhamentos de uma agenda |
| Atividades | Consulta, edição e exclusão de ocorrências individuais de séries |
| Atividades | Exceções por ocorrência com título, descrição, permissão de conflito e antecedência de notificação próprios |
| Recorrências | Consulta da recorrência vinculada à atividade |
| Feriados | Consulta de feriados nacionais por período, com cache das respostas |
| Notificações push | Configuração VAPID e registro/revogação de assinaturas por navegador |
| Notificações push | Envio em segundo plano, deduplicação de entregas, remoção de assinaturas expiradas e retenção do histórico |
| Documentação | OpenAPI e Swagger UI com suporte a autenticação Bearer |
