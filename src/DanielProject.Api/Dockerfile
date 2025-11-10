# Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copie o conteúdo da pasta src local diretamente para /src
COPY ./src/ .

WORKDIR /src/DanielProject.Api
RUN dotnet restore
RUN dotnet publish -c Release -o /out

# Runtime (Linux + Kestrel)
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /out .
VOLUME ["/app/storage"]

ENTRYPOINT ["dotnet", "DanielProject.Api.dll"]
