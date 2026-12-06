# Agenda One

Aplicação de agenda para organizar atividades, com API REST e interface web.

O projeto permite autenticação, gestão de agendas e atividades, recorrências,
feriados nacionais, compartilhamento de agenda e lembretes por notificação push.
A API também possui expurgo periódico de dados excluídos e logs estruturados.

## Estrutura

| Projeto | Descrição |
| --- | --- |
| [`agenda-one-api`](agenda-one-api) | API em ASP.NET Core (.NET 10), PostgreSQL, EF Core, JWT e Web Push |
| [`agenda-one-web`](agenda-one-web) | SPA em Vue 3, TypeScript, Vite, Pinia e PrimeVue |

## Requisitos

- .NET SDK 10
- Node.js 22.18+ ou 24.12+
- npm
- PostgreSQL 17+ (local ou via Docker)
- Docker e Docker Compose para os testes de integração e para rodar tudo em containers

## Como rodar tudo com Docker

O Compose sobe o PostgreSQL, a API e a web (build estático servido pelo nginx):

```bash
# opcional: ajustar portas, credenciais e licença do PrimeVue
cp .env.example .env

docker compose up --build -d
```

A API aplica as migrations automaticamente na inicialização.

| Serviço | URL |
| --- | --- |
| Web | `http://localhost:8080` |
| API/Swagger | `http://localhost:5158/swagger` |
| PostgreSQL | `localhost:5432` |

Comandos úteis:

```bash
docker compose ps
docker compose logs -f
docker compose down

# remove também o volume do banco
docker compose down -v
```

As configurações de JWT, Feriados e Web Push continuam vindo do `appsettings.json`.
Para sobrescrever em produção, defina variáveis de ambiente no Compose ou em um
`.env` não versionado. Web Push exige HTTPS fora de `localhost`.

## Banco de dados

A API usa por padrão:

```text
Host=localhost;Port=5432;Database=agendaone;Username=agendaone;Password=agenda1
```

Se necessário, suba um PostgreSQL local com Docker:

```bash
docker run --name agenda-one-postgres \
  -e POSTGRES_DB=agendaone \
  -e POSTGRES_USER=agendaone \
  -e POSTGRES_PASSWORD=agenda1 \
  -p 5432:5432 \
  -d postgres:17-alpine
```

A connection string pode ser alterada em `agenda-one-api/AgendaOne.Api/appsettings.json`
ou por variável de ambiente.

## Como rodar a API

```bash
cd agenda-one-api
dotnet restore

# instalar a ferramenta de migrations, se necessário
dotnet tool install --global dotnet-ef

# aplicar migrations
dotnet ef database update \
  --project AgendaOne.Infrastructure \
  --startup-project AgendaOne.Api

dotnet run --project AgendaOne.Api
```

A API fica disponível em `http://localhost:5158`. A documentação OpenAPI/Swagger
pode ser acessada em `/swagger`.

## Como rodar a web

```bash
cd agenda-one-web
npm install
npm run dev
```

O Vite faz proxy de `/api` para `http://localhost:5158` em desenvolvimento. Para
apontar para outra API, defina `VITE_API_BASE_URL`.

## Testes

API:

```bash
cd agenda-one-api

# testes unitários
dotnet test AgendaOne.UnitTests/AgendaOne.UnitTests.csproj

# testes de integração (requer Docker)
dotnet test AgendaOne.IntegrationTests/AgendaOne.IntegrationTests.csproj
```

Web:

```bash
cd agenda-one-web
npx vitest run
npm run build
npm run lint
```

## Documentação

- API:
  - [`ARQUITETURA.md`](agenda-one-api/ARQUITETURA.md)
  - [`REQUISITOS.md`](agenda-one-api/REQUISITOS.md)
  - [`RECURSOS.md`](agenda-one-api/AgendaOne.Api/RECURSOS.md)
  - [`RASTREABILIDADE.md`](agenda-one-api/RASTREABILIDADE.md)
- Web:
  - [`ARQUITETURA.md`](agenda-one-web/ARQUITETURA.md)
  - [`REQUISITOS.md`](agenda-one-web/REQUISITOS.md)
  - [`RECURSOS.md`](agenda-one-web/RECURSOS.md)
  - [`RASTREABILIDADE.md`](agenda-one-web/RASTREABILIDADE.md)
- [`TESTES_MANUAIS.md`](TESTES_MANUAIS.md)
