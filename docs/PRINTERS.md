# Printer profiles and test printing

The first printer adapter sends raw ZPL to a configured network printer over TCP. It does not use the Windows print spooler or USB drivers.

## Configure a printer profile

Open **Printer test** and enter a profile name, host/IP address and TCP port (normally 9100), then select **Save printer profile**. Saved profiles are written as JSON under `App_Data/Printers/profiles.json`; they contain network addresses but no credentials. Use **Delete saved profile** to remove one. A saved profile with the same name overrides the environment profile while it exists.

Server environment variables remain supported for managed deployments. Example PowerShell variables:

```powershell
$env:PrinterProfiles__PackingBench__Host = "192.168.1.40"
$env:PrinterProfiles__PackingBench__Port = "9100"
dotnet run --project src/ZplStuff.Web
```

The profile name shown in the browser is `PackingBench`. `GET /api/printers` returns the name, host, port and whether the profile is saved so the local profile editor can populate its fields. The test-print request itself accepts only a profile name, never an arbitrary host.

## Check connectivity without printing

Select a printer profile and choose **Test connection (no print)** to open and close a TCP connection to its configured host and port. The request sends no ZPL or other payload and has a three-second timeout. A successful check proves only that the TCP port accepted a connection at that moment; it does not identify the printer model, confirm ZPL support, report media/sensor state or prove that the printer is ready to print.

## Identify a Zebra Link-OS device (opt-in)

The **Identify Zebra (read-only)** action sends one standalone Zebra SGD GET request to the selected profile:

```text
! U1 getvar "device.product_name"
```

This reads the device product-name setting; it does not use `setvar` or `do`, change printer configuration, submit a ZPL label or request a print. Zebra documents SGD GET as a way to retrieve current settings and documents the quoted response format; an unsupported/unknown setting can return `"?"`. See [Zebra's SGD command overview](https://docs.zebra.com/us/en/printers/software/zpl-pg/r-sgd-sgd-printer-commands.html), [device product-name examples in Zebra's Link-OS SDK](https://techdocs.zebra.com/link-os/latest/pc_net/content/v403435/html/b52ae4f9-2e0d-ddb3-a853-927376bcada3), and [Zebra's SGD response examples](https://docs.zebra.com/us/en/printers/software/zpl-pg/r-sgd-sgd-printer-commands/c-sgd-json-javascript-object-notation-/c-sgd-configuring-json-usage-communications/c-sgd-getvar-using-json.html).

The request is deliberately opt-in because it sends data to the configured endpoint. It has a three-second timeout and a 512-byte response limit. Outcomes are conservative: `identified` means a quoted product name was returned; `unsupported` means the device returned `"?"`; `no-response` means no usable reply arrived; and `unexpected-response` means the endpoint replied in another format. A timeout or unsupported response does not prove that the device is not a Zebra printer. This is a product-name probe, not a firmware-version, readiness, status, ZPL-compatibility or print-quality test.

## Send a test label

1. Check the local preview and verify the ZPL.
2. Open **Printer test**.
3. Select a configured profile.
4. Tick the explicit confirmation checkbox.
5. Select **Send one test label**.

The API requires `confirmed: true`, exactly one structurally valid label and either no `^PQ` command or a single `^PQ1`. Validation uses the ZPL tokenizer and structure analyser, so commands inside `^FD`/other field payloads are not mistaken for executable commands and custom `^CC` command prefixes are respected. Malformed command streams, nested/multiple labels, duplicate quantity commands and quantities other than one are rejected. Template placeholders must be resolved before using the UI test-print action.

The send operation has a five-second connection/write timeout and sends UTF-8 ZPL without a byte-order mark. The UI reports the byte count sent to the TCP socket.

**A successful socket write is not proof that the printer accepted or physically printed the label.** Check the printer itself. Printing is a physical side effect and cannot be undone.

## Current limits

- Network TCP only; no USB or Windows spooler support yet.
- Saved host/port profiles are local JSON and are not encrypted; do not treat printer addresses as secrets.
- Profile names, host names and ports are validated before saving.
- Exactly one label per test send.
- The app is intended for localhost use until authentication and authorization are implemented.


## Inspect Zebra model, firmware and system flags (opt-in)

The **Inspect Zebra status (read-only)** action makes two separate SGD GET requests, each on its own TCP connection:

- `device.host_identification` requests the model, firmware version, printhead resolution, memory and detected options (the equivalent of `~HI`).
- `zpl.system_status` requests the system error/warning flag values (the equivalent of `~HQES`).

Both are read-only GET operations. The app sends no `setvar`, `do`, label format, print command or configuration change. Responses are bounded to 512 bytes per query. The model/firmware fields are shown only when the response matches the documented five-field form; the system-status response is retained as raw firmware-defined flags rather than being translated into an oversimplified ready/not-ready claim. An oversized response is discarded with a specific diagnostic.

These SGD settings are firmware/model dependent. An unsupported setting, timeout or missing response is reported as unavailable/inconclusive, not as proof that the printer is not Zebra. This is a diagnostic snapshot, not a guarantee of media availability, job acceptance or print quality. The request is opt-in and should only be used against a printer endpoint you administer.


Official references: [Zebra device.host_identification](https://docs.zebra.com/us/en/printers/software/zpl-pg/c-sgd-printer-commands/r-sgd-device-host-identification.html), [Zebra zpl.system_status](https://docs.zebra.com/us/en/printers/software/zpl-pg/c-sgd-commands-from-a-to-d/r-sgd-zpl-system-status.html), and [SGD command support and firmware notes](https://docs.zebra.com/us/en/printers/software/zpl-pg/r-sgd-sgd-printer-commands.html).


## Test-print command safety

The confirmed test-print action accepts one structurally valid label, but it is not a general-purpose printer administration channel. It rejects all control-prefix commands and blocks printer-control, configuration and persistent-storage commands even when they use the active command prefix. This includes format/graphic/font downloads, object deletion, memory initialisation, configuration updates, reset/cancel/pause/start operations and diagnostic labels. Command-like text inside a field-data payload remains ordinary label content and is not treated as an executable command.
