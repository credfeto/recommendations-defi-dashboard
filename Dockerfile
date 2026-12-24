# ICU source: Microsoft.Data.SqlClient refuses invariant globalization, and distroless cc ships no ICU
FROM docker.io/library/debian:trixie-slim@sha256:8aa5a7bf5a1955bddbe7d74fcdd0b91ab30e74362a8b73af672b0481b35b44a0 AS icu

RUN apt-get update \
    && apt-get install -y --no-install-recommends libicu76=76.1-4 \
    && mkdir /icu \
    && cp -a /usr/lib/*-linux-gnu/libicu*.so.76* /icu/ \
    && rm -rf /var/lib/apt/lists/*

# Debian 13 ships glibc 2.41: the native AOT binary must be linked on a build host whose glibc is not newer.
# The build-time self-test below fails the image build if it is.
FROM gcr.io/distroless/cc-debian13@sha256:d3060f1f46d2e4b2e11b5dfc1244df4402ec9f3e3cc2ecca5eae6bd1ee76890a

# ICU from the trixie stage (same Debian release as the base, so same glibc and libstdc++)
COPY --from=icu /icu/ /usr/lib/

WORKDIR /usr/src/app

# Bundle App Source
COPY Credfeto.Defi.Server .
COPY appsettings.json .

# Run as the uid/gid the Microsoft .NET images use; distroless would otherwise run as root
USER 1654:1654

# Fail the image build, rather than production, if the binary cannot load its native dependencies here.
# Exec form: the distroless image has no shell.
RUN ["/usr/src/app/Credfeto.Defi.Server", "--self-test"]

EXPOSE 8080
EXPOSE 8081
ENTRYPOINT [ "/usr/src/app/Credfeto.Defi.Server" ]

# Perform a healthcheck.  note that ECS ignores this, so this is for local development
HEALTHCHECK --interval=5s --timeout=2s --retries=3 --start-period=15s \
  CMD ["/usr/src/app/Credfeto.Defi.Server", "--health-check", "http://127.0.0.1:8080/ping"]
