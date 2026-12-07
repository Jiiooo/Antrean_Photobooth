# syntax=docker/dockerfile:1
# Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Antrean_Photobooth/Antrean_Photobooth.csproj Antrean_Photobooth/
RUN dotnet restore Antrean_Photobooth/Antrean_Photobooth.csproj
COPY Antrean_Photobooth/ Antrean_Photobooth/
RUN dotnet publish Antrean_Photobooth/Antrean_Photobooth.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production \
    PORT=8080 \
    DOTNET_RUNNING_IN_CONTAINER=true
COPY --from=build /app/publish .
# The aspnet:8.0 image ships a non-root "app" user (UID 1654).
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Antrean_Photobooth.dll"]
