using System.Text;

namespace ZplStuff.Core;

public sealed record TemplateRowDiagnostics(
    int RowNumber,
    IReadOnlyList<string> MissingVariables,
    IReadOnlyList<string> UnusedVariables);

public sealed record TemplateBatchResult(
    string Zpl,
    int RowCount,
    IReadOnlyList<TemplateRowDiagnostics> Diagnostics);

public static class ZplTemplateBatchRenderer
{
    private const int MaximumRows = 500;
    private const int MaximumOutputCharacters = 5_000_000;

    public static TemplateBatchResult Render(
        string template,
        IReadOnlyList<IReadOnlyDictionary<string, string?>> rows,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(rows);

        if (rows.Count == 0)
            throw new ArgumentException("A batch must contain at least one data row.", nameof(rows));
        if (rows.Count > MaximumRows)
            throw new ArgumentException("A maximum of 500 batch rows is supported.", nameof(rows));

        var output = new StringBuilder();
        var diagnostics = new List<TemplateRowDiagnostics>();

        for (var index = 0; index < rows.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var row = rows[index]
                ?? throw new ArgumentException($"Batch row {index + 1} is null.", nameof(rows));
            var result = ZplTemplateRenderer.Render(template, row, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            var separatorLength = output.Length == 0 ? 0 : Environment.NewLine.Length;
            var remainingCharacters = MaximumOutputCharacters - output.Length - separatorLength;
            if (result.Zpl.Length > remainingCharacters)
                throw new ArgumentException("The generated batch exceeds the 5 MB output limit.", nameof(rows));

            cancellationToken.ThrowIfCancellationRequested();
            if (separatorLength > 0)
                output.AppendLine();
            output.Append(result.Zpl);

            if (result.MissingVariables.Count > 0 || result.UnusedVariables.Count > 0)
            {
                diagnostics.Add(new TemplateRowDiagnostics(
                    index + 1, result.MissingVariables, result.UnusedVariables));
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new TemplateBatchResult(output.ToString(), rows.Count, diagnostics);
    }
}
