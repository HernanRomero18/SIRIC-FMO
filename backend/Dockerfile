FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY IncidenciasFmo.Api.csproj ./
RUN dotnet restore IncidenciasFmo.Api.csproj

COPY . ./
RUN dotnet publish IncidenciasFmo.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
RUN mkdir -p /app/uploads
COPY --from=build /app/publish ./

EXPOSE 8080
ENTRYPOINT ["dotnet", "IncidenciasFmo.Api.dll"]
