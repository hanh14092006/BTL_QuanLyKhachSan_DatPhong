# Giai đoạn 1: dùng SDK để biên dịch
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN --mount=type=cache,id=nuget,sharing=locked,target=/root/.nuget/packages dotnet publish API/API.csproj -c Release -o /app

# Giai đoạn 2: chỉ giữ runtime và file đã biên dịch (image nhỏ hơn)
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "API.dll"]
