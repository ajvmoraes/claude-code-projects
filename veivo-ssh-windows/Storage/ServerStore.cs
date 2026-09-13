using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using VeivoSSH.Models;

namespace VeivoSSH.Storage;

public sealed class ServerStore
{
    public ObservableCollection<SSHServer> Servers { get; } = new();

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public ServerStore() => Load();

    public void Load()
    {
        Servers.Clear();
        if (!File.Exists(AppPaths.ServersFilePath)) return;
        try
        {
            var json = File.ReadAllText(AppPaths.ServersFilePath);
            var loaded = JsonSerializer.Deserialize<List<SSHServer>>(json, JsonOptions) ?? new();
            foreach (var server in loaded) Servers.Add(server);
        }
        catch
        {
            // Corrupt or unreadable file: start fresh rather than crash the app.
        }
    }

    public void Save()
    {
        var json = JsonSerializer.Serialize(Servers.ToList(), JsonOptions);
        File.WriteAllText(AppPaths.ServersFilePath, json);
    }

    public void Add(SSHServer server)
    {
        Servers.Add(server);
        Save();
    }

    public void Update(SSHServer updated)
    {
        var index = IndexOf(updated.Id);
        if (index < 0) return;
        Servers[index] = updated;
        Save();
    }

    public void Delete(SSHServer server)
    {
        var index = IndexOf(server.Id);
        if (index < 0) return;
        Servers.RemoveAt(index);
        CredentialStore.DeletePassword(server.Id);
        Save();
    }

    public void Duplicate(SSHServer server)
    {
        var copy = new SSHServer
        {
            Id = Guid.NewGuid(),
            Name = server.Name + " (cópia)",
            Host = server.Host,
            Port = server.Port,
            Username = server.Username,
            AuthMethod = server.AuthMethod,
            IdentityFilePath = server.IdentityFilePath,
            ProxyJump = server.ProxyJump,
            ExtraArgs = server.ExtraArgs,
            Group = server.Group,
            Notes = server.Notes
        };
        Servers.Add(copy);
        Save();
    }

    public void ToggleFavorite(SSHServer server)
    {
        var index = IndexOf(server.Id);
        if (index < 0) return;
        Servers[index].IsFavorite = !Servers[index].IsFavorite;
        Save();
    }

    /// <summary>Skips exact-ID duplicates already present (re-importing the same backup is a no-op for those).</summary>
    public void Merge(IEnumerable<SSHServer> imported)
    {
        var existingIds = Servers.Select(s => s.Id).ToHashSet();
        foreach (var server in imported)
        {
            if (existingIds.Add(server.Id))
            {
                Servers.Add(server);
            }
        }
        Save();
    }

    private int IndexOf(Guid id)
    {
        for (int i = 0; i < Servers.Count; i++)
        {
            if (Servers[i].Id == id) return i;
        }
        return -1;
    }
}
