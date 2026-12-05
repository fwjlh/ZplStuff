namespace ZplStuff.Core;

public static class ReadOnlySqlValidator
{
    private const int MaximumQueryCharacters = 100_000;
    private const int MaximumTokens = 20_000;
    private const int MaximumBlockCommentDepth = 256;

    private static readonly HashSet<string> ForbiddenCallableIdentifiers = new(StringComparer.OrdinalIgnoreCase)
    {
        "FN_DBLOG", "FN_DUMP_DBLOG", "FN_GET_AUDIT_FILE", "FN_TRACE_GETTABLE", "FN_XE_FILE_TARGET_READ_FILE",
        "LOAD_EXTENSION", "OPENQUERY", "OPENROWSET", "OPENDATASOURCE"
    };

    private static readonly HashSet<string> ForbiddenKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "ALTER", "ATTACH", "BACKUP", "BEGIN", "CALL", "COMMIT", "COPY", "CREATE", "DBCC", "DELETE", "DENY", "DETACH",
        "DO", "DROP", "EXEC", "EXECUTE", "GRANT", "INSERT", "INTO", "KILL", "LOAD_EXTENSION", "MERGE",
        "NEXT", "OPENQUERY", "OPENROWSET", "OPENDATASOURCE", "PRAGMA", "REINDEX", "RELEASE", "REPLACE", "RESTORE", "REVOKE", "ROLLBACK", "SAVEPOINT", "SET",
        "SHUTDOWN", "TRUNCATE", "UPDATE", "USE", "VACUUM"
    };

    public static void Validate(string query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        if (query.Length > MaximumQueryCharacters)
            throw new ArgumentException("SQL must contain no more than 100,000 characters.", nameof(query));
        var tokens = ReadTokens(query, cancellationToken);
        if (tokens.Count == 0 || (!tokens[0].Equals("SELECT", StringComparison.OrdinalIgnoreCase)
            && !tokens[0].Equals("WITH", StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Only a single SELECT query is permitted.", nameof(query));
        foreach (var token in tokens)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (ForbiddenKeywords.Contains(token)
                || ForbiddenCallableIdentifiers.Contains(token)
                || token.StartsWith("XP_", StringComparison.OrdinalIgnoreCase)
                || token.StartsWith("SP_", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("The query contains a command that is not permitted in read-only mode.", nameof(query));
        }
        if (tokens[0].Equals("WITH", StringComparison.OrdinalIgnoreCase) && !HasOuterSelect(tokens))
            throw new ArgumentException("A common table expression must finish with a SELECT query.", nameof(query));
    }

    private static bool HasOuterSelect(IReadOnlyList<string> tokens)
    {
        var depth = 0;
        var cteBodyClosed = false;

        for (var index = 1; index < tokens.Count; index++)
        {
            var token = tokens[index];
            if (token == "(")
            {
                depth++;
                continue;
            }
            if (token == ")")
            {
                depth--;
                cteBodyClosed |= depth == 0;
                continue;
            }
            if (depth == 0 && cteBodyClosed
                && token.Equals("SELECT", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static List<string> ReadTokens(string query, CancellationToken cancellationToken)
    {
        var tokens = new List<string>();
        var index = 0;

        while (index < query.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = query[index];
            if (char.IsWhiteSpace(current))
            {
                index++;
                continue;
            }

            if (current == '-' && HasNext(query, index, '-'))
            {
                index = SkipLineComment(query, index + 2, cancellationToken);
                continue;
            }

            if (current == '/' && HasNext(query, index, '*'))
            {
                index = SkipBlockComment(query, index + 2, cancellationToken);
                continue;
            }

            if (current == '\'')
            {
                index = SkipQuotedValue(query, index + 1, '\'', cancellationToken);
                continue;
            }

            if (current is '"' or '`')
            {
                var identifierStart = index + 1;
                var end = SkipQuotedValue(query, identifierStart, current, cancellationToken);
                ValidateQuotedIdentifier(query.AsSpan(identifierStart, end - identifierStart - 1), cancellationToken);
                AddToken(tokens, string.Empty);
                index = end;
                continue;
            }

            if (current == '[')
            {
                var identifierStart = index + 1;
                var end = SkipBracketIdentifier(query, identifierStart, cancellationToken);
                ValidateQuotedIdentifier(query.AsSpan(identifierStart, end - identifierStart - 1), cancellationToken);
                AddToken(tokens, string.Empty);
                index = end;
                continue;
            }

            if (current == ';')
            {
                if (HasSqlAfter(query, index + 1, cancellationToken))
                    throw new ArgumentException("Multiple SQL statements are not permitted.", nameof(query));
                break;
            }

            if (current is '(' or ')')
            {
                AddToken(tokens, current.ToString());
                index++;
                continue;
            }

            if (char.IsLetter(current) || current == '_')
            {
                var start = index++;
                while (index < query.Length && (char.IsLetterOrDigit(query[index]) || query[index] == '_'))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    index++;
                }
                AddToken(tokens, query[start..index]);
                continue;
            }

            index++;
        }

        return tokens;
    }

    private static void AddToken(List<string> tokens, string token)
    {
        if (tokens.Count >= MaximumTokens)
            throw new ArgumentException("The SQL query exceeds the 20,000 token limit.", "query");
        tokens.Add(token);
    }

    private static void ValidateQuotedIdentifier(ReadOnlySpan<char> identifier, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        identifier = identifier.Trim();
        if (identifier.StartsWith("XP_", StringComparison.OrdinalIgnoreCase)
            || identifier.StartsWith("SP_", StringComparison.OrdinalIgnoreCase)
            || ForbiddenCallableIdentifiers.Contains(identifier.ToString()))
            throw new ArgumentException(
                "The query contains a command that is not permitted in read-only mode.", "query");
    }

    private static int SkipLineComment(string query, int index, CancellationToken cancellationToken)
    {
        while (index < query.Length && query[index] is not ('\r' or '\n'))
        {
            cancellationToken.ThrowIfCancellationRequested();
            index++;
        }
        return index;
    }

    private static int SkipBlockComment(string query, int index, CancellationToken cancellationToken)
    {
        var depth = 1;
        while (index < query.Length && depth > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (query[index] == '/' && HasNext(query, index, '*'))
            {
                if (depth == MaximumBlockCommentDepth)
                    throw new ArgumentException("The SQL query exceeds the nested block-comment depth limit.", nameof(query));
                depth++;
                index += 2;
                continue;
            }

            if (query[index] == '*' && HasNext(query, index, '/'))
            {
                depth--;
                index += 2;
                continue;
            }

            index++;
        }

        if (depth > 0)
            throw new ArgumentException("The SQL query contains an unterminated block comment.", nameof(query));
        return index;
    }

    private static int SkipQuotedValue(string query, int index, char quote, CancellationToken cancellationToken)
    {
        while (index < query.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (query[index] != quote)
            {
                index++;
                continue;
            }

            if (HasNext(query, index, quote))
            {
                index += 2;
                continue;
            }

            return index + 1;
        }

        throw new ArgumentException("The SQL query contains an unterminated quoted value.", nameof(query));
    }

    private static int SkipBracketIdentifier(string query, int index, CancellationToken cancellationToken)
    {
        while (index < query.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (query[index] != ']')
            {
                index++;
                continue;
            }

            if (HasNext(query, index, ']'))
            {
                index += 2;
                continue;
            }

            return index + 1;
        }

        throw new ArgumentException("The SQL query contains an unterminated bracket identifier.", nameof(query));
    }

    private static bool HasSqlAfter(string query, int index, CancellationToken cancellationToken)
    {
        var remainder = query[index..];
        return ReadTokensWithoutSemicolon(remainder, cancellationToken);
    }

    private static bool ReadTokensWithoutSemicolon(string query, CancellationToken cancellationToken)
    {
        var index = 0;
        while (index < query.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (char.IsWhiteSpace(query[index]))
            {
                index++;
                continue;
            }

            if (query[index] == '-' && HasNext(query, index, '-'))
            {
                index = SkipLineComment(query, index + 2, cancellationToken);
                continue;
            }

            if (query[index] == '/' && HasNext(query, index, '*'))
            {
                index = SkipBlockComment(query, index + 2, cancellationToken);
                continue;
            }

            return true;
        }

        return false;
    }

    private static bool HasNext(string query, int index, char expected) =>
        index + 1 < query.Length && query[index + 1] == expected;
}
