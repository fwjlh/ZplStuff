# Printer profiles and test printing

The first printer adapter sends raw ZPL to a configured network printer over TCP. It does not use the Windows print spooler or USB drivers.

## Configure a printer profile

Example PowerShell environment variables:

```powershell
$env:PrinterProfiles__PackingBench__Host = "192.168.1.40"
$env:PrinterProfiles__PackingBench__Port = "9100"
dotnet run --project src/ZplStuff.Web
```

The profile name shown in the browser is `PackingBench`. The host and port remain server-side and are not returned by `GET /api/printers`.

## Send a test label

1. Check the local preview and verify the ZPL.
2. Open **Printer test**.
3. Select a configured profile.
4. Tick the explicit confirmation checkbox.
5. Select **Send one test label**.

The API requires `confirmed: true`, exactly one `^XA...^XZ` label and either no `^PQ` command or `^PQ1`. Multi-label input and print quantities above one are rejected. Template placeholders must be resolved before using the UI test-print action.

The send operation has a five-second connection/write timeout and sends UTF-8 ZPL without a byte-order mark. The UI reports the byte count sent to the TCP socket.

**A successful socket write is not proof that the printer accepted or physically printed the label.** Check the printer itself. Printing is a physical side effect and cannot be undone.

## Current limits

- Network TCP only; no USB or Windows spooler support yet.
- Configure printer host/port on the server; arbitrary hosts are not accepted from browser requests.
- The profile API exposes names only, not internal network addresses.
- Exactly one label per test send.
- The app is intended for localhost use until authentication and authorization are implemented.
