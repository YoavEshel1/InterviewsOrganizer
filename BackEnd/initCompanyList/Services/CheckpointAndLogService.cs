using System.Text.Json;
using InitCompanyList.Models;

namespace InitCompanyList.Services;

/// <summary>
/// Thread-safe persistence of the run checkpoint and append-only JSON-lines logs for failed and
/// skipped (inactive) company records.
/// </summary>
public class CheckpointAndLogService
{
    private readonly string _checkpointFilePath;
    private readonly string _failedFilePath;
    private readonly string _skippedFilePath;
    private readonly SemaphoreSlim _fileWriteLock = new(1, 1);

    public CheckpointAndLogService(string checkpointFilePath, string failedFilePath, string skippedFilePath)
    {
        _checkpointFilePath = checkpointFilePath;
        _failedFilePath = failedFilePath;
        _skippedFilePath = skippedFilePath;
    }

    public string FailedFilePath => _failedFilePath;

    public CheckpointState LoadCheckpoint() =>
        File.Exists(_checkpointFilePath)
            ? JsonSerializer.Deserialize<CheckpointState>(File.ReadAllText(_checkpointFilePath)) ?? new CheckpointState("", "", 0)
            : new CheckpointState("", "", 0);

    public async Task SaveCheckpointAsync(CheckpointState state)
    {
        await _fileWriteLock.WaitAsync();
        try
        {
            await File.WriteAllTextAsync(_checkpointFilePath, JsonSerializer.Serialize(state));
        }
        finally
        {
            _fileWriteLock.Release();
        }
    }

    public Task AppendFailedRecordAsync(FailedRecordEntry entry) =>
        AppendLineAsync(_failedFilePath, JsonSerializer.Serialize(entry));

    public Task AppendSkippedInactiveAsync(object skippedEntry) =>
        AppendLineAsync(_skippedFilePath, JsonSerializer.Serialize(skippedEntry));

    private async Task AppendLineAsync(string path, string line)
    {
        await _fileWriteLock.WaitAsync();
        try
        {
            await File.AppendAllTextAsync(path, line + Environment.NewLine);
        }
        finally
        {
            _fileWriteLock.Release();
        }
    }
}
