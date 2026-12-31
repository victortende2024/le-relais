# ---------- build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files first so the restore layer can be cached
COPY LeRelais.sln ./
COPY src/LeRelais.Api/LeRelais.Api.csproj src/LeRelais.Api/
COPY src/LeRelais.Infrastructure/LeRelais.Infrastructure.csproj src/LeRelais.Infrastructure/
COPY src/LeRelais.Domain/LeRelais.Domain.csproj src/LeRelais.Domain/

RUN dotnet restore src/LeRelais.Api/LeRelais.Api.csproj

COPY src/ src/
RUN dotnet publish src/LeRelais.Api/LeRelais.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# ---------- runtime stage ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "LeRelais.Api.dll"]