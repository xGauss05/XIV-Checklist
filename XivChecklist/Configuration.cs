using System;
using System.Collections.Generic;
using Dalamud.Configuration;

namespace XivChecklist;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    public Dictionary<ulong, CharacterChecklist> Characters { get; set; } = new();

    public void Save() => Plugin.PluginInterface.SavePluginConfig(this);
}
