# Dangl.SchneidControl

This is an app that allows you to visualize and control a Schneid MR12 district heating controller. It connects via ModBus TCP to the unit and optionally allows data logging.

It's available on DockerHub: <https://hub.docker.com/r/dangl/dangl-schneid-control>

## Security and network deployment

The application can read operational data and change controller setpoints and modes. Never expose the application directly to the internet. The Modbus/TCP connection should also remain on a private, firewalled network.

The container runs as an unprivileged user and listens on port `8080`. Publish it only on a loopback or management interface unless a TLS reverse proxy is placed in front of it:

```sh
docker run --rm \
  -e SchneidModbusIpAddress=192.0.2.10 \
  -e SchneidModbusTcpPort=502 \
  -p 127.0.0.1:8080:8080 \
  dangl/dangl-schneid-control:latest
```

For a TLS reverse proxy, publish the container only to loopback or to a private container network consumed by the proxy. Terminate HTTPS at the trusted proxy and configure forwarded headers to trust only that proxy. Do not trust forwarded headers from arbitrary clients. The proxy should require authentication consistently if the application-level authentication is intentionally disabled.

Authentication cookies use ASP.NET Core data-protection keys. Mount `/home/schneid/.aspnet` as persistent storage in containerized deployments to preserve session-key validity across image replacement or restart:

```sh
docker run --rm \
  -v schneid-control-keys:/home/schneid/.aspnet \
  ... \
  -p 127.0.0.1:8080:8080 \
  dangl/dangl-schneid-control:latest
```

When `DatabaseLoggingFilePath` is configured, its directory must be writable by UID/GID `10001` and should be mounted from persistent storage. Do not expose the container's Modbus network through the same internet-facing ingress.

## Configuration

To run the Docker container, you need to specify these environment variables:

| Name                      | Required | Description                                                                                           |
| ------------------------- | -------- | ----------------------------------------------------------------------------------------------------- |
| `SchneidModbusIpAddress`  | Yes      | The IP address of the Schneid controller.                                                             |
| `SchneidModbusTcpPort`    | Yes      | The port of the Schneid controller.                                                                   |
| `DatabaseLoggingFilePath` | No       | An optional file path for data logging. An SQLite database will be created and managed automatically. |

If no value for `DatabaseLoggingFilePath` is given, then no data will be logged.

## Authentication and authorization

Authentication is enabled by default and must be configured with the standard OpenID Connect client registration of the deployment:

| Name                              | Required | Description                                                                 |
| --------------------------------- | -------- | --------------------------------------------------------------------------- |
| `Authentication__Authority`       | Yes      | The HTTPS OpenID Connect authority.                                         |
| `Authentication__ClientId`        | Yes      | The registered OIDC client ID.                                              |
| `Authentication__ClientSecret`    | Yes      | The registered OIDC client secret.                                          |
| `Authentication__AccessClaimType` | No       | Access claim type; defaults to `schneid_control_access`.                    |
| `Authentication__JwtAccessClaimType` | No    | Service-client claim type; defaults to `client_schneid_control_access`.    |
| `Authentication__ReadClaimValue`  | No       | Read-only value; defaults to `read`.                                        |
| `Authentication__WriteClaimValue` | No       | Read/write value; defaults to `read-write`.                                |
| `Authentication__Scopes__0`       | No       | Repeat for configured OIDC scopes; defaults to `openid` and `profile`.     |
| `Authentication__JwtEnabled`      | No       | Enables JWT bearer authentication for service clients; defaults to `false`. |
| `Authentication__JwtAudience`     | JWT only | Required when JWT bearer authentication is enabled.                         |
| `Authentication__ApiAudience`     | No       | Validates and imports application claims from the BFF access token.          |
| `Authentication__Enabled`         | No       | Must be explicitly set to `false` to disable all application authorization. |

The configured claim can be included in the authenticated user's ID token or OIDC user-info response. Dangl.Identity API scopes emit such claims in access tokens; configure `Authentication__Scopes__2=schneid_control` and `Authentication__ApiAudience=schneid_control` to validate that access token and copy only `schneid_control_access` into the server-side cookie. The access token itself is not exposed to the browser. `read` grants access to every read endpoint, while `read-write` grants every read and write endpoint. For JWT clients, Dangl.Identity prefixes client claims with `client_`, so the default service-client claim type is `client_schneid_control_access`. The application does not synchronize users or persist identity data.

When authentication is enabled, the browser login endpoint is `/identity/login` and the OIDC callback path is `/signin-oidc`. The identity provider must register the login callback URL for every deployment. The bundled Angular application obtains its current permissions and an antiforgery token from `/identity/session`. Unsafe requests use the `X-CSRF-TOKEN` header, while bearer-token requests are exempt from cookie antiforgery validation. Logout is a same-origin antiforgery-protected form submission that clears only the SchneidControl cookie and returns to the application; the Dangl.Identity SSO session remains active for one-click sign-in.

Disabling authentication is intended only for a strictly isolated management network. The application, controller Modbus interface, and exposed Docker port should not otherwise be reachable by untrusted clients.

## Features

### Data Visualization

The transfer station card shows the selected mode separately from the actual operating state, with secondary supply temperature versus target and primary return temperature versus limit.

![Data Visualization](./docs/images/visualization.png)

### Control

The upper buffer temperature control sets a minimum target. The controller can request a higher temperature based on heat demand.

![Control](./docs/images/configuration.png)

### Data Logging & Export

![Data Logging](./docs/images/data_logging.png)

Log data can optionally be exported to Excel or CSV.

Older logs may show heating circuit 1's pump state under both circuit labels. The fix applies to new samples only; earlier circuit 2 pump readings cannot be recovered from those logs.
