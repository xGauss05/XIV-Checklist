using System;
using System.Collections.Generic;

namespace XivChecklist;

public enum ResetType
{
    None = 0,
    Daily = 1,
    Weekly = 2,
}

public static class ResetTypeExtensions
{
    public static string Label(this ResetType reset) => reset switch
    {
        ResetType.Daily => "Daily",
        ResetType.Weekly => "Weekly",
        _ => "No reset",
    };
}

[Serializable]
public class ChecklistItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Text { get; set; } = string.Empty;
    public ResetType Reset { get; set; } = ResetType.None;
    public bool Done { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public void SetDone(bool done)
    {
        Done = done;
        CompletedAtUtc = done ? DateTime.UtcNow : null;
    }
}

[Serializable]
public class CharacterChecklist
{
    public string CharacterName { get; set; } = string.Empty;
    public string WorldName { get; set; } = string.Empty;
    public List<ChecklistItem> Items { get; set; } = new();

    public string DisplayName => string.IsNullOrEmpty(WorldName) ? CharacterName : $"{CharacterName} @ {WorldName}";
}
