undefined

## SPDX licence-expression validation

- [x] Parse SPDX licence expressions using a bounded grammar instead of extracting identifier-like tokens and ignoring malformed operators, punctuation or parentheses.
- [x] Allow only the reviewed SPDX identifiers and AND/OR operators; fail closed on unsupported WITH exceptions until exception identifiers receive an explicit review.
- [x] Bound expression length to 512 characters and parenthesis nesting to 16 levels.
