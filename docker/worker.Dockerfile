FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY YouTubeClone.sln ./
COPY src/YouTubeClone.Domain/YouTubeClone.Domain.csproj src/YouTubeClone.Domain/
COPY src/YouTubeClone.Application/YouTubeClone.Application.csproj src/YouTubeClone.Application/
COPY src/YouTubeClone.Infrastructure/YouTubeClone.Infrastructure.csproj src/YouTubeClone.Infrastructure/
COPY src/YouTubeClone.Worker/YouTubeClone.Worker.csproj src/YouTubeClone.Worker/
RUN dotnet restore src/YouTubeClone.Worker/YouTubeClone.Worker.csproj
COPY src/ src/
RUN dotnet publish src/YouTubeClone.Worker/YouTubeClone.Worker.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "YouTubeClone.Worker.dll"]
