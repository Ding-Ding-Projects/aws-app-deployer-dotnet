# Status Hub BCL client

This directory contains a dependency or prerequisite-free C# client that targets both
`netstandard2.0` and `net8.0`. It uses only the base class library, bounded
UTF-8 JSON parsing, `HttpClient`, and the canonical private-emission guard.
The public API returns typed results instead of exposing transport exceptions or
credentials in bug or failure text.

## Unity and loose-source use

Unity projects that cannot consume the project file can copy the complete
source set listed in `StatusHubClient.csproj` into an assembly-definition-owned
folder. Keep every source file together, enable a compatible .NET Standard 2.0 API profile,
and do not add a JSON package: `StatusHubJson.cs` is the intentionally bounded
parser and serializer. Supply an `IStatusHubTransport` implementation when the
Unity runtime owns its HTTP stack. The client still requires the canonical
private-emission guard and preflight through a configured Node executable for
hub writes; when that boundary is unavailable, it returns a degraded typed
result and does not send an unvalidated payload.

## Verification

Build both target frameworks with:

```text
dotnet build StatusHubClient.csproj --nologo
```

The deterministic BCL contract executable is in `test/` and covers URL
credential rejection, health routing, exact clamping warnings, duplicate-key
rejection, and session-key sizing. It requires only the installed .NET SDK and
does not contact a live service.

## Configuration

The client has no built-in Status Hub address. Set `STATUS_HUB_URL` through the trusted process environment. Set `AGENT_INGEST_TOKEN`, `STATUS_HUB_PRIVATE_EMISSION_PREFLIGHT`, and `STATUS_HUB_PRIVATE_EMISSION_GUARD` there only when the process is authorized to write. Never save these values in application settings, files, or logs. If the endpoint, credential, or validation tools are missing, the client returns an explicit unavailable result and sends no write.
