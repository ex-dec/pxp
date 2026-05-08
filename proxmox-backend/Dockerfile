FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 5144

ENV ASPNETCORE_URLS=http://+:5144

RUN apt-get update && \
    apt-get install -y --no-install-recommends \
    wget \
    gnupg2 \
    lsb-release \
    && wget --quiet -O - https://www.postgresql.org/media/keys/ACCC4CF8.asc | gpg --dearmor -o /etc/apt/trusted.gpg.d/postgresql.gpg \
    && echo "deb http://apt.postgresql.org/pub/repos/apt/ $(lsb_release -cs)-pgdg main" > /etc/apt/sources.list.d/pgdg.list \
    && apt-get update && \
    apt-get install -y --no-install-recommends \
    libgdiplus \
    libc6-dev \
    fonts-liberation \
    fonts-crosextra-carlito \
    fonts-crosextra-caladea \
    fontconfig \
    postgresql-client-17 \
    && ln -sf $(find /usr/lib -name "libdl.so.2" | head -1) /usr/lib/libdl.so \
    && fc-cache -fv \
    && apt-get clean && rm -rf /var/lib/apt/lists/* /var/cache/*

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG configuration=Release
WORKDIR /src
COPY ["ProxmoxProvisioner.API.csproj", "./"]
RUN dotnet restore "ProxmoxProvisioner.API.csproj"

COPY . .
RUN dotnet build "ProxmoxProvisioner.API.csproj" -c $configuration -o /app/build

FROM build AS publish
ARG configuration=Release
RUN dotnet publish "ProxmoxProvisioner.API.csproj" -c $configuration -o /app/publish /p:UseAppHost=false

FROM base AS final

ENV ASPNETCORE_ENVIRONMENT=Development

WORKDIR /app
COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "ProxmoxProvisioner.API.dll"]
