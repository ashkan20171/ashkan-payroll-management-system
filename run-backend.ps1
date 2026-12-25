$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
dotnet restore .\AshkanPayroll.sln
dotnet run --project .\backend\src\AshkanPayroll.Api\AshkanPayroll.Api.csproj
