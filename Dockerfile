FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY global.json ./
COPY src/MiPos.Api/MiPos.Api.csproj src/MiPos.Api/
COPY src/MiPos.Application/MiPos.Application.csproj src/MiPos.Application/
COPY src/MiPos.Domain/MiPos.Domain.csproj src/MiPos.Domain/
COPY src/MiPos.Infrastructure/MiPos.Infrastructure.csproj src/MiPos.Infrastructure/
RUN dotnet restore src/MiPos.Api/MiPos.Api.csproj -p:Configuration=Release

COPY src/ src/
RUN dotnet publish src/MiPos.Api/MiPos.Api.csproj --configuration Release --no-restore --output /publish -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000

COPY --from=build /publish/ ./
USER $APP_UID
ENTRYPOINT ["dotnet", "MiPos.Api.dll"]
