FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY global.json ./
COPY Seguro.Propostas.sln ./
COPY src/ContratacaoService/ContratacaoService.Domain/ContratacaoService.Domain.csproj src/ContratacaoService/ContratacaoService.Domain/
COPY src/ContratacaoService/ContratacaoService.Application/ContratacaoService.Application.csproj src/ContratacaoService/ContratacaoService.Application/
COPY src/ContratacaoService/ContratacaoService.Infrastructure/ContratacaoService.Infrastructure.csproj src/ContratacaoService/ContratacaoService.Infrastructure/
COPY src/ContratacaoService/ContratacaoService.Api/ContratacaoService.Api.csproj src/ContratacaoService/ContratacaoService.Api/

RUN dotnet restore src/ContratacaoService/ContratacaoService.Api/ContratacaoService.Api.csproj

COPY src/ContratacaoService/ src/ContratacaoService/

RUN dotnet publish src/ContratacaoService/ContratacaoService.Api/ContratacaoService.Api.csproj \
    -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

EXPOSE 8081
ENTRYPOINT ["dotnet", "ContratacaoService.Api.dll"]
