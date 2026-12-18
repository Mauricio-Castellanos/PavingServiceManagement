# Optional hosting setup

This is a preparation guide for a future deployment. A running host and public URL are separate from the source repository.

## Build

The solution targets .NET 8. A host can build the included Dockerfile from the repository root. The runtime listens on port 8080. A non-container host can use `dotnet publish PavingServiceManagement.csproj -c Release -o ./publish` and start `dotnet PavingServiceManagement.dll` from the published output.

## Configure before opening the site

- Use one instance. Mount a persistent directory writable by the application user at `/data` in the container. For a different location, set `PavingDataPath`. Keep it outside the public web root. Back up the SQLite database and protect the sign-in keys.
- Set `ASPNETCORE_ENVIRONMENT` to `Production`. Start with an empty production directory. Reusing a Development database would retain its public demo passwords.
- Supply `Staff__Administrator__Email`, `Staff__Administrator__Password`, `Staff__Employee__Email` and `Staff__Employee__Password` through the host's secret manager before first startup. Use separate accounts with unique passwords. Existing accounts keep their passwords on restart. Never commit credentials.
- Use a public HTTPS endpoint. Set `HttpsAtProxy=true` only if a trusted proxy enforces HTTPS and the HTTP listener is private. The app requires secure login cookies outside Development.
- Permit outgoing HTTPS requests to `geocoding-api.open-meteo.com` and `api.open-meteo.com` for the forecast.

## Check the hosted result

Open the HTTPS URL in a private window. Confirm the home page, a fictional request, both staff sign-ins, job assignment and weather. Restart the host and check that the same request remains. Only give out a public site link after these checks pass.
