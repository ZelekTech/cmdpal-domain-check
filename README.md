# Domain Check for PowerToys Command Palette

A [PowerToys Command Palette](https://learn.microsoft.com/windows/powertoys/command-palette/overview) extension that looks up domain name availability from the Command Palette (`Win`+`Alt`+`Space`).

Type **`domain mybusiness`** or **`domain mybusiness.com`**, or open **Check domain** and type a name. Each candidate TLD is listed as **Available**, **Taken**, or **Unknown**.

## How it works

Lookups use **RDAP**, not WHOIS, and need **no API keys**.

1. The IANA DNS bootstrap file (`https://data.iana.org/rdap/dns.json`) is fetched and cached locally (24 hours).
2. The registry RDAP server for that TLD is queried in parallel: `{rdap-base}domain/{name}`.
3. HTTP **404** → **Available** (no domain object at the registry). HTTP **200** → **Taken**. Anything else, a timeout, or a TLD with no RDAP server → **Unknown**.

Requests use a 2.5s timeout, are debounced while you type (~280ms), and successful results are cached for two minutes. The User-Agent is `CmdPal.DomainCheck/1.0`; there is **no telemetry**. The only network calls are IANA bootstrap and registry RDAP.

**Premium or for-sale names can show as Taken.** RDAP reports whether the registry has a domain object, not list price or aftermarket status.

Default TLDs: `.com .net .org .co .io .us .biz .info .dev .app`. If you type a full domain, that name is checked first, then the same label on the other configured TLDs.

### Actions on a result

| Action | When |
| --- | --- |
| Copy domain | Always (context menu) |
| Open WHOIS / RDAP page | ICANN lookup (configurable) |
| Open registry RDAP | The exact RDAP URL that was queried |
| Open registrar search | Default: GoDaddy search URL (configurable) |
| Open Cloudflare Registrar | Context menu |
| Open website | Default action when **Taken** |

## Settings

From the command’s context menu, or Command Palette extension settings:

| Setting | Default |
| --- | --- |
| TLD list | `com, net, org, co, io, us, biz, info, dev, app` |
| Registrar search URL | `https://www.godaddy.com/domainsearch/find?domainToCheck={domain}` |
| WHOIS / RDAP page URL | `https://lookup.icann.org/en/lookup?q={domain}` |

Use `{domain}` as the placeholder. Separate TLDs with commas, spaces, or semicolons.

Optional: in Command Palette, assign the **Check domain** command a **direct alias** of `domain` so typing `domain ` jumps into the page. The fallback item appears for **`domain mybusiness`** on the home list (not for bare **`domain`**, which would duplicate the top-level page).

## Repository layout

```
DomainCheck.sln
DomainCheck.Core/          net8.0 lookup logic (no Windows APIs)
DomainCheck.Tests/         xUnit tests; run on Linux/macOS/Windows
DomainCheck/               Command Palette MSIX extension (Windows)
```

The host project follows the official [Create an extension](https://learn.microsoft.com/windows/powertoys/command-palette/creating-an-extension) template (`IExtension`, COM server, `com.microsoft.commandpalette` app extension, `JsonSettingsManager`, `DynamicListPage`, `FallbackCommandItem`). SDK package: **Microsoft.CommandPalette.Extensions 0.12.260812002**.

There are **no GitHub Actions / CI workflows**.

## Run the tests (any OS with .NET 8)

```powershell
dotnet test DomainCheck.Tests/DomainCheck.Tests.csproj
```

This does not build the WinAppSDK/MSIX project.

## Build and sideload on Windows

The packaged extension **must be built on Windows**. You need:

- Windows 11
- [PowerToys](https://learn.microsoft.com/windows/powertoys/install) with Command Palette
- [Visual Studio 2022](https://visualstudio.microsoft.com/) (17.13+) with:
  - .NET desktop development
  - Windows application development (WinUI, Windows App SDK)
  - Windows 11 SDK 10.0.26100
- .NET 10 SDK (the template targets `net10.0-windows10.0.26100.0`)
- **Developer Mode**: Settings → System → For developers → Developer Mode

### Deploy from Visual Studio (easiest)

1. Open `DomainCheck.sln`.
2. Set the configuration to **Debug** and the platform to **x64** (or **ARM64** on Arm PCs).
3. Select the launch profile **DomainCheck (Package)** — not Unpackaged.
4. **Build → Deploy DomainCheck** (a normal Build is not enough).
5. Open Command Palette (`Win`+`Alt`+`Space`), run **Reload Command Palette extensions**.
6. Run **Check domain**, or type `domain mybusiness`.

After code changes: Deploy again, then Reload.

### Sideload a Release MSIX (without Visual Studio Deploy)

1. Enable Developer Mode (required for sideloading).
2. Create a self-signed certificate whose subject matches `Package.appxmanifest` (`CN=CmdPal.DomainCheck`):

```powershell
$cert = New-SelfSignedCertificate `
  -Type Custom `
  -Subject "CN=CmdPal.DomainCheck" `
  -KeyUsage DigitalSignature `
  -FriendlyName "Domain Check (sideload)" `
  -CertStoreLocation "Cert:\CurrentUser\My" `
  -TextExtension @("2.5.29.37={text}1.3.6.1.5.5.7.3.3", "2.5.29.19={text}")

$pwd = ConvertTo-SecureString -String "DevOnly!" -Force -AsPlainText
Export-PfxCertificate -Cert $cert -FilePath .\DomainCheck.pfx -Password $pwd | Out-Null
Export-Certificate -Cert $cert -FilePath .\DomainCheck.cer | Out-Null

# Trust the cert so Windows will install the package
Import-Certificate -FilePath .\DomainCheck.cer -CertStoreLocation Cert:\CurrentUser\TrustedPeople
```

3. Build an MSIX (from the `DomainCheck` project directory):

```powershell
dotnet build --configuration Release -p:GenerateAppxPackageOnBuild=true -p:Platform=x64 -p:AppxPackageDir="AppPackages\x64\" -p:PackageCertificateKeyFile="..\DomainCheck.pfx" -p:PackageCertificatePassword="DevOnly!"
```

On Arm PCs, use `-p:Platform=ARM64` and `AppPackages\ARM64\`.

4. Install:

```powershell
Get-ChildItem -Recurse AppPackages -Filter *.msix | Select-Object -First 1 | ForEach-Object {
  Add-AppxPackage -Path $_.FullName
}
```

If `Add-AppxPackage` refuses an unsigned/untrusted package, confirm Developer Mode is on and the `.cer` is in **Trusted People**.

5. Reload Command Palette extensions as above.

To uninstall: `Get-AppxPackage *DomainCheck* | Remove-AppxPackage`.

## Publishing later

Official guides:

- [Publish Command Palette extensions](https://learn.microsoft.com/windows/powertoys/command-palette/publish-extension)
- [WinGet](https://learn.microsoft.com/windows/powertoys/command-palette/publish-extension-winget) (recommended for in-palette discovery)
- [Microsoft Store](https://learn.microsoft.com/windows/powertoys/command-palette/publish-extension-store)

**WinGet:** build x64 and ARM64 installers, put them on a GitHub Release, submit with `wingetcreate`, and add the tag `windows-commandpalette-extension` to every `.locale.*.yaml`. Declare a `Microsoft.WindowsAppRuntime` package dependency.

**Microsoft Store:** Partner Center → MSIX or PWA app → copy Package Identity Name / Publisher / PublisherDisplayName into `Package.appxmanifest` (and the `.csproj` identity properties). Build x64 and ARM64 MSIX files, `makeappx bundle` them, upload the `.msixbundle`. Individual developer registration is free.

This repository intentionally has no CI workflows, so you would run those packaging steps locally or in a runner you already pay for.

## What was verified in this checkout

- **Tested:** `dotnet test DomainCheck.Tests/DomainCheck.Tests.csproj` on Linux with .NET 8 — 47 tests passed (RDAP status mapping, query parsing, TLD list, candidate order, IANA bootstrap JSON, fake-HTTP lookup/cache).
- **Not compiled / not run:** the `DomainCheck` WinAppSDK/MSIX project (needs Windows + Visual Studio workloads). Command Palette UI, sideload, and live registry RDAP calls were not exercised here.
