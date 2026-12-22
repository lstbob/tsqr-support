using System.Text.RegularExpressions;

namespace TSQR.Support.Tests;

public class DockerfileTests
{
    private static readonly Regex UserLine = new(@"^\s*USER\s+(\S+)\s*$", RegexOptions.IgnoreCase);
    private static readonly Regex EntrypointLine = new(@"^\s*ENTRYPOINT\s", RegexOptions.IgnoreCase);

    [Fact]
    public void RuntimeStage_SetsNonRootUser()
    {
        var users = ReadStage("runtime")
            .Select(line => UserLine.Match(line))
            .Where(match => match.Success)
            .Select(match => match.Groups[1].Value)
            .ToList();

        Assert.NotEmpty(users);
        Assert.Contains(users[^1], new[] { "$APP_UID", "1654" });
        Assert.DoesNotContain(users, user => user is "root" or "0");
    }

    [Fact]
    public void RuntimeStage_UserComesBeforeEntrypoint()
    {
        var stage = ReadStage("runtime");
        var lastUser = Array.FindLastIndex(stage, line => UserLine.IsMatch(line));
        var entrypoint = Array.FindIndex(stage, line => EntrypointLine.IsMatch(line));

        Assert.True(lastUser >= 0, "The runtime stage has no USER instruction.");
        Assert.True(entrypoint >= 0, "The runtime stage has no ENTRYPOINT instruction.");
        Assert.True(lastUser < entrypoint, "The USER instruction comes after the ENTRYPOINT instruction.");
    }

    [Fact]
    public void RuntimeStage_DeclaresAttachmentVolume()
    {
        var stage = ReadStage("runtime");

        Assert.Contains(stage, line =>
            Regex.IsMatch(line, @"^\s*VOLUME\s", RegexOptions.IgnoreCase)
            && line.Contains("/var/lib/tsqr-support/attachments"));
    }

    [Fact]
    public void RuntimeStage_SetsAttachmentRootPathEnv()
    {
        var stage = ReadStage("runtime");

        Assert.Contains(stage, line =>
            Regex.IsMatch(line, @"^\s*ENV\s+AttachmentStorage__RootPath[= ]\s*""?/var/lib/tsqr-support/attachments""?\s*$", RegexOptions.IgnoreCase));
    }

    [Fact]
    public void BuildStage_HasNoUserInstruction()
    {
        var stage = ReadStage("build");

        Assert.DoesNotContain(stage, line => UserLine.IsMatch(line));
    }

    private static string[] ReadStage(string name)
    {
        var lines = File.ReadAllLines(FindDockerfile());
        var start = Array.FindIndex(lines, line => IsStageStart(line, name));
        Assert.True(start >= 0, $"The Dockerfile has no FROM instruction with the stage name \"{name}\".");

        var next = Array.FindIndex(lines, start + 1, line => Regex.IsMatch(line, @"^\s*FROM\s", RegexOptions.IgnoreCase));
        var end = next < 0 ? lines.Length : next;

        return lines[(start + 1)..end];
    }

    private static bool IsStageStart(string line, string name) =>
        Regex.IsMatch(line, $@"^\s*FROM\s+\S+\s+AS\s+{Regex.Escape(name)}\s*$", RegexOptions.IgnoreCase);

    private static string FindDockerfile()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "Dockerfile");
            if (File.Exists(candidate) && File.Exists(Path.Combine(dir.FullName, "TSQR.Support.slnx")))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException("The Dockerfile of the support service was not found above the test output folder.");
    }
}
