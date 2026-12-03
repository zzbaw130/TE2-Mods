FROM mcr.microsoft.com/dotnet/runtime:10.0-noble
WORKDIR /app
COPY app/ ./
COPY NOTICE.txt ./NOTICE.txt
USER app
ENTRYPOINT ["dotnet", "TE2_LanServer.dll"]
