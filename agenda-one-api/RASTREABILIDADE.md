# Rastreabilidade — Requisitos, Regras de Negócio, Implementação e Testes

Este material relaciona o que foi **definido** em `REQUISITOS.md` com o que está
**implementado** e **coberto por testes** no estado atual do repositório.

- Requisitos funcionais: `RF01`–`RF17` (RF09 fora de escopo)
- Requisitos não funcionais: `RNF01`–`RNF05`
- Regras de negócio: identificadas aqui como `RN-<ÁREA>-<N>`

## Sumário

- [Legenda de status](#legenda-de-status)
- [Como executar e filtrar os testes](#como-executar-e-filtrar-os-testes)
- [Visão geral do que existe hoje](#visão-geral-do-que-existe-hoje)
- [1. Requisitos funcionais](#1-requisitos-funcionais)
- [2. Requisitos não funcionais](#2-requisitos-não-funcionais)
- [3. Regras de negócio](#3-regras-de-negócio)
- [4. Endpoints e autorização](#4-endpoints-e-autorização)
- [5. Mapa de testes por arquivo](#5-mapa-de-testes-por-arquivo)
- [6. Lacunas prioritárias para completar o escopo](#6-lacunas-prioritárias-para-completar-o-escopo)

## Legenda de status

| Status | Significado |
| --- | --- |
| **Implementado** | Regra/requisito implementado nas camadas existentes e coberto por teste automatizado. |
| **Parcial** | Existe implementação de domínio/infraestrutura/aplicação ou validação, mas falta caso de uso, endpoint, integração ou teste automatizado de parte da regra. |
| **Pendente** | Definido nos requisitos, porém sem implementação. |
| **Fora de escopo** | Requisito removido do escopo do projeto por decisão explícita. |

> Importante: além de **domínio**, **persistência (EF Core + migration)** e
> **Identity**, o projeto já possui **camada de aplicação (CQRS com MediatR)**,
> **validadores (FluentValidation)**, **repositórios**, **Unit of Work**,
> **autenticação JWT**, **controllers**, **middleware de exceções** e **OpenAPI
> com suporte a Bearer**. Os casos de uso implementados cobrem cadastro, login,
> perfil, ativação/inativação, exclusão lógica e troca de senha de usuário, além
> do CRUD de agenda (listar, consultar, atualizar, excluir em cascata e reativar),
> compartilhamento (compartilhar/revogar), recorrência de atividade
> (criar/atualizar/encerrar) e CRUD de atividade com fluxo de status, validação de
> conflito e expansão virtual de ocorrências recorrentes.

## Como executar e filtrar os testes

```bash
# todos os testes unitários
dotnet test AgendaOne.UnitTests/AgendaOne.UnitTests.csproj

# testes de integração (PostgreSQL via Testcontainers)
dotnet test AgendaOne.IntegrationTests/AgendaOne.IntegrationTests.csproj

# filtrar por requisito funcional
dotnet test AgendaOne.UnitTests/AgendaOne.UnitTests.csproj --filter "RF=RF08"

# filtrar por regra de negócio
dotnet test AgendaOne.UnitTests/AgendaOne.UnitTests.csproj --filter "RegraNegocio=RN-USU-05"

# combinar filtros
dotnet test AgendaOne.UnitTests/AgendaOne.UnitTests.csproj --filter "RF=RF07|RF=RF08"
```

Os testes usam `Trait("RF", "...")`, `Trait("RNF", "...")` e
`Trait("RegraNegocio", "...")`, definidos em `AgendaOne.UnitTests` e
`AgendaOne.IntegrationTests`.

## Visão geral do que existe hoje

| Área | Implementação | Testes |
| --- | --- | --- |
| Entidades de domínio | `AgendaOne.Domain/Entities/*.cs` | `AgendaOne.UnitTests/Domain/Entities/*Tests.cs` |
| Base de entidades (exclusão lógica / ativação) | `AgendaOne.Domain/Common/EntidadeBase.cs`, `EntidadeAtiva.cs` | `AgendaOne.UnitTests/Domain/Common/*Tests.cs` |
| Autenticação (Identity) | `AgendaOne.Infrastructure/Identity/AutenticacaoService.cs`, `AppUser.cs` | `AgendaOne.UnitTests/Identity/AutenticacaoServiceTests.cs` |
| JWT (token e usuário atual) | `AgendaOne.Infrastructure/Identity/{JwtOptions,JwtTokenService}.cs`; `AgendaOne.Api/Autenticacao/{AutenticacaoExtensions,UsuarioAtual}.cs` | `AgendaOne.UnitTests/Infrastructure/JwtTokenServiceTests.cs` |
| Aplicação (CQRS) | `AgendaOne.Application/Features/**` (commands, queries, handlers e validators) | `AgendaOne.UnitTests/Application/{Usuarios,Agendas,Atividades,Recorrencias}/*Tests.cs` |
| Repositórios e Unit of Work | `AgendaOne.Infrastructure/Repositories/*.cs`, `Persistence/UnitOfWork.cs` | `AgendaOne.IntegrationTests/EndpointsIntegrationTests.cs` (filtro de conflito) |
| Expurgo de dados | `AgendaOne.Application/Features/Expurgo/**`, `AgendaOne.Infrastructure/Services/ExpurgadorDados.cs`, `AgendaOne.Api/Servicos/{ExpurgoOptions,ExpurgoBackgroundService}.cs` | `AgendaOne.UnitTests/Application/Expurgo/*Tests.cs`, `AgendaOne.IntegrationTests/ExpurgoIntegrationTests.cs` |
| Persistência | `AgendaOne.Infrastructure/Persistence/AppDbContext.cs`, `Configurations/*.cs`, `Migrations/*` | `AgendaOne.IntegrationTests` (migrations em PostgreSQL via Testcontainers) |
| API | `AgendaOne.Api/Controllers/*.cs`, `Middlewares/ExceptionMiddleware.cs`, `Autenticacao/{AutenticacaoExtensions,JwtSecuritySchemeTransformer}.cs`, `Program.cs` | `AgendaOne.IntegrationTests/EndpointsIntegrationTests.cs` |
| Injeção de dependência | `AgendaOne.Application/DependencyInjection.cs`, `AgendaOne.Infrastructure/DependencyInjection.cs`, `AgendaOne.Api/Program.cs` | Não testado |

**Cobertura definida:** 372 testes unitários e 26 casos de integração, todos executados com sucesso após a refatoração das notificações push.

---

## 1. Requisitos funcionais

| ID | Requisito | Implementação atual | Testes | Status |
| --- | --- | --- | --- | --- |
| RF01 | Cadastrar atividade | `CriarAtividadeCommand` + handler + validator (`Features/Atividades/Commands/CriarAtividade/*`), `AtividadeRepository.Adicionar` e `POST /atividades`; valida data futura, limites de duração, agenda ativa e conflito; aceita configuração opcional de recorrência para criar a série junto com a atividade | `CriarAtividadeCommandHandlerTests`, `CriarAtividadeCommandValidatorTests` | Implementado |
| RF02 | Listar atividades com filtro e paginação | `ListarAtividadesQuery` + handler + validator, filtros por agenda/status/título/período e `GET /atividades?agendaId=` | `ListarAtividadesQueryHandlerTests`, `ListarAtividadesQueryValidatorTests` | Implementado |
| RF03 | Consultar atividade por id | `ObterAtividadeQuery` + handler + validator, controle de acesso pela agenda e expansão de ocorrências no período, `GET /atividades/{id}` | `ObterAtividadeQueryHandlerTests`, `ObterAtividadeQueryValidatorTests` | Implementado |
| RF04 | Atualizar atividade | `AtualizarAtividadeCommand` + handler + validator e `PUT /atividades/{id}` (somente dono); valida duração/conflito e bloqueia agenda inativa | `AtualizarAtividadeCommandHandlerTests`, `AtualizarAtividadeCommandValidatorTests`, `AtividadeStatusCommandHandlerTests` | Implementado |
| RF05 | Remover atividade | `ExcluirAtividadeCommand` + handler e `DELETE /atividades/{id}`; cascata lógica atividade → recorrência | `ExcluirAtividadeCommandHandlerTests` (`RN-REC-04`) | Implementado |
| RF06 | Notificar usuário sobre atividade via push | Assinatura por navegador em `AssinaturasPush`; service worker web; `NotificacoesPushBackgroundService` agenda o envio conforme `AntecedenciaNotificacaoMinutos`, aplica exceções das séries, remove assinaturas expiradas e registra deduplicação. O dono recebe; compartilhados recebem apenas quando `Agenda.NotificarCompartilhados` está habilitado (padrão desligado) | `NotificacoesPushIntegrationTests` cobre configuração, autenticação, assinatura/revogação, validação do endpoint, destinatários e deduplicação | Implementado |
| RF07 | Cadastrar usuário | `CriarUsuarioCommand` + validator + handler (`Features/Usuarios/Commands/CriarUsuario/*`), `Usuario` (domínio), `AutenticacaoService.CriarCredencialAsync` e `POST /usuarios` | `CriarUsuarioCommandHandlerTests`, `CriarUsuarioCommandValidatorTests`, `AutenticacaoServiceTests` (`RF=RF07`) e cadastro via HTTP em `EndpointsIntegrationTests` | Implementado |
| RF08 | Autenticar usuário (login) | `LoginCommand` + validator + handler (`Features/Usuarios/Commands/Login/*`), `AutenticacaoService.AutenticarAsync`, `JwtTokenService` e `POST /autenticacao/login` | `LoginCommandHandlerTests`, `LoginCommandValidatorTests`, `JwtTokenServiceTests`, `AutenticacaoServiceTests` (`RF=RF08`) | Implementado |
| RF09 | Recuperar/redefinir senha | Fora de escopo por decisão do projeto; `AlterarSenhaAsync` exige senha atual e cobre apenas troca autenticada | — | Fora de escopo |
| RF10 | Criar agenda | `CriarAgendaCommand` + handler + validator (`Features/Agendas/Commands/CriarAgenda/*`), `AgendaRepository.Adicionar` e `POST /agendas` | `CriarAgendaCommandHandlerTests`, `CriarAgendaCommandValidatorTests` | Implementado |
| RF11 | Listar agendas com filtro e paginação | `ListarAgendasQuery` + handler + validator, `AgendaRepository.ListarAsync` (título/ativo, paginação, dono/compartilhada) e `GET /agendas` | `ListarAgendasQueryHandlerTests` | Implementado |
| RF12 | Consultar agenda por id | `ObterAgendaQuery` + handler, `AgendaRepository.ObterPorIdAsync`/`PossuiAcessoAsync` e `GET /agendas/{id}` | `ObterAgendaQueryHandlerTests` | Implementado |
| RF13 | Atualizar agenda | `AtualizarAgendaCommand` + handler + validator e `PUT /agendas/{id}` (somente dono) | `AtualizarAgendaCommandHandlerTests`, `AtualizarAgendaCommandValidatorTests` | Implementado |
| RF14 | Remover agenda | `ExcluirAgendaCommand` + handler e `DELETE /agendas/{id}`; cascata lógica agenda → atividades → recorrências | `ExcluirAgendaCommandHandlerTests` (`RN-AGE-04`) | Implementado |
| RF15 | Compartilhar agenda (somente leitura) | `CompartilharAgendaCommand` + handler + validator, vínculo `AgendaCompartilhamento` e `POST /agendas/{id}/compartilhamentos` (convite por email) | `CompartilharAgendaCommandHandlerTests`, `CompartilharAgendaCommandValidatorTests` | Implementado |
| RF16 | Revogar compartilhamento | `RevogarCompartilhamentoCommand` + handler + validator e `DELETE /agendas/{id}/compartilhamentos?email=` | `RevogarCompartilhamentoCommandHandlerTests`, `RevogarCompartilhamentoCommandValidatorTests` | Implementado |
| RF17 | Gerenciar recorrência (criar/editar/encerrar) | `CriarRecorrencia`, `AtualizarRecorrencia` e `EncerrarRecorrencia` (commands/handlers/validators) e `POST/PUT/DELETE /atividades/{id}/recorrencia` | `CriarRecorrenciaCommandHandlerTests`, `AtualizarRecorrenciaCommandHandlerTests`, `EncerrarRecorrenciaCommandHandlerTests`, `RecorrenciaCommandValidatorTests` | Implementado |

### Resumo dos requisitos funcionais

- **Implementados**: 16 de 16 requisitos ativos (RF01–RF08, RF10–RF17)
- **Parciais**: 0
- **Pendentes**: 0
- **Fora de escopo**: 1 (RF09), fora dos totais de pendências

## 2. Requisitos não funcionais

| ID | Requisito | Implementação atual | Testes | Status |
| --- | --- | --- | --- | --- |
| RNF01 | Validação de dados de entrada | Validações no domínio (`Usuario`, `Agenda`, `Atividade`, `RecorrenciaAtividade`) e validadores FluentValidation nos casos de uso (`CriarUsuario`, `Login`, `AlterarSenha`, `AtualizarUsuario`, `CriarAgenda`, `ListarAgendas`, `AtualizarAgenda`, `CompartilharAgenda`, `RevogarCompartilhamento`, `CriarAtividade`, `ListarAtividades`, `ObterAtividade`, `AtualizarAtividade`, recorrência) | Testes de exceção das entidades e validadores de usuário/agenda/atividade/compartilhamento/recorrência, incluindo `CriarUsuarioCommandValidatorTests`, `CriarAgendaCommandValidatorTests` e `ObterAtividadeQueryValidatorTests` | Implementado |
| RNF02 | Respostas padronizadas | `ExceptionMiddleware` mapeia exceções para `ErroResponse`/`ErroValidacaoResponse` (400/401/403/404/422/500); eventos do JwtBearer padronizam 401/403; controllers declaram `ProducesResponseType` | `EndpointsIntegrationTests` cobre 400, 401, 403, 404 e 422 com `titulo`, `status`, `traceId` (e `erros` na validação) | Implementado |
| RNF03 | Autenticação/autorização | JWT Bearer (`AutenticacaoExtensions`), `[Authorize]` em `AgendaController`/`AtividadeController`/`RecorrenciaController` e rotas de usuário, `IUsuarioAtual` por claims e login/cadastro anônimos | `JwtTokenServiceTests`, testes de login e `EndpointsIntegrationTests` (rotas protegidas sem token, acesso autenticado e 403 de não-dono) | Implementado |
| RNF04 | Logs da aplicação | `RequestLoggingScopeMiddleware` inclui `TraceId`, método e caminho sem query string nos escopos; `ExceptionMiddleware` registra erros não tratados; controllers registram operações de escrita/autenticação sem dados sensíveis; expurgo, push e Invertexto registram resultados, duração e falhas | `MiddlewaresLoggingTests` (escopo, aviso 403, erro 500, exceção de negócio sem log e ausência de query string) e `ControllersLoggingIntegrationTests` (eventos dos controllers sem senha, e-mail ou token) | Implementado |
| RNF05 | Expurgo de dados | `ExpurgarDadosCommand` + handler, `ExpurgadorDados` (exclusão física em lotes, transação, advisory lock do PostgreSQL e cascatas explícitas), `ExpurgoBackgroundService` diário e `ExpurgoOptions` (90 dias, lote 500) | `ExpurgarDadosCommandHandlerTests`, `ExpurgarDadosCommandValidatorTests`, `ExpurgoIntegrationTests` (usuário, credenciais, retenção, cascatas e idempotência) | Implementado |

### Resumo dos requisitos não funcionais

- **Implementados**: 5 de 5 (RNF01–RNF05)
- **Parciais**: 0
- **Pendentes**: 0

---

## 3. Regras de negócio

### 3.1 Gerais

| ID | Regra | Implementação | Testes | Status |
| --- | --- | --- | --- | --- |
| RN-GER-01 | Registro com `Ativo = false` é somente leitura e pode ser reativado | `EntidadeAtiva.Ativar`/`Inativar`; usuário e agenda inativos bloqueiam edição/exclusão/compartilhamento e `AlterarAtivacaoUsuario`/`AlterarAtivacaoAgenda` reativam | `EntidadeAtivaTests` (`RN-GER-01`), handlers de ativação e de atualização/exclusão de usuário e agenda | Implementado |
| RN-GER-02 | Registro com `FoiExcluido = true` não aparece e entra na fila de expurgo | `EntidadeBase.Excluir`; repositórios filtram `FoiExcluido`; `ExpurgadorDados` remove fisicamente registros após `ExcluidoEm + RetencaoDias`, em lotes e com advisory lock | `EntidadeBaseTests`, `ExpurgarDadosCommandHandlerTests`, `ExpurgoIntegrationTests` (retenção, cascatas e idempotência), filtro de conflito em `EndpointsIntegrationTests` | Implementado |
| RN-GER-03 | Exclusão sempre lógica (`FoiExcluido = true`) | `EntidadeBase.Excluir`, `ExcluidoEm`, `AtualizadoEm`; `ExcluirUsuarioCommand` e `ExcluirAtividadeCommand` | `EntidadeBaseTests` (`RN-GER-03`), `ExcluirUsuarioCommandHandlerTests`, `ExcluirAtividadeCommandHandlerTests` | Implementado |
| RN-GER-04 | Definir limites de caracteres | Configurações EF: Título 150, Descrição 1000, Nome 150, Email 256 (`Persistence/Configurations/*.cs`, migration); validadores de entrada refletem Nome/Email/Título | `ConfiguracaoLimitesTests` (metadados EF e limites das entidades) | Implementado |

### 3.2 Usuário

| ID | Regra | Implementação | Testes | Status |
| --- | --- | --- | --- | --- |
| RN-USU-01 | Nome, email e senha obrigatórios no cadastro | `Usuario.DefinirNome`/`DefinirEmail`, `CriarUsuarioCommandValidator`, `AtualizarUsuarioCommandValidator` e obrigatoriedade de senha em `AutenticacaoService.CriarCredencialAsync` | `UsuarioTests`, `AutenticacaoServiceTests` (`RN-USU-01`), `AtualizarUsuarioCommandValidatorTests`, `CriarUsuarioCommandValidatorTests` | Implementado |
| RN-USU-02 | Email em formato válido | `Usuario.DefinirEmail` (`MailAddress.TryCreate`) e `EmailAddress` nos validadores | `UsuarioTests` (`RN-USU-02`), `AtualizarUsuarioCommandValidatorTests` | Implementado |
| RN-USU-03 | Email único | `AddIdentityCore(...).User.RequireUniqueEmail = true`, índice único em `UsuarioConfiguration` e `AlterarEmailAsync` via `UserManager.UpdateAsync` | `ConfiguracaoPersistenciaTests` (`RN-USU-03`) | Implementado |
| RN-USU-04 | Senha segura e armazenada com hash | Hash e política do Identity; `AlterarSenhaAsync` e `AlterarSenhaCommand` + `PUT /usuarios/senha` | `AutenticacaoServiceTests` (`RN-USU-04`), `AlterarSenhaCommandHandlerTests`, `AlterarSenhaCommandValidatorTests`; política de senha não testada | Implementado |
| RN-USU-05 | Operações exigem usuário autenticado, exceto cadastro/login (RF09 fora de escopo) | JWT Bearer, `[Authorize]` em `AgendaController`/`AtividadeController` e nas rotas `/usuarios/perfil`, `/usuarios/ativacao` e `/usuarios/senha`; `POST /usuarios` e login anônimos | `EndpointsIntegrationTests`: 401 sem token, cadastro/login anônimos, acesso autenticado a perfil/agendas e 403 de não-dono | Implementado |

### 3.3 Agenda

| ID | Regra | Implementação | Testes | Status |
| --- | --- | --- | --- | --- |
| RN-AGE-01 | Título obrigatório, descrição opcional | `Agenda.DefinirTitulo`/`DefinirDescricao` | `AgendaTests` (`RN-AGE-01`) | Implementado |
| RN-AGE-02 | Agenda pertence a um usuário; só o dono edita/remove | `CriarAgenda` usa `IUsuarioAtual`; `ListarAsync` restringe ao dono/compartilhada; atualizar, excluir, ativar e compartilhar exigem o dono | `ObterAgendaQueryHandlerTests`, `AtualizarAgendaCommandHandlerTests`, `ExcluirAgendaCommandHandlerTests`, `CompartilharAgendaCommandHandlerTests` | Implementado |
| RN-AGE-03 | Duração mínima/máxima opcionais por agenda; limites omitidos não restringem atividades | `Agenda.DefinirDuracaoAtividade` e `ValidarDuracao` | `AgendaTests` (`RN-AGE-03`), `AtualizarAgendaCommandValidatorTests` | Implementado |
| RN-AGE-04 | Remover agenda remove atividades em cascata (lógica) | `ExcluirAgendaCommand` exclui logicamente agenda, atividades e recorrências | `ExcluirAgendaCommandHandlerTests` (`RN-AGE-04`) | Implementado |
| RN-AGE-05 | Agenda inativa é somente leitura e não recebe atividades | `Agenda.PodeReceberAtividades`; atualização, exclusão, compartilhamento e recorrência bloqueados; ativação permitida | `AlterarAtivacaoAgendaCommandHandlerTests`, `AtualizarAgendaCommandHandlerTests`, `ExcluirAgendaCommandHandlerTests`, testes de recorrência | Implementado |

### 3.4 Compartilhamento

| ID | Regra | Implementação | Testes | Status |
| --- | --- | --- | --- | --- |
| RN-COM-01 | Compartilhar cria vínculo `Ativo = true` entre agenda e usuário | `CompartilharAgendaCommand` cria/reativa `AgendaCompartilhamento`; consulta de compartilhadas em `AgendaRepository.ListarAsync` | `AgendaCompartilhamentoTests` (`RN-COM-01`), `CompartilharAgendaCommandHandlerTests` | Implementado |
| RN-COM-02 | Só o dono cria/revoga vínculo | `CompartilharAgenda`/`RevogarCompartilhamento` validam `Agenda.UsuarioId` | `CompartilharAgendaCommandHandlerTests`, `RevogarCompartilhamentoCommandHandlerTests` | Implementado |
| RN-COM-03 | Vínculo ativo concede acesso somente leitura | `PossuiAcessoAsync` libera leitura a dono/compartilhado; escritas exigem o dono | `ObterAgendaQueryHandlerTests`, testes de atualização/exclusão com não-dono | Implementado |
| RN-COM-04 | Revogar = `Ativo = false` | `RevogarCompartilhamentoCommand` inativa o vínculo | `AgendaCompartilhamentoTests` (`RN-COM-04`), `RevogarCompartilhamentoCommandHandlerTests` | Implementado |

### 3.5 Atividade

| ID | Regra | Implementação | Testes | Status |
| --- | --- | --- | --- | --- |
| RN-ATI-01 | Título obrigatório, descrição opcional | `Atividade.DefinirTitulo`/`DefinirDescricao` | `AtividadeTests` (`RN-ATI-01`) | Implementado |
| RN-ATI-02 | Início obrigatório; deve ser futuro apenas no cadastro | `CriarAtividadeCommandHandler` exige `DataInicio > UtcNow`; validador exige datas de início/fim; atualização não exige futuro | `CriarAtividadeCommandHandlerTests`, `CriarAtividadeCommandValidatorTests` | Implementado |
| RN-ATI-03 | Fim maior que início (duração positiva) | `Atividade.DefinirPeriodo`; validador de criar/atualizar exige `DataFim > DataInicio` | `AtividadeTests` (`RN-ATI-03`), `CriarAtividadeCommandValidatorTests`, `AtualizarAtividadeCommandValidatorTests` | Implementado |
| RN-ATI-04 | Duração respeita limites da agenda | `Agenda.ValidarDuracao` chamado no cadastro e na atualização de atividade | `AgendaTests` (`RN-AGE-03`), `CriarAtividadeCommandHandlerTests`, `AtualizarAtividadeCommandHandlerTests` | Implementado |
| RN-ATI-05 | Só cria atividade em agenda ativa e não excluída | `Agenda.PodeReceberAtividades` no cadastro/atualização/exclusão/status; repositório filtra `FoiExcluido` | `CriarAtividadeCommandHandlerTests`, `AtualizarAtividadeCommandHandlerTests`, `ExcluirAtividadeCommandHandlerTests`, `AtividadeStatusCommandHandlerTests` | Implementado |
| RN-ATI-06 | Fluxo `Agendado → Confirmado → Concluído`; cancelamento a partir de Agendado/Confirmado; finais | `Atividade.Confirmar`/`Concluir`/`Cancelar`; commands `ConfirmarAtividade`/`ConcluirAtividade`/`CancelarAtividade` e `PATCH /atividades/{id}/{confirmacao,conclusao,cancelamento}` | `AtividadeTests` (`RN-ATI-06`), `AtividadeStatusCommandHandlerTests` | Implementado |

### 3.6 Conflito

| ID | Regra | Implementação | Testes | Status |
| --- | --- | --- | --- | --- |
| RN-CON-01 | Não permitir sobreposição na mesma agenda por padrão | `Atividade.Sobrepoe` e `AtividadeConflito` aplicados ao criar/atualizar atividade, criar/atualizar recorrência | `AtividadeTests` (`RN-CON-01`), `CriarAtividadeCommandHandlerTests`, `AtualizarAtividadeCommandHandlerTests`, `CriarRecorrenciaCommandHandlerTests`, `AtualizarRecorrenciaCommandHandlerTests` | Implementado |
| RN-CON-02 | `PermiteConflito = true` permite coexistência | Conflito ignorado quando a atividade candidata ou a existente tem `PermiteConflito = true` | `AtividadeOcorrenciasTests`, `CriarAtividadeCommandHandlerTests`, `CriarRecorrenciaCommandHandlerTests` | Implementado |
| RN-CON-03 | Atividades excluídas ignoradas na checagem de conflito | `AtividadeRepository.ListarParaConflitoAsync` filtra `!FoiExcluido` | `EndpointsIntegrationTests` (seed em PostgreSQL e consulta pelo repositório) | Implementado |
| RN-CON-04 | Conflito considera ocorrências de atividades recorrentes | `AtividadeOcorrencias.GerarIntervalos` expande recorrências na checagem de conflito | `AtividadeOcorrenciasTests`, `AtualizarAtividadeCommandHandlerTests`, `CriarRecorrenciaCommandHandlerTests`, `AtualizarRecorrenciaCommandHandlerTests` | Implementado |

### 3.7 Recorrência

| ID | Regra | Implementação | Testes | Status |
| --- | --- | --- | --- | --- |
| RN-REC-01 | Definir tipo e data fim da recorrência | `RecorrenciaAtividade.DefinirTipoRecorrencia`/`DefinirDataFim`; commands de criar/atualizar | `RecorrenciaAtividadeTests` (`RN-REC-01`), `CriarRecorrenciaCommandHandlerTests`, `AtualizarRecorrenciaCommandHandlerTests`, `RecorrenciaCommandValidatorTests` | Implementado |
| RN-REC-02 | Ocorrências geradas virtualmente até `DataFim`; em agendas que não permitem feriados, ocorrências em feriados nacionais são omitidas sem alterar a cadência | `AtividadeOcorrencias.GerarIntervalos`/`GerarDtoNoPeriodo` e tombstones de `AtividadeOcorrencia` registrados na criação/atualização de séries | `AtividadeOcorrenciasTests`, `ListarAtividadesQueryHandlerTests`, `ObterAtividadeQueryHandlerTests`, `ObterAtividadeQueryValidatorTests` | Implementado |
| RN-REC-03 | Encerrar recorrência (`Ativo = false`) ou atingir `DataFim` | `RecorrenciaAtividade.Encerrar` → `Inativar`; `EncerrarRecorrenciaCommand` | `RecorrenciaAtividadeTests` (`RN-REC-03`), `EncerrarRecorrenciaCommandHandlerTests` | Implementado |
| RN-REC-04 | Remover atividade remove recorrência em cascata | `ExcluirAtividadeCommand` exclui logicamente atividade e recorrência; `ExcluirAgendaCommand` mantém a cascata agenda → atividades → recorrências | `ExcluirAtividadeCommandHandlerTests`, `ExcluirAgendaCommandHandlerTests` | Implementado |

### 3.8 Feriados

| ID | Regra | Implementação | Testes | Status |
| --- | --- | --- | --- | --- |
| RN-FER-01 | Feriados nacionais obtidos da API Invertexto (sem UF) e armazenados em cache por 12 horas | `InvertextoFeriadosService` | `InvertextoFeriadosServiceTests` (autenticação, cache, múltiplos anos, token ausente, status HTTP, JSON e formato inválidos) | Implementado |
| RN-FER-02 | `PermiteFeriados = false` bloqueia atividades únicas em feriados e omite ocorrências recorrentes que coincidam com feriados nacionais | `AtividadeFeriados`, handlers de criação/edição de atividades e recorrências | `AtividadeFeriadosTests` (separação de intervalos, bloqueio de atividade única e tombstone de ocorrência) | Implementado |
| RN-FER-03 | `PermiteFeriados = true` permite atividades em feriados | `AtividadeFeriados` ignora a consulta quando permitido | `AtividadeFeriadosTests` (intervalos permitidos sem consultar a API) | Implementado |

### 3.9 Notificação

| ID | Regra | Implementação | Testes | Status |
| --- | --- | --- | --- | --- |
| RN-NOT-01 | Enviar push como lembrete antes do início da atividade | `ProcessarNotificacoesPushCommandHandler` (Application) agenda e envia pelo `INotificacoesPushSender` (implementado em Infrastructure), com bloqueio transacional via `IExecucaoExclusiva`; as entregas são deduplicadas, séries aplicam exceções e assinaturas expiradas são removidas | `NotificacoesPushIntegrationTests` | Implementado |
| RN-NOT-02 | Antecedência configurável por atividade | Campo editável na web e persistido em `Atividade`/`AtividadeOcorrencia`; o processador usa o valor efetivo de cada ocorrência | `AtividadeTests`, `NotificacoesPushIntegrationTests` | Implementado |

### Resumo das regras de negócio

- **Implementadas**: 37 de 37
- **Parciais**: 0
- **Pendentes**: 0

---

## 4. Endpoints e autorização

| Método | Rota | Autenticação | Caso de uso |
| --- | --- | --- | --- |
| `POST` | `/usuarios` | Anônima | `CriarUsuarioCommand` (RF07) |
| `POST` | `/autenticacao/login` | Anônima | `LoginCommand` (RF08) |
| `GET` | `/usuarios/perfil` | JWT Bearer | `ObterPerfilQuery` |
| `PUT` | `/usuarios/perfil` | JWT Bearer | `AtualizarUsuarioCommand` |
| `PATCH` | `/usuarios/ativacao` | JWT Bearer | `AlterarAtivacaoUsuarioCommand` |
| `DELETE` | `/usuarios/perfil` | JWT Bearer | `ExcluirUsuarioCommand` |
| `PUT` | `/usuarios/senha` | JWT Bearer | `AlterarSenhaCommand` |
| `POST` | `/agendas` | JWT Bearer | `CriarAgendaCommand` (RF10) |
| `GET` | `/agendas` | JWT Bearer | `ListarAgendasQuery` (RF11) |
| `GET` | `/agendas/{id}` | JWT Bearer | `ObterAgendaQuery` (RF12) |
| `PUT` | `/agendas/{id}` | JWT Bearer | `AtualizarAgendaCommand` (RF13) |
| `DELETE` | `/agendas/{id}` | JWT Bearer | `ExcluirAgendaCommand` (RF14) |
| `PATCH` | `/agendas/{id}/ativacao` | JWT Bearer | `AlterarAtivacaoAgendaCommand` |
| `POST` | `/agendas/{id}/compartilhamentos` | JWT Bearer | `CompartilharAgendaCommand` (RF15) |
| `GET` | `/agendas/{id}/compartilhamentos` | JWT Bearer (dono) | `ListarCompartilhamentosAgendaQuery` (gestão de RF15/RF16) |
| `DELETE` | `/agendas/{id}/compartilhamentos?email=` | JWT Bearer | `RevogarCompartilhamentoCommand` (RF16) |
| `POST` | `/atividades` | JWT Bearer | `CriarAtividadeCommand` (RF01) |
| `GET` | `/atividades?agendaId=` | JWT Bearer | `ListarAtividadesQuery` (RF02) |
| `GET` | `/atividades/{id}` | JWT Bearer | `ObterAtividadeQuery` (RF03) |
| `PUT` | `/atividades/{id}` | JWT Bearer | `AtualizarAtividadeCommand` (RF04) |
| `DELETE` | `/atividades/{id}` | JWT Bearer | `ExcluirAtividadeCommand` (RF05) |
| `PATCH` | `/atividades/{id}/confirmacao` | JWT Bearer | `ConfirmarAtividadeCommand` (RN-ATI-06) |
| `PATCH` | `/atividades/{id}/conclusao` | JWT Bearer | `ConcluirAtividadeCommand` (RN-ATI-06) |
| `PATCH` | `/atividades/{id}/cancelamento` | JWT Bearer | `CancelarAtividadeCommand` (RN-ATI-06) |
| `GET` | `/atividades/{id}/recorrencia` | JWT Bearer (dono) | `ObterRecorrenciaQuery` (RF17) |
| `POST` | `/atividades/{id}/recorrencia` | JWT Bearer | `CriarRecorrenciaCommand` (RF17) |
| `PUT` | `/atividades/{id}/recorrencia` | JWT Bearer | `AtualizarRecorrenciaCommand` (RF17) |
| `DELETE` | `/atividades/{id}/recorrencia` | JWT Bearer | `EncerrarRecorrenciaCommand` (RF17) |
| `GET` | `/feriados?dataInicio=&dataFim=` | JWT Bearer | Retorna datas e nomes dos feriados nacionais no período (calendário) |
| `GET` | `/notificacoes/configuracao` | JWT Bearer | Retorna disponibilidade do push e chave VAPID pública (RF06) |
| `POST` | `/notificacoes/assinaturas` | JWT Bearer | Registra ou atualiza assinatura do navegador (RF06) |
| `DELETE` | `/notificacoes/assinaturas` | JWT Bearer | Remove a assinatura do navegador autenticado (RF06) |

- O esquema Bearer (`JwtSecuritySchemeTransformer`) registra a autenticação no
  documento OpenAPI, permitindo testar os endpoints autenticados pelo Swagger UI.
- Exceções são traduzidas para respostas padronizadas pelo `ExceptionMiddleware`
  (400, 401, 403, 404, 422 e 500). Falhas de autenticação/autorização também são
  padronizadas pelos eventos `OnChallenge`/`OnForbidden` do JwtBearer.

## 5. Mapa de testes por arquivo

| Arquivo de teste | Cobertura principal | Traits usados |
| --- | --- | --- |
| `Domain/Common/EntidadeBaseTests.cs` | Exclusão lógica, datas e idempotência | `RN-GER-03` |
| `Domain/Common/EntidadeAtivaTests.cs` | Ativação/inativação e idempotência | `RN-GER-01` |
| `Domain/Entities/UsuarioTests.cs` | Nome/email obrigatórios, formato de email, normalização | `RN-USU-01`, `RN-USU-02` |
| `Domain/Entities/AgendaTests.cs` | Título/descrição, durações, atualização, `PodeReceberAtividades`, `ValidarDuracao` | `RN-AGE-01`, `RN-AGE-02`, `RN-AGE-03`, `RN-AGE-05` |
| `Domain/Entities/AtividadeTests.cs` | Título/descrição, período, antecedência, fluxo de status, sobreposição | `RN-ATI-01`, `RN-ATI-03`, `RN-ATI-05`, `RN-ATI-06`, `RN-CON-01`, `RN-NOT-02` |
| `Domain/Entities/AgendaCompartilhamentoTests.cs` | Criação, validação e revogação do vínculo | `RN-COM-01`, `RN-COM-04`, `RF16` |
| `Domain/Entities/RecorrenciaAtividadeTests.cs` | Tipo/data fim, atualização e encerramento | `RN-REC-01`, `RN-REC-03` |
| `Identity/AutenticacaoServiceTests.cs` | Criação de credencial, login, alteração de senha e de email | `RF07`, `RF08`, `RN-USU-01`, `RN-USU-04` |
| `Infrastructure/JwtTokenServiceTests.cs` | Geração de token, claims, emissor/audiência e expiração | `RF08` |
| `Infrastructure/ConfiguracaoPersistenciaTests.cs` | Email único no modelo EF e `RequireUniqueEmail` do Identity | `RN-USU-03` |
| `Infrastructure/ConfiguracaoLimitesTests.cs` | Limites de caracteres no modelo EF: nome, email, título e descrição | `RN-GER-04` |
| `Application/Usuarios/CriarUsuarioCommandHandlerTests.cs` | Criação de usuário, credencial com email normalizado e propagação de erro | `RF07` |
| `Application/Usuarios/CriarUsuarioCommandValidatorTests.cs` | Obrigatoriedade, formato e limites de nome/email/senha no cadastro | `RF07` |
| `Application/Usuarios/LoginCommandHandlerTests.cs` | Login com credenciais válidas/inválidas e emissão de token | `RF08` |
| `Application/Usuarios/LoginCommandValidatorTests.cs` | Validação de email/senha no login | `RF08` |
| `Application/Usuarios/AlterarSenhaCommandHandlerTests.cs` | Troca de senha do usuário autenticado | `RN-USU-04` |
| `Application/Usuarios/AlterarSenhaCommandValidatorTests.cs` | Validação dos dados de troca de senha | `RN-USU-04` |
| `Application/Usuarios/ObterPerfilQueryHandlerTests.cs` | Perfil do usuário autenticado, não autenticado e não encontrado | `RN-USU-05` |
| `Application/Usuarios/AtualizarUsuarioCommandHandlerTests.cs` | Atualização de nome/email, sincronização de credencial e bloqueio de inativo | `RN-USU-05`, `RN-GER-01` |
| `Application/Usuarios/AtualizarUsuarioCommandValidatorTests.cs` | Obrigatoriedade e formato de nome/email | `RN-USU-01`, `RN-USU-02` |
| `Application/Usuarios/AlterarAtivacaoUsuarioCommandHandlerTests.cs` | Inativação e reativação do usuário autenticado | `RN-GER-01`, `RN-USU-05` |
| `Application/Usuarios/ExcluirUsuarioCommandHandlerTests.cs` | Exclusão lógica, bloqueio de inativo e autenticação | `RN-GER-03`, `RN-USU-05` |
| `Application/Agendas/CriarAgendaCommandHandlerTests.cs` | Criação de agenda para o usuário autenticado | `RF10` |
| `Application/Agendas/CriarAgendaCommandValidatorTests.cs` | Validação de título, descrição e durações no cadastro | `RF10` |
| `Application/Agendas/ListarAgendasQueryHandlerTests.cs` | Listagem paginada com filtros e escopo do usuário | `RF11` |
| `Application/Agendas/ObterAgendaQueryHandlerTests.cs` | Consulta por id com controle de acesso | `RF12`, `RN-AGE-02` |
| `Application/Agendas/AtualizarAgendaCommandHandlerTests.cs` | Atualização pelo dono, bloqueio de não-dono e de inativa | `RF13`, `RN-AGE-02` |
| `Application/Agendas/AtualizarAgendaCommandValidatorTests.cs` | Validação de título, id e durações | `RF13` |
| `Application/Agendas/ExcluirAgendaCommandHandlerTests.cs` | Cascata lógica agenda → atividades → recorrências | `RF14`, `RN-AGE-04` |
| `Application/Agendas/AlterarAtivacaoAgendaCommandHandlerTests.cs` | Inativação e reativação da agenda pelo dono | `RN-AGE-05`, `RN-GER-01` |
| `Application/Agendas/CompartilharAgendaCommandHandlerTests.cs` | Criação/reativação de vínculo e bloqueios | `RF15`, `RN-COM-01` |
| `Application/Agendas/CompartilharAgendaCommandValidatorTests.cs` | Validação de agenda/email do convite | `RF15` |
| `Application/Agendas/RevogarCompartilhamentoCommandHandlerTests.cs` | Revogação do vínculo e bloqueios | `RF16`, `RN-COM-04` |
| `Application/Agendas/RevogarCompartilhamentoCommandValidatorTests.cs` | Validação de agenda/email da revogação | `RF16` |
| `Application/Atividades/AtividadeOcorrenciasTests.cs` | Expansão de recorrências, filtro por período e conflito entre ocorrências | `RN-REC-02`, `RN-CON-04`, `RN-CON-02` |
| `Application/Atividades/AtividadeFeriadosTests.cs` | Separação de ocorrências em feriados, bloqueio de atividade única e registro de tombstone | `RN-FER-02`, `RN-FER-03` |
| `Application/Atividades/CriarAtividadeCommandHandlerTests.cs` | Cadastro, data futura, agenda ativa, conflito e limites de duração | `RF01`, `RN-ATI-02`, `RN-ATI-05`, `RN-CON-01` |
| `Application/Atividades/CriarAtividadeCommandValidatorTests.cs` | Validação dos dados de cadastro | `RF01` |
| `Application/Atividades/ListarAtividadesQueryHandlerTests.cs` | Filtros, paginação, acesso e expansão de ocorrências no período | `RF02`, `RN-REC-02` |
| `Application/Atividades/ListarAtividadesQueryValidatorTests.cs` | Validação de agenda, período e paginação | `RF02` |
| `Application/Atividades/ObterAtividadeQueryHandlerTests.cs` | Consulta por id, acesso e ocorrências no período | `RF03`, `RN-REC-02` |
| `Application/Atividades/ObterAtividadeQueryValidatorTests.cs` | Validação de id e do período opcional | `RF03` |
| `Application/Atividades/AtualizarAtividadeCommandHandlerTests.cs` | Atualização, conflito com recorrência, não-dono e inativa | `RF04`, `RN-CON-01` |
| `Application/Atividades/AtualizarAtividadeCommandValidatorTests.cs` | Validação dos dados de atualização | `RF04` |
| `Application/Atividades/ExcluirAtividadeCommandHandlerTests.cs` | Exclusão lógica com cascata de recorrência e bloqueios | `RF05`, `RN-REC-04` |
| `Application/Atividades/AtividadeStatusCommandHandlerTests.cs` | Confirmação, conclusão, cancelamento e transições inválidas | `RF04`, `RN-ATI-06` |
| `Application/Recorrencias/CriarRecorrenciaCommandHandlerTests.cs` | Criação/reativação de recorrência e conflito de ocorrências | `RF17`, `RN-REC-01`, `RN-CON-04` |
| `Application/Recorrencias/AtualizarRecorrenciaCommandHandlerTests.cs` | Atualização de tipo/data fim e conflito de ocorrências | `RF17`, `RN-REC-01`, `RN-CON-04` |
| `Application/Recorrencias/EncerrarRecorrenciaCommandHandlerTests.cs` | Encerramento (`Ativo = false`) | `RF17`, `RN-REC-03` |
| `Application/Recorrencias/RecorrenciaCommandValidatorTests.cs` | Validação de criação/atualização | `RF17` |
| `Application/Expurgo/ExpurgarDadosCommandHandlerTests.cs` | Cálculo do limite por retenção, lote e cancelamento | `RNF05`, `RN-GER-02` |
| `Application/Expurgo/ExpurgarDadosCommandValidatorTests.cs` | Validação de retenção e tamanho do lote | `RNF05`, `RN-GER-02` |
| `Infrastructure/InvertextoFeriadosServiceTests.cs` | Consulta autenticada, cache por 12 horas, múltiplos anos e falhas de configuração/HTTP/JSON | `RN-FER-01` |
| `AgendaOne.IntegrationTests/EndpointsIntegrationTests.cs` | Testcontainers/PostgreSQL, migrations, respostas 400/401/403/404/422, cadastro/login/perfil/agendas e filtro de conflito | `RNF02`, `RNF03`, `RN-USU-05`, `RN-CON-03` |
| `AgendaOne.IntegrationTests/FluxosEscritaIntegrationTests.cs` | CRUD de agenda, compartilhamento/revogação, ativação, CRUD de atividade, status, recorrência e ocorrência via HTTP | `RNF03`, `RF10`–`RF17`, `RN-AGE-02`, `RN-ATI-06`, `RN-REC-03` |
| `AgendaOne.IntegrationTests/Logging/MiddlewaresLoggingTests.cs` | Escopo de requisição sem query string, aviso 403, erro não tratado e exceção de negócio sem log | `RNF04` |
| `AgendaOne.IntegrationTests/Logging/ControllersLoggingIntegrationTests.cs` | Eventos de escrita/autenticação dos controllers e ausência de senha, e-mail e token nos logs | `RNF04` |
| `AgendaOne.IntegrationTests/ExpurgoIntegrationTests.cs` | Expurgo físico de usuário/credenciais, retenção, cascatas e idempotência | `RNF05`, `RN-GER-02` |
| `AgendaOne.IntegrationTests/NotificacoesPushIntegrationTests.cs` | Configuração e autenticação, assinatura e revogação, validação de endpoint push, destinatários compartilhados e deduplicação de envios | `RF06`, `RN-NOT-01`, `RN-NOT-02` |

## 6. Lacunas prioritárias para completar o escopo

Nenhuma lacuna prioritária conhecida. As lacunas anteriores foram cobertas por:

1. `MiddlewaresLoggingTests` e `ControllersLoggingIntegrationTests`, que verificam eventos, níveis e ausência de dados sensíveis nos logs (RNF04).
2. `FluxosEscritaIntegrationTests`, que cobre CRUD de agenda, compartilhamento/revogação, ativação, CRUD de atividade, status, recorrência e ocorrência via HTTP.
