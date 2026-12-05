# Runs all tests and builds an HTML coverage report for the Services layer.
# Usage (from the repository root): ./scripts/coverage.ps1
dotnet test --collect:"XPlat Code Coverage" --results-directory TestResults

if (-not (Get-Command reportgenerator -ErrorAction SilentlyContinue)) {
    dotnet tool install --global dotnet-reportgenerator-globaltool
}

reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coveragereport -reporttypes:"Html;TextSummary" "-assemblyfilters:+PlateWise.Services"
Get-Content coveragereport/Summary.txt