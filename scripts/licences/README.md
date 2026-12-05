# Vendored licence texts

- `MIT.txt` and `Apache-2.0.txt` are the canonical SPDX licence texts from the SPDX License List data repository:
  - https://github.com/spdx/license-list-data/blob/main/text/MIT.txt
  - https://github.com/spdx/license-list-data/blob/main/text/Apache-2.0.txt
- `Microsoft.Data.SqlClient.NOTICE.txt` is the upstream SqlClient notice containing the Microsoft .NET Library License terms applicable to the SNI runtime:
  - https://github.com/dotnet/SqlClient/blob/main/NOTICE.txt

The notice collector uses package-supplied licence/notice files when present. If a package supplies only an approved SPDX expression, it includes the corresponding canonical licence text and records the package's NuGet authors, copyright metadata and project URL. The Microsoft SNI notice is included only for the exact version-and-publisher review recorded in `licence-manual-reviews.json`.

These files support redistribution notice assembly; they do not replace manual review of package EULAs, bundled assets, fonts, patents, trademarks or other upstream restrictions.
