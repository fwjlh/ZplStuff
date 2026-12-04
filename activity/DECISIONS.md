undefined

- Treat NuGet nuspec SPDX expressions as untrusted compliance input: parse the complete expression with strict AND/OR precedence and balanced parentheses, allow only explicitly reviewed identifiers, and fail closed on unsupported WITH exceptions. Bound expression length and nesting to prevent parser abuse.
