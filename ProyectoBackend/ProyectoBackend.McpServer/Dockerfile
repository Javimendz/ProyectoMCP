FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["ProyectoBackend.McpServer/ProyectoBackend.McpServer.csproj", "ProyectoBackend.McpServer/"]
COPY ["ProyectoBackend.Domain/ProyectoBackend.Domain.csproj", "ProyectoBackend.Domain/"]
COPY ["ProyectoBackend.Repositories/ProyectoBackend.Repositories.csproj", "ProyectoBackend.Repositories/"]
RUN dotnet restore "ProyectoBackend.McpServer/ProyectoBackend.McpServer.csproj"
COPY . .
WORKDIR "/src/ProyectoBackend.McpServer"
RUN dotnet build "ProyectoBackend.McpServer.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "ProyectoBackend.McpServer.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ProyectoBackend.McpServer.dll"]
