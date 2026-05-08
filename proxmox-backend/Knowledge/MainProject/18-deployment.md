# Deployment

## Introduction

The boilerplate includes a multi-stage Dockerfile for containerization and a GitLab CI/CD pipeline configuration for automated builds. This document covers the Docker build process, port configuration, CI/CD pipeline, and environment setup.

---

## Dockerfile

The Dockerfile uses a multi-stage build for an optimized production image:

```dockerfile
# Stage 1: Base runtime image
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 5144
ENV ASPNETCORE_URLS=http://+:5144

# Stage 2: Build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Configure internal NuGet feed
RUN dotnet nuget add source "https://nuget.pkg.github.com/{org}/index.json" \
    --name github \
    --username {username} \
    --password {token} \
    --store-password-in-clear-text

# Restore dependencies
COPY ["{project-name}.csproj", "."]
RUN dotnet restore "./{project-name}.csproj"

# Build
COPY . .
RUN dotnet build "./{project-name}.csproj" \
    -c $BUILD_CONFIGURATION -o /app/build

# Stage 3: Publish
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./{project-name}.csproj" \
    -c $BUILD_CONFIGURATION -o /app/publish \
    /p:UseAppHost=false

# Stage 4: Final image
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "{project-name}.dll"]
```

### Build Stages

| Stage     | Base Image          | Purpose                             |
| --------- | ------------------- | ----------------------------------- |
| `base`    | `dotnet/aspnet:9.0` | Minimal runtime (final image base)  |
| `build`   | `dotnet/sdk:9.0`    | Full SDK for building the project   |
| `publish` | `build`             | Produces optimized published output |
| `final`   | `base`              | Production-ready minimal image      |

### Important Notes

- **Port:** The application listens on port `5144`. Update `EXPOSE` and `ASPNETCORE_URLS` if needed.
- **NuGet Feed:** The build stage configures access to the Sindika internal NuGet feed. Update the credentials for your organization.
- **No AppHost:** `UseAppHost=false` to use framework-dependent deployment.

---

## Building the Docker Image

### Local Build

```bash
docker build -t myapp:latest .
```

### Multi-Architecture Build

```bash
docker buildx build --platform linux/amd64 -t myapp:latest .
```

### Running Locally

```bash
docker run -d \
    -p 5144:5144 \
    -e ASPNETCORE_ENVIRONMENT=Development \
    -e DatabaseSettings__PostgreSql__Host=host.docker.internal \
    -e DatabaseSettings__Redis__Server=host.docker.internal \
    myapp:latest
```

---

## GitLab CI/CD Pipeline

The `.gitlab-ci.yml` configures automated Docker builds:

```yaml
stages:
  - build-and-push

build-push:
  stage: build-and-push
  only:
    - develop
  tags:
    - docker
  script:
    - docker login $CI_REGISTRY -u $CI_REGISTRY_USER -p $CI_REGISTRY_PASSWORD
    - |
      docker buildx build --push \
          --platform linux/amd64 \
          -t $CI_REGISTRY_IMAGE:$CI_COMMIT_REF_NAME .
```

### Pipeline Behavior

| Trigger | Branch    | Action                                         |
| ------- | --------- | ---------------------------------------------- |
| Push    | `develop` | Build and push Docker image to GitLab registry |

### Image Tag

The image is tagged with the branch name (`$CI_COMMIT_REF_NAME`), e.g., `registry.gitlab.com/org/project:develop`.

### Extending the Pipeline

To add more stages (testing, staging, production):

```yaml
stages:
  - test
  - build-and-push
  - deploy

test:
  stage: test
  script:
    - dotnet test

deploy-staging:
  stage: deploy
  only:
    - staging
  script:
    -  # Deploy to staging environment
```

---

## Environment Configuration

### Configuration Precedence

```
1. appsettings.json          (base/default values)
2. appsettings.{Env}.json    (environment-specific overrides)
3. Environment Variables      (container-level / CI-injected)
4. Vault / Secret Manager     (runtime secret resolution)
```

### Required Environment Variables

| Variable                                 | Description                              |
| ---------------------------------------- | ---------------------------------------- |
| `ASPNETCORE_ENVIRONMENT`                 | `Development` / `Staging` / `Production` |
| `DatabaseSettings__PostgreSql__Host`     | PostgreSQL host                          |
| `DatabaseSettings__PostgreSql__Password` | PostgreSQL password                      |
| `DatabaseSettings__Redis__Server`        | Redis server address                     |
| `JwtSettings__SecretKey`                 | JWT signing secret                       |
| `SSOAuth__Keycloak__ClientId`            | Keycloak client ID                       |
| `SSOAuth__Keycloak__ClientSecret`        | Keycloak client secret                   |
| `StorageSettings__MinIO__AccessKey`      | Storage access key                       |
| `StorageSettings__MinIO__SecretKey`      | Storage secret key                       |

---

## .gitignore

The boilerplate ignores these files:

```
bin/
obj/
Migrations/
appsettings.Development.json
Properties/launchSettings.json
*.user
```

> **Note:** `Migrations/` is gitignored in the boilerplate template. For actual projects, migrations should typically be committed to version control. Remove `Migrations/` from `.gitignore` in production projects.
