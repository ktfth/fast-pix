FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY FastPixBff/FastPixBff.csproj FastPixBff/
RUN dotnet restore FastPixBff/FastPixBff.csproj

COPY FastPixBff/ FastPixBff/
RUN dotnet publish FastPixBff/FastPixBff.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "FastPixBff.dll"]
