FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/Demo.ElasticSearch.Web/Demo.ElasticSearch.Web.csproj -c Release -o /app/publish

FROM nginx:1.27-alpine
COPY src/Demo.ElasticSearch.Web/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html
EXPOSE 8080
