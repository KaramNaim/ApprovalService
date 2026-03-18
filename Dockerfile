FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
ARG CODEARTIFACT_TOKEN
WORKDIR /src

COPY ["Directory.Build.props", "./"]
COPY ["ApprovalService.Api/ApprovalService.Api.csproj", "ApprovalService.Api/"]
COPY ["ApprovalService.Application/ApprovalService.Application.csproj", "ApprovalService.Application/"]
COPY ["ApprovalService.Domain/ApprovalService.Domain.csproj", "ApprovalService.Domain/"]
COPY ["ApprovalService.Infrastructure/ApprovalService.Infrastructure.csproj", "ApprovalService.Infrastructure/"]
COPY ["ApprovalService.Contracts/ApprovalService.Contracts.csproj", "ApprovalService.Contracts/"]

RUN dotnet nuget add source \
    "https://paymentgateway-domain-355615052648.d.codeartifact.eu-west-3.amazonaws.com/nuget/dotnet-packages/v3/index.json" \
    --name codeartifact \
    --username aws \
    --password $CODEARTIFACT_TOKEN \
    --store-password-in-clear-text 

# Restore each project individually
RUN dotnet restore "ApprovalService.Contracts/ApprovalService.Contracts.csproj" \
 && dotnet restore "ApprovalService.Domain/ApprovalService.Domain.csproj" \
 && dotnet restore "ApprovalService.Application/ApprovalService.Application.csproj" \
 && dotnet restore "ApprovalService.Infrastructure/ApprovalService.Infrastructure.csproj" \
 && dotnet restore "ApprovalService.Api/ApprovalService.Api.csproj"

COPY . .
WORKDIR "/src/ApprovalService.Api"
RUN dotnet build "ApprovalService.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build --no-restore

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "ApprovalService.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false --no-restore

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ApprovalService.Api.dll"]
