# Base runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

# Build image
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release

# AWS credentials as build args
ARG AWS_ACCESS_KEY_ID
ARG AWS_SECRET_ACCESS_KEY
ARG AWS_REGION=eu-west-3
WORKDIR /src

# Configure AWS CLI
RUN aws configure set aws_access_key_id $AWS_ACCESS_KEY_ID \
    && aws configure set aws_secret_access_key $AWS_SECRET_ACCESS_KEY \
    && aws configure set region $AWS_REGION

# Copy only project files first for cache
COPY ["Directory.Build.props", "./"]
COPY ["ApprovalService.Api/ApprovalService.Api.csproj", "ApprovalService.Api/"]
COPY ["ApprovalService.Application/ApprovalService.Application.csproj", "ApprovalService.Application/"]
COPY ["ApprovalService.Domain/ApprovalService.Domain.csproj", "ApprovalService.Domain/"]
COPY ["ApprovalService.Infrastructure/ApprovalService.Infrastructure.csproj", "ApprovalService.Infrastructure/"]
COPY ["ApprovalService.Contracts/ApprovalService.Contracts.csproj", "ApprovalService.Contracts/"]

# Login to CodeArtifact (generates fresh token for dotnet)
RUN aws codeartifact login --tool dotnet \
    --repository dotnet-packages \
    --domain paymentgateway-domain \
    --domain-owner 355615052648

# Restore projects individually
RUN dotnet restore "ApprovalService.Contracts/ApprovalService.Contracts.csproj" \
 && dotnet restore "ApprovalService.Domain/ApprovalService.Domain.csproj" \
 && dotnet restore "ApprovalService.Application/ApprovalService.Application.csproj" \
 && dotnet restore "ApprovalService.Infrastructure/ApprovalService.Infrastructure.csproj" \
 && dotnet restore "ApprovalService.Api/ApprovalService.Api.csproj"

# Copy full source after restore
COPY . .

WORKDIR "/src/ApprovalService.Api"

# Build API project
RUN dotnet build "ApprovalService.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build --no-restore

# Publish API project
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "ApprovalService.Api.csproj" \
    -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false --no-restore

# Final runtime image
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ApprovalService.Api.dll"]