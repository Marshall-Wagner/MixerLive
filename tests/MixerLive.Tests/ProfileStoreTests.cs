using MixerLive.Core.Model;
using Xunit;

namespace MixerLive.Tests;

/// <summary>Saving through a flushed temp file with a backup, and loading the backup when the newest save is damaged.</summary>
public class ProfileStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"mixerlive-store-{Guid.NewGuid():N}");
    private string ProfileFile => Path.Combine(_dir, "profile.json");
    private string BackupFile => ProfileFile + ProfileStore.BackupSuffix;

    public ProfileStoreTests()
    {
        Directory.CreateDirectory(_dir);
        ProfileStore.LoadProblems.Clear();
    }

    public void Dispose()
    {
        ProfileStore.LoadProblems.Clear();
        try { Directory.Delete(_dir, recursive: true); } catch { /* temp folder */ }
    }

    private void Save(string name)
    {
        var p = MixerProfile.CreateDefault();
        p.Name = name;
        ProfileStore.WriteSafely(ProfileFile, System.Text.Json.JsonSerializer.Serialize(p), keepBackup: true);
    }

    private MixerProfile? Load() => ProfileStore.LoadWithBackup(ProfileFile, ProfileStore.ProfileWhat, ProfileStore.ProfileFallback, ProfileStore.ReadProfile);

    [Fact]
    public void Each_save_keeps_the_one_before_as_backup()
    {
        Save("first");
        Assert.False(File.Exists(BackupFile));   // nothing to back up yet
        Save("second");
        Save("third");

        Assert.Equal("third", ProfileStore.ReadProfile(ProfileFile)!.Name);
        Assert.Equal("second", ProfileStore.ReadProfile(BackupFile)!.Name);
        Assert.False(File.Exists(ProfileFile + ".tmp"));
        Assert.Empty(ProfileStore.LoadProblems);
    }

    [Fact]
    public void A_profile_full_of_zeros_loads_the_backup_and_puts_it_back()
    {
        Save("older");
        Save("newest");
        File.WriteAllBytes(ProfileFile, new byte[24000]);   // what the power cut left

        var loaded = Load();

        Assert.Equal("older", loaded!.Name);
        Assert.Equal("older", ProfileStore.ReadProfile(ProfileFile)!.Name);   // restored, so the next save backs up a good file
        var problem = Assert.Single(ProfileStore.LoadProblems);
        Assert.Contains("loaded the copy from the save before", problem);
    }

    [Fact]
    public void A_missing_profile_with_a_backup_loads_the_backup()
    {
        // A power cut between the two renames of a save can leave only the backup.
        Save("older");
        Save("newest");
        File.Delete(ProfileFile);

        Assert.Equal("older", Load()!.Name);
        Assert.Single(ProfileStore.LoadProblems);
    }

    [Fact]
    public void A_damaged_profile_without_backup_says_the_mixer_starts_empty()
    {
        File.WriteAllBytes(ProfileFile, new byte[100]);

        Assert.Null(Load());
        var problem = Assert.Single(ProfileStore.LoadProblems);
        Assert.Contains("started with an empty mixer", problem);
    }

    [Fact]
    public void First_start_with_nothing_saved_is_not_a_problem()
    {
        Assert.Null(Load());
        Assert.Empty(ProfileStore.LoadProblems);
    }

    [Fact]
    public void Exported_profiles_get_no_backup_file()
    {
        var p = MixerProfile.CreateDefault();
        ProfileStore.SaveProfile(p, ProfileFile);
        ProfileStore.SaveProfile(p, ProfileFile);

        Assert.NotNull(ProfileStore.ReadProfile(ProfileFile));
        Assert.False(File.Exists(BackupFile));
    }
}
