# Recursos e tecnologias — AgendaOne.Api

## Visão geral

- API REST em ASP.NET Core sobre .NET 10.
- Casos de uso organizados em commands e queries com MediatR.
- Validação de entrada centralizada com FluentValidation.
- Persistência em PostgreSQL com Entity Framework Core e migrations.
- Autenticação com ASP.NET Core Identity e JWT Bearer.
- Rotinas em segundo plano para expurgo de dados e notificações push.

## Principais recursos

### Autenticação e usuários

- Cadastro de usuário, login e renovação de token.
- Access token de curta duração e refresh token com validade própria.
- Tokens de renovação não podem ser usados como token de acesso.
- Rotas protegidas com `[Authorize]` e acesso ao usuário autenticado por
  `IUsuarioAtual`.
- Respostas padronizadas para 401 e 403.
- Perfil do usuário, ativação/inativação, exclusão lógica e troca de senha.

### Agendas e compartilhamento

- CRUD de agendas com exclusão lógica e reativação.
- Compartilhamento somente leitura com concessão e revogação de acesso.
- Restrição de escrita ao dono da agenda.
- Consulta permitida ao dono e a usuários com compartilhamento ativo.

### Atividades, ocorrências e recorrências

- CRUD de atividades com validação de duração, conflito e feriados.
- Fluxo de status com confirmação, conclusão e cancelamento.
- Recorrências diária, semanal, quinzenal e mensal.
- Ocorrências geradas virtualmente, com exceções individuais para alteração,
  remoção e antecedência de notificação.
- Edição e exclusão de ocorrências específicas de uma série.

### Feriados nacionais

- Consulta de feriados nacionais por período.
- Integração com a API Invertexto e cache em memória.
- Uso dos feriados na validação e na expansão de atividades, conforme a
  configuração da agenda.
- Tratamento de indisponibilidade e de respostas inválidas do serviço externo.

### Notificações push

- Assinaturas por navegador usando Web Push com chaves VAPID.
- Registro e revogação de assinaturas pelo usuário autenticado.
- Envio em segundo plano com aplicação das exceções e da antecedência de cada
  ocorrência.
- Deduplicação de entregas e remoção automática de assinaturas expiradas.
- Histórico de entregas com retenção limitada.
- Processamento protegido por bloqueio transacional no PostgreSQL, evitando
  envios duplicados quando há mais de uma instância da API.

### Expurgo de dados

- Remoção física periódica de registros logicamente excluídos.
- Execução em lotes para reduzir impacto no banco.
- Remoção em cascata dos dados dependentes.
- Parâmetros de retenção, intervalo, tamanho do lote e execução na inicialização
  definidos por configuração.
- Registro em log dos totais removidos e da duração de cada execução.

### Logs e tratamento de erros

- Escopo de log por requisição com `TraceId`, método e caminho, sem registrar a
  query string.
- Avisos para requisições negadas e logs detalhados para falhas não tratadas.
- Middleware de exceções convertendo erros em respostas JSON padronizadas.
- Mapeamento consistente de validação, autenticação, autorização, recurso não
  encontrado, regra de negócio, indisponibilidade e erro interno.
- Rotinas em segundo plano registram resultado, duração e falhas.

### Documentação da API

- OpenAPI gerado automaticamente.
- Swagger UI com suporte a autenticação Bearer.
- Controllers documentam os principais códigos de resposta.

## Processos em segundo plano

| Serviço | Responsabilidade |
| --- | --- |
| `ExpurgoBackgroundService` | Remove periodicamente registros logicamente excluídos, respeitando retenção e lotes. |
| `NotificacoesPushBackgroundService` | Processa lembretes push, deduplica entregas e remove assinaturas expiradas. |

## Tecnologias

| Área | Tecnologia |
| --- | --- |
| Plataforma | .NET 10 e ASP.NET Core |
| Persistência | Entity Framework Core e PostgreSQL |
| Autenticação | ASP.NET Core Identity e JWT Bearer |
| Aplicação | MediatR e FluentValidation |
| Notificações | Web Push com VAPID |
| Integração externa | API Invertexto e IMemoryCache |
| Execução em background | BackgroundService e IHostedService |
| Documentação | OpenAPI e Swagger UI |
| Testes | xUnit, Testcontainers e PostgreSQL |
| Tempo | TimeProvider |
