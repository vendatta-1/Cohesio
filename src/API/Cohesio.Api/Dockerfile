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

COPY src/Tenancy/Cohesio.Tenancy.Domain/Cohesio.Tenancy.Domain.csproj src/Tenancy/Cohesio.Tenancy.Domain/
COPY src/Tenancy/Cohesio.Tenancy.Application/Cohesio.Tenancy.Application.csproj src/Tenancy/Cohesio.Tenancy.Application/
COPY src/Tenancy/Cohesio.Tenancy.Infrastructure/Cohesio.Tenancy.Infrastructure.csproj src/Tenancy/Cohesio.Tenancy.Infrastructure/
COPY src/Tenancy/Cohesio.Tenancy.Presentation/Cohesio.Tenancy.Presentation.csproj src/Tenancy/Cohesio.Tenancy.Presentation/

COPY src/Billing/Cohesio.Billing.Domain/Cohesio.Billing.Domain.csproj src/Billing/Cohesio.Billing.Domain/
COPY src/Billing/Cohesio.Billing.Application/Cohesio.Billing.Application.csproj src/Billing/Cohesio.Billing.Application/
COPY src/Billing/Cohesio.Billing.Infrastructure/Cohesio.Billing.Infrastructure.csproj src/Billing/Cohesio.Billing.Infrastructure/
COPY src/Billing/Cohesio.Billing.Presentation/Cohesio.Billing.Presentation.csproj src/Billing/Cohesio.Billing.Presentation/

COPY src/People/Cohesio.People.Domain/Cohesio.People.Domain.csproj src/People/Cohesio.People.Domain/
COPY src/People/Cohesio.People.Application/Cohesio.People.Application.csproj src/People/Cohesio.People.Application/
COPY src/People/Cohesio.People.Infrastructure/Cohesio.People.Infrastructure.csproj src/People/Cohesio.People.Infrastructure/
COPY src/People/Cohesio.People.Presentation/Cohesio.People.Presentation.csproj src/People/Cohesio.People.Presentation/

COPY src/Catalog/Cohesio.Catalog.Domain/Cohesio.Catalog.Domain.csproj src/Catalog/Cohesio.Catalog.Domain/
COPY src/Catalog/Cohesio.Catalog.Application/Cohesio.Catalog.Application.csproj src/Catalog/Cohesio.Catalog.Application/
COPY src/Catalog/Cohesio.Catalog.Infrastructure/Cohesio.Catalog.Infrastructure.csproj src/Catalog/Cohesio.Catalog.Infrastructure/
COPY src/Catalog/Cohesio.Catalog.Presentation/Cohesio.Catalog.Presentation.csproj src/Catalog/Cohesio.Catalog.Presentation/

COPY src/Offerings/Cohesio.Offerings.Domain/Cohesio.Offerings.Domain.csproj src/Offerings/Cohesio.Offerings.Domain/
COPY src/Offerings/Cohesio.Offerings.Application/Cohesio.Offerings.Application.csproj src/Offerings/Cohesio.Offerings.Application/
COPY src/Offerings/Cohesio.Offerings.Infrastructure/Cohesio.Offerings.Infrastructure.csproj src/Offerings/Cohesio.Offerings.Infrastructure/
COPY src/Offerings/Cohesio.Offerings.Presentation/Cohesio.Offerings.Presentation.csproj src/Offerings/Cohesio.Offerings.Presentation/

COPY src/Learning/Cohesio.Learning.Domain/Cohesio.Learning.Domain.csproj src/Learning/Cohesio.Learning.Domain/
COPY src/Learning/Cohesio.Learning.Application/Cohesio.Learning.Application.csproj src/Learning/Cohesio.Learning.Application/
COPY src/Learning/Cohesio.Learning.Infrastructure/Cohesio.Learning.Infrastructure.csproj src/Learning/Cohesio.Learning.Infrastructure/
COPY src/Learning/Cohesio.Learning.Presentation/Cohesio.Learning.Presentation.csproj src/Learning/Cohesio.Learning.Presentation/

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
