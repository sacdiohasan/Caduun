# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["caduun_hotel/caduun_hotel.csproj", "caduun_hotel/"]
RUN dotnet restore "caduun_hotel/caduun_hotel.csproj"

COPY . .
WORKDIR "/src/caduun_hotel"
RUN dotnet publish "caduun_hotel.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime Stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

ENTRYPOINT ["dotnet", "caduun_hotel.dll"]
