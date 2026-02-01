FROM mcr.microsoft.com/dotnet/sdk:10.0
WORKDIR /src

COPY FastPixBff/FastPixBff.csproj FastPixBff/
COPY FastPixBff.Specs/FastPixBff.Specs.csproj FastPixBff.Specs/
RUN dotnet restore FastPixBff.Specs/FastPixBff.Specs.csproj

COPY FastPixBff/ FastPixBff/
COPY FastPixBff.Specs/ FastPixBff.Specs/

CMD ["dotnet", "test", "FastPixBff.Specs/FastPixBff.Specs.csproj", "-c", "Release"]
