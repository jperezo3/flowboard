# syntax=docker/dockerfile:1

# ---- Build: compile and publish with the .NET 10 SDK ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the dependency layer is cached between builds.
COPY Directory.Build.props ./
COPY src/FlowBoard.Domain/FlowBoard.Domain.csproj src/FlowBoard.Domain/
COPY src/FlowBoard.Application/FlowBoard.Application.csproj src/FlowBoard.Application/
COPY src/FlowBoard.Infrastructure/FlowBoard.Infrastructure.csproj src/FlowBoard.Infrastructure/
COPY src/FlowBoard.Api/FlowBoard.Api.csproj src/FlowBoard.Api/
RUN dotnet restore src/FlowBoard.Api/FlowBoard.Api.csproj

COPY src/ src/
RUN dotnet publish src/FlowBoard.Api/FlowBoard.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---- Runtime: only the published output on the lighter ASP.NET image ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Default port; Render overrides it with PORT, which Program.cs reads.
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .

# Non-root user that ships with the official .NET images.
USER $APP_UID

ENTRYPOINT ["dotnet", "FlowBoard.Api.dll"]
