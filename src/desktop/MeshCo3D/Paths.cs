using System;
using System.IO;

namespace MeshCo3D;

internal static class Paths
{
    public static readonly string AppDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    public static readonly string ProjectRoot = ResolveProjectRoot();

    private static string ResolveProjectRoot()
    {
        DirectoryInfo current = new DirectoryInfo(AppDir);
        while (current != null)
        {
            if (string.Equals(current.Name, "MeshCo3D", StringComparison.OrdinalIgnoreCase))
            {
                return current.FullName;
            }
            current = current.Parent;
        }
        return AppDir;
    }

    public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MeshCo3D");

    // Migração de uma cópia: o perfil legado permanece intacto para recuperação.
    public static readonly string LegacyDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "3D Browser Pro");

    public static readonly string ProfileDir = Path.Combine(DataDir, "perfil");

    public static readonly string SettingsFile = Path.Combine(DataDir, "settings.json");

    private static bool IsTransientDirectory(string name)
    {
        return string.Equals(name, "Cache", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "Code Cache", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "GPUCache", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "GrShaderCache", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "DawnCache", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "ShaderCache", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsTransientFile(string name)
    {
        return name.StartsWith("Singleton", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "DevToolsActivePort", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "LOCK", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "lockfile", StringComparison.OrdinalIgnoreCase);
    }

    private static void CopyLegacyDirectory(string source, string destination, bool isRoot)
    {
        Directory.CreateDirectory(destination);

        foreach (string file in Directory.GetFiles(source))
        {
            string name = Path.GetFileName(file);
            if (IsTransientFile(name) || (isRoot && string.Equals(name, "log.txt", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            string target = Path.Combine(destination, name);
            if (File.Exists(target))
            {
                continue;
            }

            try
            {
                File.Copy(file, target, overwrite: false);
            }
            catch (Exception ex)
            {
                Log.Warn("migration.data", "Não foi possível copiar um arquivo do perfil antigo: " + ex.GetType().Name + " (" + name + ")");
            }
        }

        foreach (string directory in Directory.GetDirectories(source))
        {
            string name = Path.GetFileName(directory);
            if (IsTransientDirectory(name) || (isRoot && string.Equals(name, "Logs", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            CopyLegacyDirectory(directory, Path.Combine(destination, name), isRoot: false);
        }
    }

    public static string In(string relative)
    {
        return Path.Combine(AppDir, relative);
    }

    public static string UriOf(string path)
    {
        return new Uri(Path.GetFullPath(path)).AbsoluteUri;
    }

    public static void EnsureData()
    {
        if (!Directory.Exists(ProfileDir) && Directory.Exists(LegacyDataDir))
        {
            Directory.CreateDirectory(DataDir);
            Log.Info("migration.data", "Copiando configurações e perfil local antigo para MeshCo3D; diretório original preservado.");
            CopyLegacyDirectory(LegacyDataDir, DataDir, isRoot: true);
            Log.Info("migration.data", "Cópia do perfil legado concluída. Caches temporários e logs antigos foram omitidos.");
        }

        if (!Directory.Exists(DataDir))
        {
            Directory.CreateDirectory(DataDir);
        }
        if (!Directory.Exists(ProfileDir))
        {
            Directory.CreateDirectory(ProfileDir);
        }
    }
}
