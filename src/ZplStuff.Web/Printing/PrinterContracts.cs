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
