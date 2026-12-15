# Stage 1: Build and publish
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files and restore dependencies
COPY ["CInvoice.Api/CInvoice.Api.csproj", "CInvoice.Api/"]
COPY ["CInvoice.Shared/CInvoice.Shared.csproj", "CInvoice.Shared/"]
RUN dotnet restore "CInvoice.Api/CInvoice.Api.csproj"

# Copy source code and publish
COPY CInvoice.Api/ CInvoice.Api/
COPY CInvoice.Shared/ CInvoice.Shared/
WORKDIR "/src/CInvoice.Api"
RUN dotnet publish "CInvoice.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CInvoice.Api.dll"]