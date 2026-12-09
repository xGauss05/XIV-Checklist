using System;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using XivChecklist.Windows;

namespace XivChecklist;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IPlayerState PlayerState { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;

    private const string CommandName = "/checklist";
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(1);

    private readonly WindowSystem windowSystem = new("XivChecklist");
    private readonly MainWindow mainWindow;
    private DateTime lastRefreshUtc = DateTime.MinValue;

    public Configuration Configuration { get; }

    public CharacterChecklist? CurrentChecklist { get; private set; }

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();

        mainWindow = new MainWindow(this);
        windowSystem.AddWindow(mainWindow);

        CommandManager.AddHandler(CommandName, new CommandInfo((_, _) => mainWindow.Toggle())
        {
            HelpMessage = "Toggles the checklist for the current character.",
        });

        PluginInterface.UiBuilder.Draw += windowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi += mainWindow.Toggle;
        Framework.Update += OnFrameworkUpdate;
    }

    public void Dispose()
    {
        Framework.Update -= OnFrameworkUpdate;
        PluginInterface.UiBuilder.OpenMainUi -= mainWindow.Toggle;
        PluginInterface.UiBuilder.Draw -= windowSystem.Draw;

        windowSystem.RemoveAllWindows();
        CommandManager.RemoveHandler(CommandName);
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        var now = DateTime.UtcNow;
        if (now - lastRefreshUtc < RefreshInterval)
            return;

        lastRefreshUtc = now;
        CurrentChecklist = LoadCurrentCharacter();

        if (CurrentChecklist != null)
            ApplyResets(CurrentChecklist, now);
    }

    private CharacterChecklist? LoadCurrentCharacter()
    {
        if (!PlayerState.IsLoaded || PlayerState.ContentId == 0)
            return null;

        if (!Configuration.Characters.TryGetValue(PlayerState.ContentId, out var list))
        {
            list = new CharacterChecklist();
            Configuration.Characters[PlayerState.ContentId] = list;
        }

        var name = PlayerState.CharacterName.ToString();
        var world = PlayerState.HomeWorld.IsValid ? PlayerState.HomeWorld.Value.Name.ToString() : string.Empty;
        if (list.CharacterName != name || list.WorldName != world)
        {
            list.CharacterName = name;
            list.WorldName = world;
            Configuration.Save();
        }

        return list;
    }

    private void ApplyResets(CharacterChecklist list, DateTime nowUtc)
    {
        var changed = false;
        foreach (var item in list.Items)
        {
            if (ResetSchedule.ShouldReset(item, nowUtc))
            {
                item.SetDone(false);
                changed = true;
            }
        }

        if (changed)
            Configuration.Save();
    }
}
