FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore src/AshkanPayroll.Api/AshkanPayroll.Api.csproj
RUN dotnet publish src/AshkanPayroll.Api/AshkanPayroll.Api.csproj -c Release -o /app/publish /p:UseAppHost=false
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
RUN mkdir -p /app/App_Data/employee-documents && chown -R app:app /app
USER app
ENTRYPOINT ["dotnet", "AshkanPayroll.Api.dll"]
