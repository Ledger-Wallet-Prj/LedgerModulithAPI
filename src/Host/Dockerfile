FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER root
RUN apt-get update && apt-get install -y libgssapi-krb5-2 && rm -rf /var/lib/apt/lists/*

USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["LedgerAPI.slnx", "."]
COPY ["src/Host/src/Host.csproj", "src/Host/src/"]
COPY ["src/BuildingBlocks/BuildingBlocks.csproj", "src/BuildingBlocks/"]
COPY ["src/Modules/Identity/src/Identity.csproj", "src/Modules/Identity/src/"]
COPY ["src/Modules/LedgerWallet/src/LedgerWallet.csproj", "src/Modules/LedgerWallet/src/"]
COPY ["src/Modules/Transaction/src/Transaction.csproj", "src/Modules/Transaction/src/"]

RUN dotnet restore "src/Host/src/Host.csproj"

COPY . .
WORKDIR "/src/src/Host/src"
RUN dotnet build "./Host.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Host.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Host.dll"]