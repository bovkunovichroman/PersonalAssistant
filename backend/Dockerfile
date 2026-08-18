# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY TaskPlanner.Api/TaskPlanner.Api.csproj TaskPlanner.Api/
RUN dotnet restore TaskPlanner.Api/TaskPlanner.Api.csproj

COPY . .
RUN dotnet publish TaskPlanner.Api/TaskPlanner.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1

COPY --from=build /app/publish .

# Runs as the non-root user shipped with the aspnet image.
USER $APP_UID

EXPOSE 8080
ENTRYPOINT ["dotnet", "TaskPlanner.Api.dll"]
