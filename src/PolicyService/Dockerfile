FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/PolicyService/PolicyService.csproj src/PolicyService/
RUN dotnet restore src/PolicyService/PolicyService.csproj

COPY src/PolicyService/ src/PolicyService/
RUN dotnet publish src/PolicyService/PolicyService.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

USER app
ENTRYPOINT ["dotnet", "PolicyService.dll"]
