FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/TypingNeko.App/TypingNeko.App.csproj src/TypingNeko.App/
COPY src/TypingNeko.Application/TypingNeko.Application.csproj src/TypingNeko.Application/
COPY src/TypingNeko.Domain/TypingNeko.Domain.csproj src/TypingNeko.Domain/
COPY src/TypingNeko.Infrastructure/TypingNeko.Infrastructure.csproj src/TypingNeko.Infrastructure/
COPY src/TypingNeko.Infrastructure.PostgresMigrations/TypingNeko.Infrastructure.PostgresMigrations.csproj src/TypingNeko.Infrastructure.PostgresMigrations/
RUN dotnet restore src/TypingNeko.App/TypingNeko.App.csproj

COPY src/ src/
RUN dotnet publish src/TypingNeko.App/TypingNeko.App.csproj --configuration Release --output /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

RUN apt-get update && apt-get install -y --no-install-recommends \
    ca-certificates \
    libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["sh", "-c", "exec dotnet TypingNeko.App.dll --urls http://0.0.0.0:${PORT:-8080}"]
