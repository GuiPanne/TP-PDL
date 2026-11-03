FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY LaTournante.sln ./
COPY LaTournante.Api/LaTournante.Api.csproj LaTournante.Api/
COPY LaTournante.Tests/LaTournante.Tests.csproj LaTournante.Tests/
RUN dotnet restore LaTournante.sln

COPY LaTournante.Api/ LaTournante.Api/
RUN dotnet publish LaTournante.Api/LaTournante.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./

EXPOSE 8080
ENTRYPOINT ["dotnet", "LaTournante.Api.dll"]
