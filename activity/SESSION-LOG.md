undefined

## 2026-12-04 — Strict SPDX expression validation

- Security/compliance review found that the licence auditor extracted identifier-like tokens from a nuspec expression and ignored the surrounding grammar. Malformed expressions such as `MIT OR`, adjacent identifiers, invalid punctuation or unbalanced parentheses could therefore be accepted when all extracted identifiers were allowlisted.
- Added a bounded SPDX expression tokenizer/parser. It accepts only the approved licence identifiers, valid parenthesised AND/OR grammar, expressions up to 512 characters and nesting up to 16 levels. Unsupported `WITH` exception expressions fail closed until exception identifiers are explicitly reviewed and allowlisted.
- Integrated strict parsing into `scripts/verify-licenses.mjs` and added positive/negative regression cases to the Node licence tooling tests.
- Production/test files: `scripts/spdx-license-expression.mjs`, `scripts/verify-licenses.mjs`, `tests/scripts/nuget-package-paths.test.mjs`.
- Implementation/test commit: `07135c3a87be8b677840996dab07586923160869`.
- Verification: Node.js 22.16.0 syntax check and isolated execution passed: four valid expressions accepted; thirteen malformed, unapproved, unsupported or oversized expressions rejected. Committed source/test readback is pending this session's final verification. Full repository Node suite, .NET build/xUnit and PowerShell verification remain unexecuted because this host has no local checkout, .NET SDK or PowerShell; no full-suite pass is claimed.
- No workflows or unrelated repository content changed. Renderer migration away from the ImageSharp transitive dependency remains the primary commercial-release blocker.
