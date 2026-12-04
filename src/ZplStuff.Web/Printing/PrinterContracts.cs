namespace ZplStuff.Web.Printing;

public sealed record PrinterProfile(string Name, string Host, int Port, bool IsSaved = false);

public sealed record PrinterProfileSaveRequest(string Name, string Host, int Port);

public sealed record PrinterTestPrintRequest(
    string ProfileName,
    string Zpl,
    bool Confirmed);

public sealed record PrinterSendResult(
    string ProfileName,
    int BytesSent,
    DateTimeOffset SentUtc);

public sealed record PrinterConnectionTestRequest(string ProfileName);

public sealed record PrinterConnectionTestResult(string ProfileName, string Host, int Port, long ElapsedMilliseconds, DateTimeOffset CheckedUtc);

public sealed record PrinterIdentityResult(string ProfileName, string Host, int Port, string Outcome, string? ProductName, string Detail, DateTimeOffset CheckedUtc);

public sealed record PrinterInspectionResult(
    string ProfileName,
    string Outcome,
    string? Model,
    string? Firmware,
    string? PrintheadDotsPerMm,
    string? Memory,
    string? Options,
    string? SystemStatusRaw,
    string Detail,
    DateTimeOffset CheckedUtc);
