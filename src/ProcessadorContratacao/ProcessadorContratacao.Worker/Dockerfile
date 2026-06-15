FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY global.json ./
COPY Seguro.Propostas.sln ./
COPY src/ProcessadorContratacao/ProcessadorContratacao.Domain/ProcessadorContratacao.Domain.csproj src/ProcessadorContratacao/ProcessadorContratacao.Domain/
COPY src/ProcessadorContratacao/ProcessadorContratacao.Application/ProcessadorContratacao.Application.csproj src/ProcessadorContratacao/ProcessadorContratacao.Application/
COPY src/ProcessadorContratacao/ProcessadorContratacao.Infrastructure/ProcessadorContratacao.Infrastructure.csproj src/ProcessadorContratacao/ProcessadorContratacao.Infrastructure/
COPY src/ProcessadorContratacao/ProcessadorContratacao.Worker/ProcessadorContratacao.Worker.csproj src/ProcessadorContratacao/ProcessadorContratacao.Worker/

RUN dotnet restore src/ProcessadorContratacao/ProcessadorContratacao.Worker/ProcessadorContratacao.Worker.csproj

COPY src/ProcessadorContratacao/ src/ProcessadorContratacao/

RUN dotnet publish src/ProcessadorContratacao/ProcessadorContratacao.Worker/ProcessadorContratacao.Worker.csproj \
    -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "ProcessadorContratacao.Worker.dll"]
