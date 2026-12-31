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

## The blocklists

IpGuard does not maintain its own blocklists. It combines feeds published by others, and treats each feed according to what it contains and how much collateral damage blocking it could cause.

- **Spamhaus DROP and DROPv6 (Block, inbound + outbound)** — Published by the Spamhaus Project. DROP stands for \"Don't Route Or Peer\": these are netblocks that Spamhaus says are hijacked or otherwise under the control of cybercriminals, with no legitimate use expected from them. DROP covers IPv4 ranges and DROPv6 is the IPv6 equivalent. Because the listed ranges are not expected to host legitimate services, IpGuard blocks traffic to and from them in both directions. Note that Spamhaus offers this data free for non-commercial use; commercial use requires a licence from Spamhaus, so check its terms before using IpGuard commercially.
- **DShield top attackers (Block, inbound + outbound)** — Published by the SANS Internet Storm Center, based on its DShield network of sensors that report the attacks they receive. The feed lists the addresses currently seen attacking those sensors most heavily — the \"top attackers\". IpGuard blocks traffic to and from those addresses in both directions.
- **Emerging Threats compromised (Monitor, counted, not blocked)** — Published by Proofpoint as part of its Emerging Threats feeds. It lists hosts believed to be compromised (for example, infected and under an attacker's control). Such hosts can also be shared or reassigned, so blocking them outright risks false positives that cut off legitimate services. IpGuard therefore only monitors and counts matches from this feed; it never creates firewall rules for it.
- **Greek National Catalogue of malicious sites (Monitor, counted, not blocked)** — Published by Greece's National Cybersecurity Authority under Law 5086/2024, Article 4A. It catalogues malicious sites, notably phishing domains impersonating legitimate services. IpGuard monitors and counts matches from this catalogue only; it does not block them or create firewall rules for it.

### Why the tiers differ

The Block tier is reserved for high-confidence feeds whose entries are purpose-built for blocking: hijacked/cybercrime netblocks that should not be routed to or peered with at all (Spamhaus DROP/DROPv6), and addresses actively attacking sensor networks (DShield). For those, blocking both inbound connections from them and outbound connections to them protects against incoming attacks and against local software contacting hostile infrastructure. The Monitor tier covers feeds where a match is a useful warning but blocking would be too blunt — compromised hosts that may be shared or produce false positives (Emerging Threats), and a catalogue of malicious/phishing domains maintained for awareness (the Greek National Catalogue). Monitor matches are counted and shown so you can see the exposure, without risking breaking legitimate traffic.

## Install

Download the MSI from [Releases](../../releases) and run it. It installs the
`IpGuard` service (LocalSystem, automatic start) and the client under
`C:\Program Files\IpGuard`, with a desktop shortcut. Run the client as
administrator to change settings.

## Build from source

Requires the .NET 8 SDK and WiX 5.0.2 (`dotnet tool install --global wix --version 5.0.2`). WiX v6 and later require accepting the Open Source Maintenance Fee EULA.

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
