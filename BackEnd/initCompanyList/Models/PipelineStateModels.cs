namespace InitCompanyList.Models;

/// <summary>
/// Persisted checkpoint describing exactly where a previous run left off, so an interrupted
/// import can resume from the exact file and record index.
/// </summary>
public record CheckpointState(string LastCompletedFile, string CurrentFile, int CurrentRecordIndex);

/// <summary>
/// A single failed-record log entry, appended as a JSON line to <c>_failed_records.jsonl</c>.
/// Captures everything needed to reprocess the record via <c>--retry-failed</c>.
/// </summary>
public record FailedRecordEntry(string FileName, int RecordIndex, string ErrorMessage, DateTimeOffset FailedAt, SncCompanyRaw RawCompany);

/// <summary>
/// Result of checking a company's website reachability (following redirects). No page content is
/// captured; the AI enrichment step relies entirely on its own knowledge.
/// </summary>
public record WebsiteCheckResult(bool IsAlive, string? FinalUrl);
