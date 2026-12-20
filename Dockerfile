FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY SplitBillApp/SplitBill.slnx .
COPY SplitBill.Domain/SplitBill.Domain.csproj SplitBill.Domain/
COPY SplitBill.Application/SplitBill.Application.csproj SplitBill.Application/
COPY SplitBill.Infrastructure/SplitBill.Infrastructure.csproj SplitBill.Infrastructure/
COPY SplitBill.Api/SplitBill.Api.csproj SplitBill.Api/

RUN dotnet restore SplitBill.Api/SplitBill.Api.csproj

COPY . .
WORKDIR /src/SplitBill.Api
RUN dotnet publish SplitBill.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SplitBill.Api.dll"]

