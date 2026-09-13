using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VeivoSSH.Models;

/// <summary>
/// String values (see <see cref="SSHAuthMethodJsonConverter"/>) match the Mac/iOS
/// apps' Swift enum raw values exactly (Swift's `Codable` for a String-backed enum
/// encodes the case name itself), so backup files interchange cleanly.
/// "AgentOrDefault" exists only for round-tripping a Mac-exported server that used
/// it — Windows offers just Key/Password, same as the Mac's own UI.
/// </summary>
[JsonConverter(typeof(SSHAuthMethodJsonConverter))]
public enum SSHAuthMethod
{
    Key,
    Password,
    AgentOrDefault
}

public sealed class SSHAuthMethodJsonConverter : JsonConverter<SSHAuthMethod>
{
    public override SSHAuthMethod Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetString() switch
        {
            "key" => SSHAuthMethod.Key,
            "password" => SSHAuthMethod.Password,
            _ => SSHAuthMethod.AgentOrDefault
        };

    public override void Write(Utf8JsonWriter writer, SSHAuthMethod value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value switch
        {
            SSHAuthMethod.Key => "key",
            SSHAuthMethod.Password => "password",
            _ => "agentOrDefault"
        });
}

public static class SSHAuthMethodExtensions
{
    public static string Label(this SSHAuthMethod method) => method switch
    {
        SSHAuthMethod.Key => "Chave SSH",
        SSHAuthMethod.Password => "Senha",
        _ => method.ToString()
    };
}

public sealed class SSHServer
{
    [JsonPropertyName("id")] public Guid Id { get; set; } = Guid.NewGuid();
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("host")] public string Host { get; set; } = "";
    [JsonPropertyName("port")] public int Port { get; set; } = 22;
    [JsonPropertyName("username")] public string Username { get; set; } = "";
    [JsonPropertyName("authMethod")] public SSHAuthMethod AuthMethod { get; set; } = SSHAuthMethod.Key;
    [JsonPropertyName("identityFilePath")] public string IdentityFilePath { get; set; } = "";
    [JsonPropertyName("proxyJump")] public string ProxyJump { get; set; } = "";
    [JsonPropertyName("extraArgs")] public string ExtraArgs { get; set; } = "";
    [JsonPropertyName("group")] public string Group { get; set; } = "";
    [JsonPropertyName("notes")] public string Notes { get; set; } = "";
    [JsonPropertyName("isFavorite")] public bool IsFavorite { get; set; }

    public string DisplayTarget => string.IsNullOrEmpty(Username) ? Host : $"{Username}@{Host}";

    public string Subtitle => Port == 22 ? DisplayTarget : $"{DisplayTarget}:{Port}";

    /// <summary>
    /// Arguments for Windows' built-in `ssh.exe` (C:\Windows\System32\OpenSSH\ssh.exe),
    /// which this app spawns as a real child process via ConPTY — same approach as the
    /// Mac app, made possible because Windows desktop apps can freely spawn processes.
    /// </summary>
    public List<string> BuildSSHArguments()
    {
        var args = new List<string>();
        if (Port != 22)
        {
            args.Add("-p");
            args.Add(Port.ToString());
        }
        if (AuthMethod == SSHAuthMethod.Key && !string.IsNullOrWhiteSpace(IdentityFilePath))
        {
            args.Add("-i");
            args.Add(Environment.ExpandEnvironmentVariables(IdentityFilePath));
        }
        if (!string.IsNullOrWhiteSpace(ProxyJump))
        {
            args.Add("-J");
            args.Add(ProxyJump.Trim());
        }
        if (!string.IsNullOrWhiteSpace(ExtraArgs))
        {
            args.AddRange(ExtraArgs.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
        args.Add(DisplayTarget);
        return args;
    }

    public string ShellCommandDescription() => "ssh " + string.Join(' ', BuildSSHArguments().Select(QuoteIfNeeded));

    private static string QuoteIfNeeded(string arg) => arg.Contains(' ') ? $"\"{arg}\"" : arg;
}
