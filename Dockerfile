# .NET API Dockerfile with SDK for EF Tools
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["MatchPlatformApi.csproj", "."]
RUN dotnet restore "./MatchPlatformApi.csproj"
COPY . .
WORKDIR "/src/."
RUN dotnet build "./MatchPlatformApi.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./MatchPlatformApi.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# 使用 SDK 作為最終階段，這樣就包含了所有開發工具
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS final
WORKDIR /app

# 安裝 EF Tools
RUN dotnet tool install --global dotnet-ef --version 9.0.10
ENV PATH="$PATH:/root/.dotnet/tools"

# 複製所有源碼文件（保留完整項目結構）
COPY . .

# 恢復依賴項
RUN dotnet restore "MatchPlatformApi.csproj"

# 建置項目
RUN dotnet build "MatchPlatformApi.csproj" -c Release -o /app/build

ENTRYPOINT ["dotnet", "run", "--project", "MatchPlatformApi.csproj"]
