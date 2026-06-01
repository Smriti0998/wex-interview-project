FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/WexPurchaseExchange.Api/WexPurchaseExchange.Api.csproj src/WexPurchaseExchange.Api/
RUN dotnet restore src/WexPurchaseExchange.Api/WexPurchaseExchange.Api.csproj
COPY . .
RUN dotnet publish src/WexPurchaseExchange.Api/WexPurchaseExchange.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "WexPurchaseExchange.Api.dll"]
