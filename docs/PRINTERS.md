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
