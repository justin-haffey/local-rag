using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json;
using LocalRag.Infrastructure.Sqlite;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LocalRag.Host.Tests;

/// <summary>Supplies real owned fault conditions and lifetime only; the operator authenticates and verifies behavior in the browser.</summary>
[SupportedOSPlatform("windows")]
public sealed class BrowserFailureRecoveryHarnessTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private const string NormalToken = "browser-fault-normal-token";
    private const string ManagementToken = "browser-fault-management-token";
    private const string SourceText = "# Coral reef\nA coral reef shelters a colorful parrotfish browserfaultmarker.";
    private const string DeniedText = "An owned folder becomes readable after permission recovery: permissionrecoverymarker.";

    [AllEnvironmentFact("LOCALRAG_P9_BROWSER_FAULT_HARNESS=1", "LOCALRAG_LANCEDB_NATIVE_MANIFEST", "LOCALRAG_P9_EXPECTED_HOST_SHA256")]
    public async Task OwnedAclAndProviderLockWithNaturalSessionExpiryBrowserHarness()
    {
        Assert.True(OperatingSystem.IsWindows(), "The owned ACL/lock fixture requires Windows.");
        await using var fixture = new Fixture();
        Exception? failure = null;
        IReadOnlyList<string> cleanupErrors = [];
        try
        {
            fixture.Prepare();
            await fixture.StartAsync();
            await fixture.WaitForOperatorAsync();
        }
        catch (Exception error) { failure = error; }
        finally { cleanupErrors = await fixture.FinishAsync(failure); }
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
        Assert.Empty(cleanupErrors);
        Assert.True(fixture.StoppedByOperator, "The browser operator must stop the fixture before its 35-minute deadline.");
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly Stopwatch _elapsed = Stopwatch.StartNew();
        private readonly List<object> _events = [];
        private readonly List<string> _cleanupErrors = [];
        private readonly string _runBase = Path.Combine(RepositoryRoot(), "artifacts", "runs", "p9-browser-failures-20261017", "fault");
        private FileStream? _competingLock;
        private DirectorySecurity? _restoreDacl;
        private string? _originalSddl;
        private bool _aclNeedsRestore;
        private bool _aclRestored;
        private WebApplication? _app;
        private SqliteDatabase? _database;
        private string _source = "";
        private string _denied = "";
        private string _project = "";
        private string _vectorPath = "";
        private string _lockPath = "";
        private string _controlRoot = "";
        private string _modelDirectory = "";
        private object? _identity;
        private bool _finished;
        internal string Root { get; }
        internal bool StoppedByOperator { get; private set; }

        internal Fixture() => Root = Path.Combine(_runBase, Guid.NewGuid().ToString("N"));

        internal void Prepare()
        {
            Assert.False(Directory.Exists(Root)); Assert.False(File.Exists(Root));
            ValidateRoot(); Directory.CreateDirectory(Root);
            var hostSha = HashFile(typeof(HostApplication).Assembly.Location);
            Assert.True(hostSha.Equals(Environment.GetEnvironmentVariable("LOCALRAG_P9_EXPECTED_HOST_SHA256"), StringComparison.OrdinalIgnoreCase), "The runtime Host differs from the approved unchanged production assembly.");
            var expectedManifestPath = Environment.GetEnvironmentVariable("LOCALRAG_LANCEDB_NATIVE_MANIFEST")!;
            var stagedManifestPath = Path.Combine(AppContext.BaseDirectory, "lancedb-native.manifest.json");
            using var expectedManifest = JsonDocument.Parse(File.ReadAllText(expectedManifestPath));
            using var stagedManifest = JsonDocument.Parse(File.ReadAllText(stagedManifestPath));
            var nativeSha = expectedManifest.RootElement.GetProperty("sha256").GetString()!;
            Assert.True(nativeSha.Equals(stagedManifest.RootElement.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase), "Stage the approved native package before this browser fixture.");
            var libraryFile = stagedManifest.RootElement.GetProperty("libraryFile").GetString()!;
            Assert.Equal(Path.GetFileName(libraryFile), libraryFile);
            Assert.Equal(nativeSha, HashFile(Path.Combine(AppContext.BaseDirectory, libraryFile)), ignoreCase: true);
            _modelDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LocalRag", "models", "bge-small-en-v1.5");
            Assert.True(File.Exists(Path.Combine(_modelDirectory, "model.onnx")) && File.Exists(Path.Combine(_modelDirectory, "vocab.txt")), "Existing real ONNX assets are required and remain read-only.");
            _identity = new
            {
                hostSha256 = hostSha,
                testAssemblySha256 = HashFile(typeof(BrowserFailureRecoveryHarnessTests).Assembly.Location),
                nativeManifestPath = expectedManifestPath,
                nativeManifestSha256 = HashFile(expectedManifestPath),
                stagedNativeManifestSha256 = HashFile(stagedManifestPath),
                nativeSha256 = nativeSha,
                modelDirectory = _modelDirectory,
                modelSha256 = HashFile(Path.Combine(_modelDirectory, "model.onnx")),
                vocabularySha256 = HashFile(Path.Combine(_modelDirectory, "vocab.txt")),
                productionSourceChanged = false,
                additionalTestSource = "src/tests/LocalRag.Host.Tests/BrowserFailureRecoveryHarnessTests.cs"
            };
            _source = CreateDirectory("readable source 日本語");
            _denied = CreateDirectory("owned denied reference");
            _project = CreateDirectory("chosen project");
            _vectorPath = CreateDirectory("vectors");
            _controlRoot = CreateDirectory("control");
            File.WriteAllText(Owned(Path.Combine(_source, "notes #1.md")), SourceText);
            File.WriteAllText(Owned(Path.Combine(_denied, "permission.txt")), DeniedText);
            PrepareAcl();
            _lockPath = Owned(Path.Combine(_vectorPath, ".localrag-exclusive.lock"));
            _competingLock = new FileStream(_lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            Assert.Throws<IOException>(() => { using var blocked = new FileStream(_lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); });
            Record("real-competing-file-lock-held", new { path = _lockPath, sameTestProcess = true, secondHost = false });
        }

        private void PrepareAcl()
        {
            const AccessControlSections full = AccessControlSections.Access | AccessControlSections.Owner | AccessControlSections.Group;
            var directory = new DirectoryInfo(Owned(_denied));
            _originalSddl = directory.GetAccessControl(full).GetSecurityDescriptorSddlForm(full);
            var originalDacl = directory.GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorSddlForm(AccessControlSections.Access);
            File.WriteAllText(Owned(Path.Combine(_controlRoot, "acl-original.sddl")), _originalSddl);
            _restoreDacl = new DirectorySecurity(); _restoreDacl.SetSecurityDescriptorSddlForm(originalDacl, AccessControlSections.Access);
            var changed = directory.GetAccessControl(AccessControlSections.Access);
            using var identity = WindowsIdentity.GetCurrent();
            changed.AddAccessRule(new FileSystemAccessRule(identity.User!, FileSystemRights.ListDirectory, InheritanceFlags.None, PropagationFlags.None, AccessControlType.Deny));
            _aclNeedsRestore = true;
            directory.SetAccessControl(changed);
            Assert.Throws<UnauthorizedAccessException>(() => { using var iterator = Directory.EnumerateFileSystemEntries(_denied).GetEnumerator(); iterator.MoveNext(); });
            Record("actual-list-directory-denial-established", new { path = _denied, onlyRightDenied = "ListDirectory", inherited = false });
        }

        internal async Task StartAsync()
        {
            _app = HostApplication.Create([
                "--contentRoot", Path.Combine(RepositoryRoot(), "src", "LocalRag.Host"), "--urls", "http://127.0.0.1:0", "--environment", "Production",
                "--LocalRag:DataDirectory", Owned(Path.Combine(Root, "data")), "--LocalRag:Authentication:Token", NormalToken,
                "--LocalRag:Management:Enabled", "true", "--LocalRag:Management:Token", ManagementToken,
                "--LocalRag:VectorStore:Provider", "LanceDb", "--LocalRag:VectorStore:LanceDb:Path", _vectorPath,
                "--LocalRag:Embedding:ModelDirectory", _modelDirectory,
                "--LocalRag:Indexing:StabilityIntervalMilliseconds", "0", "--LocalRag:Indexing:ReconciliationDispatchPollSeconds", "1"
            ]);
            await _app.StartAsync();
            _database = _app.Services.GetRequiredService<SqliteDatabase>();
            var address = _app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            var startedUtc = DateTimeOffset.UtcNow;
            await File.WriteAllTextAsync(Owned(Path.Combine(Root, "browser-connection.json")), JsonSerializer.Serialize(new
            {
                url = new Uri(new Uri(address), "/manage").ToString(),
                root = Root,
                sourceRoot = _source,
                deniedRoot = _denied,
                projectRoot = _project,
                testCredentials = new { token = NormalToken, managementToken = ManagementToken, fixtureOnly = true },
                authentication = "Use the unchanged browser sign-in form only; harness issues no ticket/cookie and never signs in programmatically.",
                startedUtc,
                deadlineUtc = startedUtc.AddMinutes(35),
                naturalSessionMinutes = 30,
                requiredRealWaitAfterUiSignInMinutes = 31,
                noClockOrCookieManipulation = true,
                releaseProviderLockFile = Control("release-provider-lock.txt"),
                restoreFolderAccessFile = Control("restore-folder-access.txt"),
                stopFile = Control("browser-complete.txt"),
                identity = _identity,
                installedProduct = false,
                newPackageRequired = false
            }, Json));
            Record("browser-ready-with-faults", new { startedUtc, deadlineUtc = startedUtc.AddMinutes(35), lifetimeOnly = true, manualBrowserAssertions = true });
        }

        internal async Task WaitForOperatorAsync()
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(35));
            while (!File.Exists(Control("browser-complete.txt")))
            {
                if (_competingLock is not null && File.Exists(Control("release-provider-lock.txt")))
                {
                    _competingLock.Dispose(); _competingLock = null;
                    Record("competing-provider-lock-released", new { path = _lockPath });
                }
                if (_aclNeedsRestore && File.Exists(Control("restore-folder-access.txt"))) RestoreAcl();
                await Task.Delay(250, deadline.Token);
            }
            StoppedByOperator = true;
            Record("operator-stop-requested", new { realElapsedSeconds = _elapsed.Elapsed.TotalSeconds });
        }

        private void RestoreAcl()
        {
            if (!_aclNeedsRestore) return;
            const AccessControlSections full = AccessControlSections.Access | AccessControlSections.Owner | AccessControlSections.Group;
            var directory = new DirectoryInfo(Owned(_denied));
            directory.SetAccessControl(_restoreDacl!);
            var restored = directory.GetAccessControl(full).GetSecurityDescriptorSddlForm(full);
            _aclRestored = restored == _originalSddl;
            Assert.Equal(_originalSddl, restored);
            Assert.Contains(Path.Combine(_denied, "permission.txt"), Directory.EnumerateFiles(_denied));
            Assert.Equal(DeniedText, File.ReadAllText(Path.Combine(_denied, "permission.txt")));
            _aclNeedsRestore = false;
            Record("owned-acl-restored", new { path = _denied, exactSddl = _aclRestored });
        }

        internal async Task<IReadOnlyList<string>> FinishAsync(Exception? failure)
        {
            if (_finished) return _cleanupErrors;
            _finished = true;
            try { _competingLock?.Dispose(); _competingLock = null; }
            catch (Exception error) { _cleanupErrors.Add("Competing lock: " + error); }
            try { RestoreAcl(); }
            catch (Exception error) { _cleanupErrors.Add("ACL restoration: " + error); }
            if (_app is not null)
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                try { await _app.StopAsync(timeout.Token); }
                catch (Exception error) { _cleanupErrors.Add("Host stop: " + error); }
                try { await _app.DisposeAsync(); }
                catch (Exception error) { _cleanupErrors.Add("Host disposal: " + error); }
            }
            try
            {
                if (_database is not null)
                {
                    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                    await using var connection = await _database.OpenAsync(timeout.Token);
                    SqliteConnection.ClearPool(connection);
                }
                if (Directory.Exists(_source)) Assert.Equal(SourceText, File.ReadAllText(Path.Combine(_source, "notes #1.md")));
                if (Directory.Exists(_denied)) Assert.Equal(DeniedText, File.ReadAllText(Path.Combine(_denied, "permission.txt")));
                if (File.Exists(_lockPath)) { using var available = new FileStream(_lockPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None); }
            }
            catch (Exception error) { _cleanupErrors.Add("Final source/pool/lock verification: " + error); }
            Exception? evidenceFailure = null;
            try
            {
                if (Directory.Exists(Root))
                {
                    var files = Directory.EnumerateFiles(Root, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = false }).Select(path => new { path = Path.GetRelativePath(Root, path), bytes = new FileInfo(path).Length, sha256 = HashFile(path) }).ToArray();
                    await File.WriteAllTextAsync(Path.Combine(Root, "manifest.json"), JsonSerializer.Serialize(new { files, retention = "Keep all owned files/data; Luna independently verifies original ACL/sentinels/lock release." }, Json));
                }
            }
            catch (Exception error) { evidenceFailure = error; _cleanupErrors.Add("Manifest: " + error); }
            if (Directory.Exists(Root)) await File.WriteAllTextAsync(Path.Combine(Root, "outcome.json"), JsonSerializer.Serialize(new
            {
                passed = failure is null && _cleanupErrors.Count == 0 && StoppedByOperator,
                failure = failure?.ToString(),
                evidenceFailure = evidenceFailure?.ToString(),
                stoppedByOperator = StoppedByOperator,
                actualElapsedSeconds = _elapsed.Elapsed.TotalSeconds,
                identity = _identity,
                browserAssertions = "Operator DOM/screenshots/sign-in and expiry timestamps are separate evidence; harness success alone proves none of them.",
                clock = "Production system clock; no TimeProvider/cookie mutation or automatic sign-in.",
                events = _events,
                cleanupErrors = _cleanupErrors,
                cleanup = new { deniedDirectory = _denied, originalSddl = string.IsNullOrEmpty(_controlRoot) ? null : Path.Combine(_controlRoot, "acl-original.sddl"), aclRestoredExactly = _aclRestored, sourceRoot = _source, lockPath = _lockPath, competingLockDisposed = _competingLock is null },
                installedProduct = false,
                productionSourceChanged = false,
                testOnlyDeltaFromCandidate5 = "BrowserFailureRecoveryHarnessTests.cs and new plan/evidence only"
            }, Json));
            return _cleanupErrors;
        }

        public async ValueTask DisposeAsync() { await FinishAsync(null); }

        private string Control(string name) => Owned(Path.Combine(_controlRoot, name));
        private string CreateDirectory(string name) { var path = Owned(Path.Combine(Root, name)); Assert.False(Directory.Exists(path)); Directory.CreateDirectory(path); return path; }
        private string Owned(string path)
        {
            ValidateRoot(); var resolved = Path.GetFullPath(path);
            if (!resolved.StartsWith(Path.GetFullPath(Root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Fixture mutation escaped its owned GUID root.");
            EnsureNoReparseAncestors(resolved); return resolved;
        }
        private void ValidateRoot()
        {
            if (!Path.GetFullPath(Root).StartsWith(Path.GetFullPath(_runBase) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Fixture root escaped its intended artifacts directory.");
            EnsureNoReparseAncestors(Root);
        }
        private static void EnsureNoReparseAncestors(string path)
        {
            for (var directory = new DirectoryInfo(Path.GetFullPath(path)); directory is not null; directory = directory.Parent)
                if (directory.Exists && (directory.Attributes & FileAttributes.ReparsePoint) != 0) throw new InvalidOperationException("Fixture operations cannot traverse a pre-existing reparse ancestor.");
        }
        private void Record(string stage, object detail)
        {
            _events.Add(new { utc = DateTimeOffset.UtcNow, realElapsedSeconds = _elapsed.Elapsed.TotalSeconds, stage, detail });
            File.WriteAllText(Owned(Path.Combine(Root, "fixture-state.json")), JsonSerializer.Serialize(new { events = _events, providerLockHeld = _competingLock is not null, aclRestored = _aclRestored }, Json));
        }
    }

    private static string HashFile(string path) { using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read); return Convert.ToHexString(SHA256.HashData(stream)); }
    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory); while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "LocalRag.sln"))) directory = directory.Parent;
        return directory!.FullName;
    }
}
