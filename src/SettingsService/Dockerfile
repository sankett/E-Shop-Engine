FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["SettingsService/SettingsService.csproj", "SettingsService/"]
RUN dotnet restore "SettingsService/SettingsService.csproj"
COPY SettingsService/ SettingsService/
WORKDIR "/src/SettingsService"
RUN dotnet build "SettingsService.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SettingsService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SettingsService.dll"]
