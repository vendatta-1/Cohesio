
#!/usr/bin/env bash
set -euo pipefail

cd "$(git rev-parse --show-toplevel)"

# --------------------------------------------------
# 1. SDK verification
# --------------------------------------------------

SDK_VERSION="$(dotnet --version)"

if [[ "$SDK_VERSION" != 10.* ]]; then
    echo "ERROR: .NET 10 is required. Found: $SDK_VERSION"
    exit 1
fi

echo "Using .NET SDK: $SDK_VERSION"

if [[ ! -f global.json ]]; then
    echo "ERROR: global.json is missing."
    exit 1
fi

# --------------------------------------------------
# 2. Solution
# --------------------------------------------------

dotnet new sln \
    --name Cohesio \
    --format slnx

# --------------------------------------------------
# 3. Project creation helpers
# --------------------------------------------------

create_library() {
    dotnet new classlib \
        --name "$1" \
        --output "$2" \
        --framework net10.0
}

create_test() {
    dotnet new xunit \
        --name "$1" \
        --output "$2" \
        --framework net10.0
}

# --------------------------------------------------
# 4. BuildingBlocks libraries
# --------------------------------------------------

create_library Cohesio.BuildingBlocks.Domain \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Domain

create_library Cohesio.BuildingBlocks.Application \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Application

create_library Cohesio.BuildingBlocks.Infrastructure \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Infrastructure

create_library Cohesio.BuildingBlocks.Presentation \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Presentation

# --------------------------------------------------
# 5. BuildingBlocks tests
# --------------------------------------------------

create_test Cohesio.BuildingBlocks.Domain.Tests \
    tests/BuildingBlocks/Cohesio.BuildingBlocks.Domain.Tests

create_test Cohesio.BuildingBlocks.Application.Tests \
    tests/BuildingBlocks/Cohesio.BuildingBlocks.Application.Tests

create_test Cohesio.BuildingBlocks.Infrastructure.Tests \
    tests/BuildingBlocks/Cohesio.BuildingBlocks.Infrastructure.Tests

create_test Cohesio.BuildingBlocks.Presentation.Tests \
    tests/BuildingBlocks/Cohesio.BuildingBlocks.Presentation.Tests

create_test Cohesio.BuildingBlocks.Architecture.Tests \
    tests/BuildingBlocks/Cohesio.BuildingBlocks.Architecture.Tests

# --------------------------------------------------
# 6. BuildingBlocks dependencies
# --------------------------------------------------

dotnet add \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Application/Cohesio.BuildingBlocks.Application.csproj \
    reference \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Domain/Cohesio.BuildingBlocks.Domain.csproj

dotnet add \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Infrastructure/Cohesio.BuildingBlocks.Infrastructure.csproj \
    reference \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Domain/Cohesio.BuildingBlocks.Domain.csproj \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Application/Cohesio.BuildingBlocks.Application.csproj

dotnet add \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Presentation/Cohesio.BuildingBlocks.Presentation.csproj \
    reference \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Application/Cohesio.BuildingBlocks.Application.csproj

# --------------------------------------------------
# 7. Unit test dependencies
# --------------------------------------------------

dotnet add \
    tests/BuildingBlocks/Cohesio.BuildingBlocks.Domain.Tests/Cohesio.BuildingBlocks.Domain.Tests.csproj \
    reference \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Domain/Cohesio.BuildingBlocks.Domain.csproj

dotnet add \
    tests/BuildingBlocks/Cohesio.BuildingBlocks.Application.Tests/Cohesio.BuildingBlocks.Application.Tests.csproj \
    reference \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Application/Cohesio.BuildingBlocks.Application.csproj

dotnet add \
    tests/BuildingBlocks/Cohesio.BuildingBlocks.Infrastructure.Tests/Cohesio.BuildingBlocks.Infrastructure.Tests.csproj \
    reference \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Infrastructure/Cohesio.BuildingBlocks.Infrastructure.csproj

dotnet add \
    tests/BuildingBlocks/Cohesio.BuildingBlocks.Presentation.Tests/Cohesio.BuildingBlocks.Presentation.Tests.csproj \
    reference \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Presentation/Cohesio.BuildingBlocks.Presentation.csproj

dotnet add \
    tests/BuildingBlocks/Cohesio.BuildingBlocks.Architecture.Tests/Cohesio.BuildingBlocks.Architecture.Tests.csproj \
    reference \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Domain/Cohesio.BuildingBlocks.Domain.csproj \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Application/Cohesio.BuildingBlocks.Application.csproj \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Infrastructure/Cohesio.BuildingBlocks.Infrastructure.csproj \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Presentation/Cohesio.BuildingBlocks.Presentation.csproj

# --------------------------------------------------
# 8. Add projects to solution
# --------------------------------------------------

dotnet sln Cohesio.slnx add \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Domain/Cohesio.BuildingBlocks.Domain.csproj \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Application/Cohesio.BuildingBlocks.Application.csproj \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Infrastructure/Cohesio.BuildingBlocks.Infrastructure.csproj \
    src/BuildingBlocks/Cohesio.BuildingBlocks.Presentation/Cohesio.BuildingBlocks.Presentation.csproj \
    tests/BuildingBlocks/Cohesio.BuildingBlocks.Domain.Tests/Cohesio.BuildingBlocks.Domain.Tests.csproj \
    tests/BuildingBlocks/Cohesio.BuildingBlocks.Application.Tests/Cohesio.BuildingBlocks.Application.Tests.csproj \
    tests/BuildingBlocks/Cohesio.BuildingBlocks.Infrastructure.Tests/Cohesio.BuildingBlocks.Infrastructure.Tests.csproj \
    tests/BuildingBlocks/Cohesio.BuildingBlocks.Presentation.Tests/Cohesio.BuildingBlocks.Presentation.Tests.csproj \
    tests/BuildingBlocks/Cohesio.BuildingBlocks.Architecture.Tests/Cohesio.BuildingBlocks.Architecture.Tests.csproj

# --------------------------------------------------
# 9. Restore and build
# --------------------------------------------------

dotnet restore Cohesio.slnx

dotnet build Cohesio.slnx --no-restore

echo "BuildingBlocks scaffold created successfully."
