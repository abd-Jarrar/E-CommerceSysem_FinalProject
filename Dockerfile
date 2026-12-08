FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project files first so restore is cached
COPY src/E-Commerce.Domain/E-Commerce.Domain.csproj src/E-Commerce.Domain/
COPY src/E-Commerce.Application/E-Commerce.Application.csproj src/E-Commerce.Application/
COPY src/E-Commerce.Infrastructure/E-Commerce.Infrastructure.csproj src/E-Commerce.Infrastructure/
COPY src/E-Commerce.Api/E-Commerce.Api.csproj src/E-Commerce.Api/
RUN dotnet restore src/E-Commerce.Api/E-Commerce.Api.csproj

# Copy the rest of the source and publish
COPY src/ src/
RUN dotnet publish src/E-Commerce.Api/E-Commerce.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=5046
EXPOSE 5046
ENTRYPOINT ["dotnet", "E-Commerce.Api.dll"]