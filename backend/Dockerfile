# Build context is the repository root: the API embeds the versioned SQL scripts from DB/.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /repo
COPY DB ./DB
COPY Server/SmartLiving.sln Server/Directory.Build.props ./Server/
COPY Server/src ./Server/src
COPY Server/tests ./Server/tests
WORKDIR /repo/Server
RUN dotnet restore SmartLiving.sln
RUN dotnet publish src/SmartLiving.Api/SmartLiving.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "SmartLiving.Api.dll"]
