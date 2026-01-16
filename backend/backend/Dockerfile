# syntax=docker/dockerfile:1.6

# ----------------------------
# Build Stage
# ----------------------------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy only project files first for better layer caching
COPY ./src/RehabCenter.Core/RehabCenter.Core.csproj ./src/RehabCenter.Core/
COPY ./src/RehabCenter.Application/RehabCenter.Application.csproj ./src/RehabCenter.Application/
COPY ./src/RehabCenter.Infrastructure/RehabCenter.Infrastructure.csproj ./src/RehabCenter.Infrastructure/
COPY ./src/RehabCenter.API/RehabCenter.API.csproj ./src/RehabCenter.API/
COPY ./global.json ./

# Restore dependencies with cache mount
RUN --mount=type=cache,target=/root/.nuget/packages \
    dotnet restore src/RehabCenter.API/RehabCenter.API.csproj -r linux-x64

# Copy remaining source files
COPY ./src ./src

# Build and publish
RUN --mount=type=cache,target=/root/.nuget/packages \
    dotnet publish src/RehabCenter.API/RehabCenter.API.csproj \
    -c Release \
    -r linux-x64 \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# ----------------------------
# Runtime Stage
# ----------------------------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Install curl for health checks
RUN apt-get update && \
    apt-get install -y --no-install-recommends curl && \
    rm -rf /var/lib/apt/lists/*

# Create non-root user
RUN groupadd -r appuser && useradd -r -g appuser appuser

# Copy published output
COPY --from=build /app/publish ./

# Set ownership
RUN chown -R appuser:appuser /app

# Switch to non-root user
USER appuser

# Expose port
EXPOSE 80
ENV ASPNETCORE_URLS=http://+:80

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=10s --retries=3 \
    CMD curl -f http://localhost:80/health || exit 1

ENTRYPOINT ["dotnet", "RehabCenter.API.dll"]


