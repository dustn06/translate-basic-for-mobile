# Build context must be the repository root:
# docker build -f Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /source

COPY ["src/TranslateBasic.Api/TranslateBasic.Api.csproj", "src/TranslateBasic.Api/"]
RUN dotnet restore "src/TranslateBasic.Api/TranslateBasic.Api.csproj"

COPY . .
RUN dotnet publish "src/TranslateBasic.Api/TranslateBasic.Api.csproj" \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "TranslateBasic.Api.dll"]
