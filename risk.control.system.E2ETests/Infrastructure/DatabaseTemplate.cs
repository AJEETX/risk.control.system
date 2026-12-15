using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace risk.control.system.E2ETests.Infrastructure;

/// <summary>
/// Seeding a brand-new database takes minutes. After the first seeded start, a copy of the pristine database
/// is kept next to the test binaries and copied in on later runs, so the app starts in seconds.
/// The copy is rebuilt automatically when anything that shapes the seeded data changes
/// (Seeds/, Models/, appsettings*.json, the seed environment), or when deleted (E2E_REFRESH_TEMPLATE=true).
/// </summary>
internal sealed class DatabaseTemplate
{
    private readonly string _templateFile;
    private readonly string _hashFile;
    private readonly string _documentFiles;
    private readonly string _templateDocumentsDirectory;
    private readonly string _fingerprint;

    public DatabaseTemplate(string projectDir, IReadOnlyDictionary<string, string?> seedEnvironment)
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "e2e-db-template");
        Directory.CreateDirectory(dir);
        _templateFile = Path.Combine(dir, "seeded.db");
        _hashFile = Path.Combine(dir, "seeded.db.sha256");
        _documentFiles = Path.Combine(dir, "seeded-document-files.txt");
        _templateDocumentsDirectory = Path.Combine(dir, "documents");
        _fingerprint = Fingerprint(projectDir, seedEnvironment);
    }

    public bool IsValid =>
        !TestSettings.RefreshTemplate
        && File.Exists(_templateFile)
        && File.Exists(_hashFile)
        && File.Exists(_documentFiles)
        && File.ReadAllText(_hashFile).Trim() == _fingerprint
        && File.ReadAllLines(_documentFiles).All(path => File.Exists(ResolvePathUnder(_templateDocumentsDirectory, path)));

    /// <summary>Copies the seeded database and its referenced image files so the app skips seeding.</summary>
    public void CopyTo(string dbFile, string projectDir)
    {
        File.Copy(_templateFile, dbFile, overwrite: true);
        var destinationRoot = Path.Combine(projectDir, "Document");
        foreach (var relativePath in File.ReadAllLines(_documentFiles))
        {
            var sourcePath = ResolvePathUnder(_templateDocumentsDirectory, relativePath);
            var destinationPath = ResolvePathUnder(destinationRoot, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            File.Copy(sourcePath, destinationPath, overwrite: true);
        }
    }

    /// <summary>Snapshots the freshly seeded database and the image files referenced by its seed records.</summary>
    public void SaveFrom(string dbFile, string projectDir)
    {
        if (File.Exists(_templateFile))
        {
            File.Delete(_templateFile);
        }

        using (var connection = new SqliteConnection($"Data Source={dbFile};Mode=ReadOnly;Pooling=False"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "VACUUM INTO $path";
            command.Parameters.AddWithValue("$path", _templateFile);
            command.ExecuteNonQuery();
        }

        CacheSeededDocumentFiles(dbFile, projectDir);
        File.WriteAllText(_hashFile, _fingerprint);
    }

    private void CacheSeededDocumentFiles(string dbFile, string projectDir)
    {
        var relativePaths = ReadSeededDocumentPaths(dbFile);
        foreach (var previousPath in File.Exists(_documentFiles) ? File.ReadAllLines(_documentFiles) : Array.Empty<string>())
        {
            var cachedPath = ResolvePathUnder(_templateDocumentsDirectory, previousPath);
            if (File.Exists(cachedPath))
            {
                File.Delete(cachedPath);
            }
        }

        var sourceRoot = Path.Combine(projectDir, "Document");
        foreach (var relativePath in relativePaths)
        {
            var sourcePath = ResolvePathUnder(sourceRoot, relativePath);
            if (!File.Exists(sourcePath))
            {
                throw new FileNotFoundException($"Seeded image file referenced by the E2E database was not found: Document/{relativePath}", sourcePath);
            }

            var cachedPath = ResolvePathUnder(_templateDocumentsDirectory, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(cachedPath)!);
            File.Copy(sourcePath, cachedPath, overwrite: true);
        }

        File.WriteAllLines(_documentFiles, relativePaths);
    }

    private static string[] ReadSeededDocumentPaths(string dbFile)
    {
        using var connection = new SqliteConnection($"Data Source={dbFile};Mode=ReadOnly;Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT DocumentUrl FROM ClientCompany "
            + "UNION ALL SELECT DocumentUrl FROM Vendor "
            + "UNION ALL SELECT ProfilePictureUrl FROM AspNetUsers";
        using var reader = command.ExecuteReader();
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (reader.Read())
        {
            if (reader.IsDBNull(0))
            {
                continue;
            }

            var path = reader.GetString(0).Replace('\\', '/');
            const string documentPrefix = "Document/";
            if (path.StartsWith(documentPrefix, StringComparison.OrdinalIgnoreCase) && path.Length > documentPrefix.Length)
            {
                paths.Add(path[documentPrefix.Length..]);
            }
        }

        return paths.OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static string ResolvePathUnder(string root, string relativePath)
    {
        var fullRoot = Path.GetFullPath(root);
        var fullPath = Path.GetFullPath(Path.Combine(fullRoot, relativePath.Replace('/', Path.DirectorySeparatorChar)));
        var rootWithSeparator = fullRoot.EndsWith(Path.DirectorySeparatorChar.ToString()) ? fullRoot : fullRoot + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Seeded document path is outside the expected directory: {relativePath}");
        }

        return fullPath;
    }

    private static string Fingerprint(string projectDir, IReadOnlyDictionary<string, string?> seedEnvironment)
    {
        using var sha = SHA256.Create();
        var files = new[] { "Seeds", "Models", Path.Combine("wwwroot", "seed") }
            .Select(d => Path.Combine(projectDir, d))
            .Where(Directory.Exists)
            .SelectMany(d => Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories))
            .Concat(Directory.EnumerateFiles(projectDir, "appsettings*.json"))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            var name = Encoding.UTF8.GetBytes(Path.GetRelativePath(projectDir, file).ToLowerInvariant());
            sha.TransformBlock(name, 0, name.Length, null, 0);
            var content = File.ReadAllBytes(file);
            sha.TransformBlock(content, 0, content.Length, null, 0);
        }

        foreach (var (key, value) in seedEnvironment.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            var bytes = Encoding.UTF8.GetBytes($"{key}={value}\n");
            sha.TransformBlock(bytes, 0, bytes.Length, null, 0);
        }

        sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        return Convert.ToHexString(sha.Hash!);
    }
}
