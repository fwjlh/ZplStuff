# Commercial release and third-party licensing gate

ZplStuff must be distributable as a paid product. Microsoft components are accepted under Microsoft's applicable terms when every condition is met. Non-Microsoft dependencies must not introduce mandatory licence fees, recurring maintenance fees, royalties, revenue shares, licence keys, or restrictive commercial-use terms without an explicit product decision.

## ZplStuff's own source and product terms

The repository is public, but it does not currently declare an open-source licence for ZplStuff's own code. Public visibility does not grant third parties permission to reuse it. Do not label ZplStuff itself MIT/Apache unless the owner deliberately chooses that. Before selling binaries, provide the product's own commercial EULA, warranty/support terms and privacy/data-handling terms; third-party permissive licences do not replace those product terms.

## Microsoft component terms accepted for redistribution

Microsoft.Data.SqlClient 7.1.2 uses the Microsoft .NET Library License for its SNI runtime. ZplStuff accepts these Microsoft terms. The licence permits object-code redistribution only as part of an application and requires preservation of Microsoft's notices, downstream end-user/distributor terms at least as protective as Microsoft's terms, and the stated indemnity to Microsoft. Do not distribute the SNI runtime as a standalone package.

The product's commercial EULA must include the required downstream protections and the distribution process must satisfy the indemnity before any paid or public binary release. The dependency audit's Microsoft review record means the terms are accepted; it does not assert that the product EULA or indemnity obligations have already been completed.

The optional Microsoft.Data.SqlClient.Extensions.Azure broker extension is not redistributed because its Microsoft.Identity.Client.NativeInterop dependency has terms that prohibit distribution. Non-interactive Entra authentication is implemented through Azure.Identity and SqlConnection.AccessTokenCallback instead.

## Approved dependency policy

- Prefer MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause, ISC, 0BSD, CC0-1.0, Unlicense, Zlib and clearly documented public-domain components.
- Preserve every required copyright, attribution, NOTICE and licence text in redistributable builds.
- For non-Microsoft dependencies, do not add copyleft or source-disclosure obligations without an explicit legal review and a deliberate product decision.
- For non-Microsoft dependencies, do not add a package that requires payment, a commercial licence, a build key, an EULA fee or a revenue-based contribution for the intended commercial use.
- Apply the policy to every transitive dependency, native runtime asset, embedded font, icon, sample file and generated binary—not just direct PackageReference entries.

## Automated controls

1. Direct package versions are centralised in `Directory.Packages.props`.
2. NuGet lock files are enabled and must be committed after restore.
3. NuGet vulnerability auditing is enabled for all dependency levels.
4. `scripts/verify-licenses.mjs` reads every generated lock file, checks the local package nuspec licence expression against a narrow allowlist and fails closed on unknown/custom licences.
5. Both `scripts/verify.ps1` and `scripts/verify.sh` run the licence audit after restore and before build/test.
6. `scripts/collect-licenses.mjs` copies runtime package LICENSE/NOTICE/COPYING files into the Web publish folder and creates a package/version manifest. The Web project runs this collector before publish and copies the generated bundle alongside `THIRD-PARTY-NOTICES.md`.

The automated check is intentionally conservative. A package with a file-based licence or missing SPDX expression requires manual review; do not widen the allowlist merely to make the script pass.

## Explicitly reviewed exceptions and boundaries

- **Bitbeans.Zpl.Viewer 1.1.0:** MIT package using SkiaSharp/HarfBuzz; its published dependency list does not include ImageSharp. Its source acknowledges BinaryKits.Zpl and the SkiaSharp port by ivanjx, and its package contains an embedded ZPL symbol font. Preserve the full upstream MIT notice and origin acknowledgements. Linux rendering also requires the SkiaSharp Linux native asset, fontconfig and usable fonts.
- **SixLabors.ImageSharp:** removed from the project dependency declarations by replacing BinaryKits.Zpl.Viewer. The next restore must regenerate and commit lock files, then prove ImageSharp is absent from the complete resolved graph. Do not mark this gate complete until the licence audit, build, tests and publish inspection pass.
- **NPOI:** removed from tests because NPOI 2.8.1 binary distribution carries an Open Source Maintenance Fee EULA for revenue-generating users. Test XLSX fixtures now use .NET ZIP/XML APIs.
- **Labelary:** optional external verification only. Labelary states that its public API is free for commercial use without signup/API key, but it has shared request limits and no SLA/privacy guarantees. The user must explicitly choose external verification; do not send ZPL during local preview or claim that the free service is on-premises or confidential.

## Release checklist

A commercial release is blocked until all of the following are true:

- [ ] Restore has generated and committed every `packages.lock.json`.
- [ ] `scripts/verify-licenses.mjs` passes on a clean machine with the restored dependency cache.
- [ ] Every package flagged for manual review has an accepted licence, and all applicable payment, downstream-terms, indemnity and redistribution conditions are explicitly satisfied.
- [ ] Every bundled font, native binary, icon, sample and other non-code asset has a documented redistribution right.
- [ ] `dotnet list package --include-transitive --vulnerable` has been reviewed; no unresolved exploitable vulnerability is shipped and no advisory is hidden by suppression.
- [ ] Release builds and tests pass on the supported Windows, Linux and macOS targets.
- [ ] Published folders are inspected to confirm the actual redistributed files match the audited dependency and asset inventory, including self-contained .NET runtime files.
- [ ] The .NET runtime's own `LICENSE.txt` and `ThirdPartyNotices.txt` (or equivalent files from the selected runtime pack) are present in self-contained distributions; verify rather than assuming the SDK copied them.
- [ ] Third-party notices and licence texts are included in each redistributable package.
- [ ] The product's own end-user licence, warranty, support, privacy and data-handling terms are written and reviewed.
- [ ] The product EULA includes Microsoft's required SNI downstream terms and the required indemnity; the SNI runtime is distributed only as object code within the application.

Passing the SPDX allowlist script alone is not legal clearance. This file records engineering controls, not legal advice or a warranty that every upstream right has been established.
