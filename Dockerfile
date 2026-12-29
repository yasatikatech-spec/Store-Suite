FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/StoreSuiteSM.Domain/StoreSuiteSM.Domain.csproj src/StoreSuiteSM.Domain/
COPY src/StoreSuiteSM.Application/StoreSuiteSM.Application.csproj src/StoreSuiteSM.Application/
COPY src/StoreSuiteSM.Infrastructure/StoreSuiteSM.Infrastructure.csproj src/StoreSuiteSM.Infrastructure/
COPY src/StoreSuiteSM.Api/StoreSuiteSM.Api.csproj src/StoreSuiteSM.Api/

RUN dotnet restore src/StoreSuiteSM.Api/StoreSuiteSM.Api.csproj

COPY src/ src/
RUN dotnet publish src/StoreSuiteSM.Api/StoreSuiteSM.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} dotnet StoreSuiteSM.Api.dll"]
