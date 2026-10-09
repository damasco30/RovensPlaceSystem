FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["RovensPlaceSystem.csproj", "./"]
RUN dotnet restore "RovensPlaceSystem.csproj"

COPY . .
RUN dotnet publish "RovensPlaceSystem.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENTRYPOINT ["/bin/sh", "-c", "dotnet RovensPlaceSystem.dll --urls http://0.0.0.0:${PORT:-10000}"]
