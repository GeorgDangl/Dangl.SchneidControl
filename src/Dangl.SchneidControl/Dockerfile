FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
WORKDIR /app
EXPOSE 8080

FROM base AS final
RUN groupadd --gid 10001 schneid \
    && useradd --uid 10001 --gid 10001 --create-home --shell /usr/sbin/nologin schneid \
    && mkdir -p /app /home/schneid/.aspnet \
    && chown -R schneid:schneid /app /home/schneid
WORKDIR /app
COPY --chown=schneid:schneid . .
ENV ASPNETCORE_URLS=http://*:8080
ENV HOME=/home/schneid
USER schneid:schneid
ENTRYPOINT ["dotnet", "Dangl.SchneidControl.dll"]
