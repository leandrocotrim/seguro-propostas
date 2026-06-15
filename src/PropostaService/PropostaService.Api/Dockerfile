FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY global.json ./
COPY Seguro.Propostas.sln ./
COPY src/PropostaService/PropostaService.Domain/PropostaService.Domain.csproj src/PropostaService/PropostaService.Domain/
COPY src/PropostaService/PropostaService.Application/PropostaService.Application.csproj src/PropostaService/PropostaService.Application/
COPY src/PropostaService/PropostaService.Infrastructure/PropostaService.Infrastructure.csproj src/PropostaService/PropostaService.Infrastructure/
COPY src/PropostaService/PropostaService.Api/PropostaService.Api.csproj src/PropostaService/PropostaService.Api/

RUN dotnet restore src/PropostaService/PropostaService.Api/PropostaService.Api.csproj

COPY src/PropostaService/ src/PropostaService/

RUN dotnet publish src/PropostaService/PropostaService.Api/PropostaService.Api.csproj \
    -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

EXPOSE 8080
ENTRYPOINT ["dotnet", "PropostaService.Api.dll"]
