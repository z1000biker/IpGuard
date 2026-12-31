# IpGuard

Local IP blocklist guard for Windows 11. A Windows service downloads
well-known blocklists and blocks traffic **inbound and outbound** to listed
ranges through Windows Firewall rules. A bilingual Greek/English client
shows a protection rating, the feeds, and recent blocks.

![IpGuard client](docs/screenshot.png)

## What it blocks

| Feed | Level | Direction |
|---|---|---|
| Spamhaus DROP | Block | Inbound + Outbound |
| Spamhaus DROPv6 | Block | Inbound + Outbound |
| DShield top attackers | Block | Inbound + Outbound |
| Emerging Threats compromised | Monitor | counted, not blocked |
| Greek national catalogue of malicious sites | Monitor | counted, not blocked |

Monitor feeds never create firewall rules. Blocking starts only when you
enable it in the client; a fresh install runs in Monitor mode.

## Install

Download the MSI from [Releases](../../releases) and run it. It installs the
`IpGuard` service (LocalSystem, automatic start) and the client under
`C:\Program Files\IpGuard`, with a desktop shortcut. Run the client as
administrator to change settings.

## Build from source

Requires the .NET 8 SDK and WiX (`dotnet tool install --global wix`).

```
powershell -ExecutionPolicy Bypass -File installer\build-msi.ps1
```

## How it works

- The service refreshes feeds hourly, keeps last-known-good data on failure,
  and writes rules named `IpGuard-*` chunked by address family.
- The client talks to the service over a local named pipe using
  length-prefixed messages. No network listener is opened.
- State lives in `C:\ProgramData\IpGuard`. Uninstall removes the service;
  delete that folder and any `IpGuard-*` firewall rules for a full cleanup.

## Privacy

IpGuard sends nothing anywhere except feed downloads from the list
providers. Block counts stay on your machine.

## Licence

MIT. The blocklists themselves belong to their providers; Spamhaus data has
its own terms, and commercial use of Spamhaus data requires a Spamhaus
licence.

## Code signing

See [CODE_SIGNING_POLICY.md](CODE_SIGNING_POLICY.md).
