FROM https://microsoft.com AS build
WORKDIR /src
COPY . .
RUN dotnet publish -c Release -o /app/publish

FROM https://microsoft.com
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5280
ENTRYPOINT ["dotnet", "SafeRxGrid_Cloud_Server.dll"]
