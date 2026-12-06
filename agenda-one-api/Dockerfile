FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY AgendaOne.Api/AgendaOne.Api.csproj AgendaOne.Api/
COPY AgendaOne.Application/AgendaOne.Application.csproj AgendaOne.Application/
COPY AgendaOne.Domain/AgendaOne.Domain.csproj AgendaOne.Domain/
COPY AgendaOne.Infrastructure/AgendaOne.Infrastructure.csproj AgendaOne.Infrastructure/

RUN dotnet restore AgendaOne.Api/AgendaOne.Api.csproj

COPY AgendaOne.Api/ AgendaOne.Api/
COPY AgendaOne.Application/ AgendaOne.Application/
COPY AgendaOne.Domain/ AgendaOne.Domain/
COPY AgendaOne.Infrastructure/ AgendaOne.Infrastructure/

RUN dotnet publish AgendaOne.Api/AgendaOne.Api.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

USER app

ENTRYPOINT ["dotnet", "AgendaOne.Api.dll"]
