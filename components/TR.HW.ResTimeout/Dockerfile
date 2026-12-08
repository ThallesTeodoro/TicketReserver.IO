# Stage 1: Build & Publish
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /app

ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1

COPY TR.HW.ResTimeout.sln ./
COPY source/TR.HW.ResTimeout.Domain/TR.HW.ResTimeout.Domain.csproj source/TR.HW.ResTimeout.Domain/
COPY source/TR.HW.ResTimeout.Application/TR.HW.ResTimeout.Application.csproj source/TR.HW.ResTimeout.Application/
COPY source/TR.HW.ResTimeout.Infrastructure/TR.HW.ResTimeout.Infrastructure.csproj source/TR.HW.ResTimeout.Infrastructure/
COPY source/TR.HW.ResTimeout.Worker/TR.HW.ResTimeout.Worker.csproj source/TR.HW.ResTimeout.Worker/
COPY tests/TR.HW.ResTimeout.UnitTests/TR.HW.ResTimeout.UnitTests.csproj tests/TR.HW.ResTimeout.UnitTests/

RUN dotnet restore TR.HW.ResTimeout.sln

COPY . .
WORKDIR /app/source/TR.HW.ResTimeout.Worker
RUN dotnet publish -c Release -o /app/publish

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/runtime:10.0-preview AS runtime
WORKDIR /app

ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "TR.HW.ResTimeout.Worker.dll"]
