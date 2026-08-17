FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY YouTubeClone.sln ./
COPY src/YouTubeClone.Domain/YouTubeClone.Domain.csproj src/YouTubeClone.Domain/
COPY src/YouTubeClone.Application/YouTubeClone.Application.csproj src/YouTubeClone.Application/
COPY src/YouTubeClone.Infrastructure/YouTubeClone.Infrastructure.csproj src/YouTubeClone.Infrastructure/
COPY src/YouTubeClone.Api/YouTubeClone.Api.csproj src/YouTubeClone.Api/
RUN dotnet restore src/YouTubeClone.Api/YouTubeClone.Api.csproj
COPY src/ src/
RUN dotnet publish src/YouTubeClone.Api/YouTubeClone.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "YouTubeClone.Api.dll"]
