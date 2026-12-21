using System;
using System.Collections;
using UnityEngine;

public sealed class MoonDirector : MonoBehaviour
{
    MoonConfig config;
    DialogueRouter router;
    public string ConfigError { get; private set; }
    public bool Configured => config != null;
    public bool StartLocal => Configured && config.provider == "ollama";
    public string ModelLabel => config == null ? "CONFIG ERROR" : config.model;

    void Awake()
    {
        config = MoonConfig.Load(out var error);
        ConfigError = error;
        router = new DialogueRouter(Configured ? new OllamaProvider(config) : null);
    }

    public MoonMatch CreateMatch(int seed, bool first, IMatchTrace trace)
        => new MoonMatch(seed, first, null, trace, config?.weights);

    public DialogueRouter Router => router;

    [Serializable] public sealed class Dialogue
    {
        [NonSerialized] internal bool scripted;
        public string move;
        public string line;
        public string basis;
    }

}
