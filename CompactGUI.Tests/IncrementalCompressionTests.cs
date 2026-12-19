using CompactGUI.Core;
using Microsoft.Extensions.Logging.Abstractions;
using static CompactGUI.Core.WOFCompressionAlgorithm;

namespace CompactGUI.Tests;

public sealed class IncrementalCompressionTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("CompactGUI-");
    private readonly DirectoryInfo game;
    private readonly DirectoryInfo data;

    public IncrementalCompressionTests()
    {
        game = root.CreateSubdirectory("game");
        data = root.CreateSubdirectory("data");
    }

    private string Write(string name, bool random = true)
    {
        var path = Path.Combine(game.FullName, name);
        var bytes = new byte[256 * 1024];
        if (random) new Random(42).NextBytes(bytes);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    private async Task<string[]> Run(bool compress = false, WOFCompressionAlgorithm level = XPRESS8K,
        params string[] exclusions)
    {
        using var analyser = new Analyser(game.FullName, NullLogger<Analyser>.Instance);
        using var compactor = new Compactor(game.FullName, level, exclusions, analyser, true, dataFolder: data);
        var work = await compactor.BuildWorkingFilesList();
        Assert.NotNull(work);
        if (compress) Assert.True(await compactor.RunAsync(maxParallelism: 2));
        return work.Select(f => f.FileName).Order().ToArray();
    }

    [Fact]
    public async Task ReopeningFolderOnlyQueuesNewAndPatchedFiles()
    {
        var packed = Write("packed.bin");
        var text = Write("text.bin", false);
        var untouched = Write("untouched.bin");
        Assert.Equal(3, (await Run(true)).Length);
        Assert.Equal(XPRESS8K, WOFHelper.DetectCompression(new FileInfo(text)));
        Assert.Equal(NO_COMPRESSION, WOFHelper.DetectCompression(new FileInfo(packed)));
        Assert.Empty(await Run());

        var timestamp = File.GetLastWriteTimeUtc(packed);
        Write("packed.bin", false);
        File.SetLastWriteTimeUtc(packed, timestamp);
        var added = Write("added.bin");
        Assert.Equal([added, packed], await Run(true));
        Assert.Equal(XPRESS8K, WOFHelper.DetectCompression(new FileInfo(packed)));
        Assert.Empty(await Run());
        File.Delete(untouched);
        File.WriteAllText(Path.Combine(game.FullName, "small"), "tiny");
        Assert.Empty(await Run(true));
        Assert.DoesNotContain("untouched.bin", File.ReadAllText(Assert.Single(data.GetFiles("*.json", SearchOption.AllDirectories)).FullName));
    }

    [Fact]
    public async Task ExclusionsAlgorithmAndDamagedHistoryAreRespected()
    {
        var file = Write("asset.bin");
        Assert.Empty(await Run(true, XPRESS8K, "*.bin"));
        Assert.Equal([file], await Run(true));
        Assert.Empty(await Run());
        Assert.Equal([file], await Run(level: LZX));
        File.WriteAllText(Assert.Single(data.GetFiles("*.json", SearchOption.AllDirectories)).FullName, "{");
        Assert.Equal([file], await Run(true));
        Assert.Empty(await Run());
    }

    [Fact]
    public async Task WatcherDetectsSameSizePatchWithoutFolderGrowth()
    {
        using var folder = new Watcher.WatchedFolder
        {
            Folder = game.FullName, CompressionLevel = XPRESS8K,
            LastCompressedSize = 512000, LastCheckedSize = 512000, LastUncompressedSize = 1024000
        };
        Assert.Equal(0, folder.DecayPercentage);
        Write("asset.bin");
        await Run(true);
        using var before = new Analyser(game.FullName, NullLogger<Analyser>.Instance);
        folder.CheckPendingFiles(await before.GetAnalysedFilesAsync(default), data);
        Assert.False(folder.HasPendingFiles);
        Write("asset.bin", false);
        using var after = new Analyser(game.FullName, NullLogger<Analyser>.Instance);
        folder.CheckPendingFiles(await after.GetAnalysedFilesAsync(default), data);
        Assert.True(folder.HasPendingFiles);
    }

    [Fact]
    public async Task LockedFilesAndUnavailableHistoryAreRetried()
    {
        var file = Write("asset.bin");
        using (File.Open(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            await Run(true);
        Assert.Equal([file], await Run());
        File.WriteAllText(Path.Combine(data.FullName, "CompressionHistory"), "blocked");
        Assert.Equal([file], await Run(true));
        Assert.Equal([file], await Run());
    }

    [Fact]
    public async Task ReplacingCompressedFileRestoresCompressionWithoutTouchingOtherFiles()
    {
        var changed = Write("changed.bin", false);
        var other = Write("other.bin", false);
        await Run(true);
        Assert.Empty(await Run());
        File.WriteAllBytes(changed, new byte[128 * 1024]);
        Assert.Equal([changed], await Run(true));
        Assert.Equal(XPRESS8K, WOFHelper.DetectCompression(new FileInfo(changed)));
        Assert.Equal(XPRESS8K, WOFHelper.DetectCompression(new FileInfo(other)));
        Assert.Empty(await Run());
    }

    [Fact]
    public async Task SpaceCheckIgnoresOnlyUnchangedNoSavingsFiles()
    {
        var file = Write("asset.bin");
        await Run(true);
        // Model a file larger than the available scratch space without filling the disk.
        var details = new AnalysedFileDetails
        {
            FileName = file, CompressionMode = NO_COMPRESSION,
            UncompressedSize = new DriveInfo(root.Root.FullName).TotalSize
        };
        Assert.True(SharedMethods.HasSufficientFreeSpaceForCompression(game.FullName, [details], XPRESS8K, [], data));
        Assert.False(SharedMethods.HasSufficientFreeSpaceForCompression(game.FullName, [details], LZX, [], data));
    }

    public void Dispose() => root.Delete(true);
}
