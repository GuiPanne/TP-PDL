FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Backend/LaTournante.sln Backend/
COPY Api/LaTournante.Api.csproj Api/
WORKDIR /src/Backend
RUN dotnet restore LaTournante.sln

COPY Api/ ../Api/
RUN dotnet publish ../Api/LaTournante.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./

EXPOSE 8080
ENTRYPOINT ["dotnet", "LaTournante.Api.dll"]
