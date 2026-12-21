using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using MoonshiftAI;

[Serializable]
public sealed class MoonConfig
{
    public string model = "qwen3.5:9b";
    public int port = 11434;
    public string provider = "ollama";
    public float temperature = .42f;
    public int maxTokens = 96;
    public int timeoutSeconds = 34;
    public AiWeights weights = new AiWeights();

    public const string FileName = "moonshift.config.json";
    static readonly Regex ModelTag = new Regex(@"\A[A-Za-z0-9][A-Za-z0-9_./-]{0,100}:[A-Za-z0-9][A-Za-z0-9_.-]{0,63}\z",RegexOptions.CultureInvariant);

    public static string NextToProjectOrPlayer()
    {
        return Path.Combine(Path.GetDirectoryName(Application.dataPath),FileName);
    }

    public static MoonConfig Parse(string json)
    {
        if(string.IsNullOrWhiteSpace(json)||json.Length>4096||!json.TrimStart().StartsWith("{",StringComparison.Ordinal))
            throw new FormatException("Expected a small JSON object.");
        var c=new MoonConfig();
        JsonUtility.FromJsonOverwrite(json,c);
        if(!IsModelTag(c.model))throw new FormatException("Use a local Ollama model tag such as qwen3.5:9b, not a file path or cloud tag.");
        if(c.port<1||c.port>65535)throw new FormatException("The Ollama port must be between 1 and 65535.");
        if(c.provider!="ollama" && c.provider!="rules")throw new FormatException("Use rules or ollama.");
        if(!(c.temperature>=0 && c.temperature<=2) || c.maxTokens<16 || c.maxTokens>512 ||
           c.timeoutSeconds<1 || c.timeoutSeconds>34)
            throw new FormatException("Invalid temperature, token limit or deadline.");
        if(c.weights==null)throw new FormatException("Expected weights object.");
        c.weights=c.weights.Snapshot();
        return c;
    }

    public static bool IsModelTag(string tag)
    {
        if(string.IsNullOrEmpty(tag)||!ModelTag.IsMatch(tag)||tag.Contains("..")||tag.Contains("//"))return false;
        string t=tag.ToLowerInvariant();
        return !t.Contains("-cloud")&&!t.EndsWith(":cloud",StringComparison.Ordinal)&&!t.StartsWith("cloud/",StringComparison.Ordinal);
    }

    public static MoonConfig Load(out string error)
    {
        error=null;
        try
        {
            var path=NextToProjectOrPlayer();
            if(!File.Exists(path))return new MoonConfig();
            if(new FileInfo(path).Length>4096)throw new FormatException("The config file exceeds 4 KiB.");
            return Parse(File.ReadAllText(path));
        }
        catch(Exception e) when(e is IOException||e is UnauthorizedAccessException||e is FormatException||e is ArgumentException||e is NotSupportedException)
        {
            error="AI off: invalid or unreadable "+FileName+". "+((e is FormatException)?e.Message:"Check the file beside the game.");
            return null;
        }
    }

    public string Api(string route)=>"http://127.0.0.1:"+port+"/api/"+route;
}
