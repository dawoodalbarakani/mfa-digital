FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/backend/MfaDigital.Api/MfaDigital.Api.csproj src/backend/MfaDigital.Api/
RUN dotnet restore src/backend/MfaDigital.Api/MfaDigital.Api.csproj
COPY src/backend/MfaDigital.Api/ src/backend/MfaDigital.Api/
RUN dotnet publish src/backend/MfaDigital.Api/MfaDigital.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MfaDigital.Api.dll"]
