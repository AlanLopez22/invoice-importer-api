# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy central build/package props first (required for Central Package Management)
COPY ["Directory.Build.props", "."]
COPY ["Directory.Packages.props", "."]
COPY ["global.json", "."]

# Copy solution and all project files for restore
COPY ["InvoiceImporter.slnx", "."]
COPY ["src/InvoiceImporter.Api/InvoiceImporter.Api.csproj", "src/InvoiceImporter.Api/"]
COPY ["src/InvoiceImporter.Domain/InvoiceImporter.Domain.csproj", "src/InvoiceImporter.Domain/"]
COPY ["src/InvoiceImporter.SharedKernel/InvoiceImporter.SharedKernel.csproj", "src/InvoiceImporter.SharedKernel/"]
COPY ["src/InvoiceImporter.Data/InvoiceImporter.Data.csproj", "src/InvoiceImporter.Data/"]
COPY ["src/InvoiceImporter.Features/InvoiceImporter.Features.csproj", "src/InvoiceImporter.Features/"]
COPY ["src/InvoiceImporter.Notification/InvoiceImporter.Notification.csproj", "src/InvoiceImporter.Notification/"]
COPY ["src/InvoiceImporter.Storage/InvoiceImporter.Storage.csproj", "src/InvoiceImporter.Storage/"]
COPY ["tests/InvoiceImporter.Tests/InvoiceImporter.Tests.csproj", "tests/InvoiceImporter.Tests/"]
RUN dotnet restore "InvoiceImporter.slnx"

COPY . .
RUN dotnet build "InvoiceImporter.slnx" -c $BUILD_CONFIGURATION --no-restore

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "src/InvoiceImporter.Api/InvoiceImporter.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false --no-build

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "InvoiceImporter.Api.dll"]
