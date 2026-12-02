using System.Text.Json;
using LocalRag.Domain;
using Microsoft.Data.Sqlite;

namespace LocalRag.Infrastructure.Sqlite;

public sealed partial class SqliteIndexStateStore
{
    private static readonly JsonSerializerOptions WorkJson = new(JsonSerializerDefaults.Web);

    private static async Task InitializeWorkAsync(SqliteConnection connection, SqliteTransaction transaction, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT Version FROM SchemaVersions WHERE Name='smart-markdown-work';";
        var version = await command.ExecuteScalarAsync(ct);
        if (version is not null && Convert.ToInt64(version, System.Globalization.CultureInfo.InvariantCulture) != 1)
            throw new InvalidOperationException("Unsupported Smart Markdown work schema; use a compatible host.");
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS WorkDocuments (
              FileId TEXT PRIMARY KEY REFERENCES Files(FileId) ON DELETE CASCADE,
              SourceId TEXT NOT NULL REFERENCES Sources(SourceId) ON DELETE CASCADE,
              RelativePath TEXT NOT NULL,
              ParserVersion TEXT NOT NULL,
              FileHash TEXT NOT NULL,
              Payload TEXT NOT NULL,
              UNIQUE(SourceId,RelativePath)
            );
            CREATE INDEX IF NOT EXISTS IX_WorkDocuments_Source ON WorkDocuments(SourceId);
            INSERT OR IGNORE INTO SchemaVersions(Name,Version,AppliedUtc) VALUES('smart-markdown-work',1,$now);
            """;
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task ReplaceWorkAsync(SqliteConnection connection, SqliteTransaction transaction,
        string fileId, WorkDocument? work, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        if (work is null)
        {
            command.CommandText = "DELETE FROM WorkDocuments WHERE FileId=$file;";
            command.Parameters.AddWithValue("$file", fileId);
        }
        else
        {
            if (work.FileId != fileId) throw new ArgumentException("Work projection does not match file identity.");
            command.CommandText = """
                INSERT INTO WorkDocuments(FileId,SourceId,RelativePath,ParserVersion,FileHash,Payload)
                VALUES($file,$source,$path,$version,$hash,$payload)
                ON CONFLICT(FileId) DO UPDATE SET SourceId=$source,RelativePath=$path,ParserVersion=$version,FileHash=$hash,Payload=$payload;
                """;
            command.Parameters.AddWithValue("$file", fileId);
            command.Parameters.AddWithValue("$source", work.SourceId);
            command.Parameters.AddWithValue("$path", work.RelativePath);
            command.Parameters.AddWithValue("$version", work.ParserVersion);
            command.Parameters.AddWithValue("$hash", work.FileHash);
            command.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(work, WorkJson));
        }
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task<WorkDocument?> GetWorkDocumentAsync(string fileId, CancellationToken ct)
    {
        await using var connection = await database.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Payload FROM WorkDocuments WHERE FileId=$file;";
        command.Parameters.AddWithValue("$file", fileId);
        return await command.ExecuteScalarAsync(ct) is string json ? JsonSerializer.Deserialize<WorkDocument>(json, WorkJson) : null;
    }

    public async Task<IReadOnlyList<WorkDocument>> GetWorkDocumentsAsync(string sourceId, CancellationToken ct)
    {
        await using var connection = await database.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Payload FROM WorkDocuments WHERE SourceId=$source ORDER BY RelativePath COLLATE BINARY;";
        command.Parameters.AddWithValue("$source", sourceId);
        var result = new List<WorkDocument>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) result.Add(JsonSerializer.Deserialize<WorkDocument>(reader.GetString(0), WorkJson)
            ?? throw new InvalidOperationException("Invalid work projection."));
        return result;
    }

    public async Task<IReadOnlyList<IndexedFile>> GetFilesForSourceAsync(string sourceId, CancellationToken ct)
    {
        await using var connection = await database.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT FileId,SourceId,RelativePath,ContentHash,SizeBytes,LastModifiedUtc FROM Files WHERE SourceId=$source ORDER BY RelativePath;";
        command.Parameters.AddWithValue("$source", sourceId);
        var files = new List<IndexedFile>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) files.Add(ReadFile(reader));
        return files;
    }
}
