# Dangl.SchneidControl

This is an app that allows you to visualize and control a Schneid MR12 district heating controller. It connects via ModBus TCP to the unit and optionally allows data logging.

It's available on DockerHub: <https://hub.docker.com/r/dangl/dangl-schneid-control>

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
| `Authentication__ReadClaimValue`  | No       | Read-only value; defaults to `read`.                                        |
| `Authentication__WriteClaimValue` | No       | Read/write value; defaults to `read-write`.                                |
| `Authentication__Scopes__0`       | No       | Repeat for configured OIDC scopes; defaults to `openid` and `profile`.     |
| `Authentication__JwtEnabled`      | No       | Enables JWT bearer authentication for service clients; defaults to `false`. |
| `Authentication__JwtAudience`     | JWT only | Required when JWT bearer authentication is enabled.                         |
| `Authentication__ApiAudience`     | No       | Validates and imports application claims from the BFF access token.          |
| `Authentication__Enabled`         | No       | Must be explicitly set to `false` to disable all application authorization. |

The configured claim can be included in the authenticated user's ID token or OIDC user-info response. Dangl.Identity API scopes emit such claims in access tokens; configure `Authentication__Scopes__2=schneid_control` and `Authentication__ApiAudience=schneid_control` to validate that access token and copy only `schneid_control_access` into the server-side cookie. The access token itself is not exposed to the browser. `read` grants access to every read endpoint, while `read-write` grants every read and write endpoint. For JWT clients, the access token must carry the same configured claim. The application does not synchronize users or persist identity data.

When authentication is enabled, the browser login endpoint is `/identity/login` and the OIDC callback path is `/signin-oidc`. The identity provider must register the callback URL for every deployment. The bundled Angular application obtains its current permissions and an antiforgery token from `/identity/session`. Unsafe requests use the `X-CSRF-TOKEN` header, while bearer-token requests are exempt from cookie antiforgery validation.

Disabling authentication is intended only for a strictly isolated management network. The application, controller Modbus interface, and exposed Docker port should not otherwise be reachable by untrusted clients.

## Features

### Data Visualization

![Data Visualization](./docs/images/visualization.png)

### Control

![Control](./docs/images/configuration.png)

### Data Logging & Export

![Data Logging](./docs/images/data_logging.png)

Log data can optionally be exported to Excel or CSV.
