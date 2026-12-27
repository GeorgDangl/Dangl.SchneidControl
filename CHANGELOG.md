# Changelog

All notable changes to **Dangl.SchneidControl** are documented here.

## v1.1.0:
- Added secure-by-default OpenID Connect authentication for the Angular UI and read/write claim-based authorization
- Added optional JWT bearer authentication for service clients, including Dangl.Identity client-claim support
- Added login, logout, session handling, antiforgery protection and permission-aware controls to the UI
- Added audit logging for controller changes and heat-meter replacement modifications
- Prevented detailed Modbus exceptions from being returned to API clients
- Aligned the boiler target temperature limit at 70 °C across backend and frontend
- Updated the container to run as a non-root user on port 8080 and added security deployment guidance
- Added .NET and Angular test gates before Docker and release publishing in GitHub Actions
- Pinned patched `Microsoft.Bcl.Cryptography` and `YamlDotNet` versions
- Disabled production Swagger access and reduced anonymous status information to health state only

## v1.0.16:
- Updated the UI dependency for graphs and charts to the latest version

## v1.0.15:
- Fixed the frontend path, so the UI can actually be displayed again😀

## v1.0.14:
- Add option to set exchanged heat meters
- The backend was updated to .NET 9
- The frontend was updated to Angular v20

## v1.0.13:
- The frontend was updated to Angular v18
- Backend dependencies were updated

## v1.0.12:
- The backend was updated to .NET 8
- The frontend was updated to Angular v17
- The frontend can now display the actual consumption values for the total consumed energy

## v1.0.11:
- Fixed a bug where reducing entries for stats somtimes failed to include the latest entries

## v1.0.10:
- When getting power stats, outliers are now removed. Sometimes, the Modbus protocol gave errorenous readings of hundreds of thousands of watts of thermal power draw

## v1.0.9:
- Fixed getting stats for main advance temperature

## v1.0.8:
- When getting temperature stats, outliers are now removed. Sometimes, the Modbus protocol gave errorenous readings of multiple hundred negative degrees for e.g. the outside temperature

## v1.0.7:
- Updated the internal mapping of the heating circuits
- Added visualization for advance temperature of the heating circuits
- Added data logging for advance temperature of heat exchange station and heating circuits

## v1.0.6:
- The stats endpoint now returns a max of 1000 entries, which will be averaged if more are returned. This is to ensure smooth UI operations

## v1.0.5:
- Fixed a bug where the frontend would not translate times in stats to the correct local time

## v1.0.4:
- User time zone offset provided by the frontend to correctly show user-local data

## v1.0.3:
- Added status for buffer and boiler pumps
- Stats now use local time when displaying them or exporting them to Excel and CSV

## v1.0.2:
- Added a timeout when reading data from the controller unit

## v1.0.1
- Switch to `FluentModus` instead of `NModbus`

## v1.0.0:
- Initial release
