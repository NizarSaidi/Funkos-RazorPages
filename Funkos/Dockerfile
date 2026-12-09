FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

# El contexto de build es la carpeta de la solución (ver compose.yaml: context: ..),
# porque Funkos.csproj tiene un ProjectReference a ../Funkos.Sharedd
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Funkos/Funkos.csproj", "Funkos/"]
COPY ["Funkos.Sharedd/Funkos.Sharedd.csproj", "Funkos.Sharedd/"]
RUN dotnet restore "Funkos/Funkos.csproj"
COPY ["Funkos/", "Funkos/"]
COPY ["Funkos.Sharedd/", "Funkos.Sharedd/"]
WORKDIR /src/Funkos
RUN dotnet build "Funkos.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Funkos.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Funkos.dll"]
