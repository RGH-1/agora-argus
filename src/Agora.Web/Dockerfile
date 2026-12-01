FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files first so dependency restore remains cached when only source changes.
COPY ["src/Agora.Web/Agora.Web.csproj", "src/Agora.Web/"]
COPY ["src/Argus.Client/Argus.Client.csproj", "src/Argus.Client/"]
COPY ["src/Argus.Contracts/Argus.Contracts.csproj", "src/Argus.Contracts/"]
RUN dotnet restore "src/Agora.Web/Agora.Web.csproj"

COPY . .
RUN dotnet publish "src/Agora.Web/Agora.Web.csproj" -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Agora.Web.dll"]
