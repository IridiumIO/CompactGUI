using Microsoft.Win32.SafeHandles;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Windows.Win32;
using Windows.Win32.Storage.FileSystem;

namespace CompactGUI.Core;

// WOF already stores the current algorithm on compressed files. Only unsuccessful
// savings need a separate record. Never cache an I/O failure or a skipped file.
internal sealed class CompressionHistory
{
    private readonly string? path;
    private readonly Dictionary<string, Entry> entries = new();
    private bool dirty;

    private readonly record struct Entry(WOFCompressionAlgorithm Algorithm, long ChangeTime);

    public CompressionHistory(string folder, DirectoryInfo? dataFolder)
    {
        if (dataFolder is null) return;

        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)).ToUpperInvariant();
        string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(root)));
        path = Path.Combine(dataFolder.FullName, "CompressionHistory", key + ".json");
        try
        {
            using var stream = File.OpenRead(path);
            entries = JsonSerializer.Deserialize<Dictionary<string, Entry>>(stream) ?? new();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Missing or damaged history simply means retrying compression.
        }
    }

    // NTFS change time also changes when a patcher restores the original last-write time.
    private static unsafe long ChangeTime(SafeFileHandle handle)
    {
        FILE_BASIC_INFO info;
        return PInvoke.GetFileInformationByHandleEx(handle, FILE_INFO_BY_HANDLE_CLASS.FileBasicInfo,
            &info, (uint)sizeof(FILE_BASIC_INFO)) ? info.ChangeTime : 0;
    }

    public bool IsUnchanged(string file, WOFCompressionAlgorithm algorithm)
    {
        if (!entries.TryGetValue(file, out var entry) || entry.Algorithm != algorithm || entry.ChangeTime <= 0)
            return false;
        try
        {
            using var handle = File.OpenHandle(file);
            return ChangeTime(handle) == entry.ChangeTime;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public void RecordNoSavings(string file, SafeFileHandle handle, WOFCompressionAlgorithm algorithm)
    {
        if (path is null) return;
        long changeTime = ChangeTime(handle);
        if (changeTime <= 0) return;
        lock (entries)
        {
            entries[file] = new(algorithm, changeTime);
            dirty = true;
        }
    }

    public void Prune(IEnumerable<AnalysedFileDetails> files)
    {
        if (entries.Count == 0) return;
        var remaining = files.Where(f => f.CompressionMode == WOFCompressionAlgorithm.NO_COMPRESSION)
            .Select(f => f.FileName).ToHashSet();
        foreach (var file in entries.Keys)
            if (!remaining.Contains(file)) dirty |= entries.Remove(file);
    }

    public void Save()
    {
        if (path is null || !dirty) return;
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using (var stream = File.Create(temp))
                JsonSerializer.Serialize(stream, entries);
            File.Move(temp, path, overwrite: true);
            dirty = false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // History is optional, including on read-only portable installations.
            try { File.Delete(temp); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
        }
    }
}
