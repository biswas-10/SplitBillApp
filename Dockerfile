FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY SplitBillApp/SplitBill.slnx SplitBillApp/
COPY SplitBillApp/SplitBill.Domain/SplitBill.Domain.csproj SplitBillApp/SplitBill.Domain/
COPY SplitBillApp/SplitBill.Application/SplitBill.Application.csproj SplitBillApp/SplitBill.Application/
COPY SplitBillApp/SplitBill.Infrastructure/SplitBill.Infrastructure.csproj SplitBillApp/SplitBill.Infrastructure/
COPY SplitBillApp/SplitBill.Api/SplitBill.Api.csproj SplitBillApp/SplitBill.Api/

RUN dotnet restore SplitBillApp/SplitBill.Api/SplitBill.Api.csproj

COPY . .
WORKDIR /src/SplitBillApp/SplitBill.Api
RUN dotnet publish SplitBillApp/SplitBill.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SplitBill.Api.dll"]
