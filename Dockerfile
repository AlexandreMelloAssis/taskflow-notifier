# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY TaskFlow.Notifier.csproj ./
RUN dotnet restore TaskFlow.Notifier.csproj

COPY . .
RUN dotnet publish TaskFlow.Notifier.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "TaskFlow.Notifier.dll"]
