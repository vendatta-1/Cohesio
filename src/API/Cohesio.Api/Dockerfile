# Stage 1: Build & Publish (.NET 10 SDK)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and project files first for Docker layer caching
COPY Cohesio.slnx ./
COPY src/BuildingBlocks/Cohesio.BuildingBlocks.Domain/Cohesio.BuildingBlocks.Domain.csproj src/BuildingBlocks/Cohesio.BuildingBlocks.Domain/
COPY src/BuildingBlocks/Cohesio.BuildingBlocks.Application/Cohesio.BuildingBlocks.Application.csproj src/BuildingBlocks/Cohesio.BuildingBlocks.Application/
COPY src/BuildingBlocks/Cohesio.BuildingBlocks.Infrastructure/Cohesio.BuildingBlocks.Infrastructure.csproj src/BuildingBlocks/Cohesio.BuildingBlocks.Infrastructure/
COPY src/BuildingBlocks/Cohesio.BuildingBlocks.Presentation/Cohesio.BuildingBlocks.Presentation.csproj src/BuildingBlocks/Cohesio.BuildingBlocks.Presentation/
COPY src/IAM/Cohesio.IAM.Domain/Cohesio.IAM.Domain.csproj src/IAM/Cohesio.IAM.Domain/
COPY src/IAM/Cohesio.IAM.Application/Cohesio.IAM.Application.csproj src/IAM/Cohesio.IAM.Application/
COPY src/IAM/Cohesio.IAM.Infrastructure/Cohesio.IAM.Infrastructure.csproj src/IAM/Cohesio.IAM.Infrastructure/
COPY src/IAM/Cohesio.IAM.Presentation/Cohesio.IAM.Presentation.csproj src/IAM/Cohesio.IAM.Presentation/
COPY src/API/Cohesio.Api/Cohesio.Api.csproj src/API/Cohesio.Api/

RUN dotnet restore src/API/Cohesio.Api/Cohesio.Api.csproj

COPY src/ src/
RUN dotnet publish src/API/Cohesio.Api/Cohesio.Api.csproj -c Release -o /app/publish --no-restore

# Stage 2: Minimal non-root .NET 10 ASP.NET Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish ./
RUN mkdir -p /app/logs && chown -R $APP_UID:$APP_UID /app/logs
USER $APP_UID

ENTRYPOINT ["dotnet", "Cohesio.Api.dll"]
