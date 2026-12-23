FROM mcr.microsoft.com/dotnet/runtime:11.0 AS base
USER $APP_UID
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Directory.Packages.props", "."]
COPY ["QueueProcesorConnectionString/QueueProcesorConnectionString.csproj", "QueueProcesorConnectionString/"]
RUN dotnet restore "./QueueProcesorConnectionString/QueueProcesorConnectionString.csproj"
COPY . .
WORKDIR "/src/QueueProcesorConnectionString"
RUN dotnet build "./QueueProcesorConnectionString.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./QueueProcesorConnectionString.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "QueueProcesorConnectionString.dll"]

