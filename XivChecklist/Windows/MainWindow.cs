using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace XivChecklist.Windows;

public class MainWindow : Window
{
    private const int MaxTextLength = 256;
    private static readonly ResetType[] ResetTypes = Enum.GetValues<ResetType>();
    private static readonly string[] ResetLabels = ResetTypes.Select(r => r.Label()).ToArray();

    private readonly Plugin plugin;

    private string newItemText = string.Empty;
    private int newItemResetIndex;

    private Guid? editingId;
    private string editingText = string.Empty;
    private bool focusEditField;

    private Action? pendingListChange;

    public MainWindow(Plugin plugin)
        : base("Checklist##XivChecklistMain")
    {
        this.plugin = plugin;
        Size = new Vector2(420, 380);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(320, 200),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
    }

    private void Save() => plugin.Configuration.Save();

    public override void Draw()
    {
        var list = plugin.CurrentChecklist;
        if (list == null)
        {
            ImGui.TextWrapped("Log in with a character to see its checklist.");
            return;
        }

        DrawHeader(list);
        DrawAddRow(list);
        ImGui.Separator();
        DrawItems(list);
    }

    private static void DrawHeader(CharacterChecklist list)
    {
        ImGui.TextColored(ImGuiColors.DalamudGrey, list.DisplayName);

        var now = DateTime.UtcNow;
        var daily = ResetSchedule.FormatRemaining(ResetSchedule.NextDailyReset(now) - now);
        var weekly = ResetSchedule.FormatRemaining(ResetSchedule.NextWeeklyReset(now) - now);
        ImGui.TextColored(ImGuiColors.DalamudGrey, $"Daily reset in {daily}  ·  weekly in {weekly}");
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Server time (UTC). Daily: 15:00. Weekly: Tuesday 08:00.");
    }

    private void DrawAddRow(CharacterChecklist list)
    {
        var style = ImGui.GetStyle();
        var comboWidth = 110 * ImGuiHelpers.GlobalScale;
        var buttonWidth = ImGui.CalcTextSize("Add").X + style.FramePadding.X * 2;
        var inputWidth = ImGui.GetContentRegionAvail().X - comboWidth - buttonWidth - style.ItemSpacing.X * 2;

        ImGui.SetNextItemWidth(Math.Max(inputWidth, 80));
        var submitted = ImGui.InputTextWithHint("##newItem", "New entry...", ref newItemText, MaxTextLength,
                                                ImGuiInputTextFlags.EnterReturnsTrue);

        ImGui.SameLine();
        ImGui.SetNextItemWidth(comboWidth);
        ImGui.Combo("##newItemReset", ref newItemResetIndex, ResetLabels, ResetLabels.Length);

        ImGui.SameLine();
        submitted |= ImGui.Button("Add");

        if (!submitted || string.IsNullOrWhiteSpace(newItemText))
            return;

        list.Items.Add(new ChecklistItem { Text = newItemText.Trim(), Reset = ResetTypes[newItemResetIndex] });
        Save();
        newItemText = string.Empty;
        ImGui.SetKeyboardFocusHere(-1);
    }

    private void DrawItems(CharacterChecklist list)
    {
        using var child = ImRaii.Child("##items", Vector2.Zero);
        if (!child.Success)
            return;

        if (list.Items.Count == 0)
        {
            ImGui.TextColored(ImGuiColors.DalamudGrey, "No entries yet.");
            return;
        }

        using (var table = ImRaii.Table("##itemsTable", 3, ImGuiTableFlags.RowBg | ImGuiTableFlags.PadOuterX))
        {
            if (!table.Success)
                return;

            ImGui.TableSetupColumn("##check", ImGuiTableColumnFlags.WidthFixed);
            ImGui.TableSetupColumn("##text", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("##actions", ImGuiTableColumnFlags.WidthFixed);

            for (var i = 0; i < list.Items.Count; i++)
                DrawItemRow(list, i);
        }

        if (pendingListChange != null)
        {
            pendingListChange();
            pendingListChange = null;
            Save();
        }
    }

    private void DrawItemRow(CharacterChecklist list, int index)
    {
        var item = list.Items[index];
        using var id = ImRaii.PushId(item.Id.ToString());

        ImGui.TableNextRow();

        ImGui.TableNextColumn();
        var done = item.Done;
        if (ImGui.Checkbox("##done", ref done))
            ToggleDone(item);

        ImGui.TableNextColumn();
        if (editingId == item.Id)
        {
            DrawEditField(item);
        }
        else
        {
            ImGui.AlignTextToFramePadding();
            using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled), item.Done))
                ImGui.TextWrapped(item.Text);

            if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
                ToggleDone(item);
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip("Click: check/uncheck · Right-click: more options");

            DrawContextMenu(list, index);
        }

        ImGui.TableNextColumn();
        DrawResetTag(item.Reset);
        ImGui.SameLine();
        if (ImGuiComponents.IconButton("##delete", FontAwesomeIcon.Trash))
            RequestDelete(list, item);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Delete");
    }

    private void DrawContextMenu(CharacterChecklist list, int index)
    {
        using var popup = ImRaii.ContextPopupItem("##itemMenu");
        if (!popup.Success)
            return;

        var item = list.Items[index];

        if (ImGui.MenuItem("Edit text"))
        {
            editingId = item.Id;
            editingText = item.Text;
            focusEditField = true;
        }

        using (var menu = ImRaii.Menu("Reset"))
        {
            if (menu.Success)
            {
                foreach (var reset in ResetTypes)
                {
                    if (ImGui.MenuItem(reset.Label(), string.Empty, item.Reset == reset))
                    {
                        item.Reset = reset;
                        Save();
                    }
                }
            }
        }

        if (ImGui.MenuItem("Move up", string.Empty, false, index > 0))
            pendingListChange = () => Swap(list, index, index - 1);
        if (ImGui.MenuItem("Move down", string.Empty, false, index < list.Items.Count - 1))
            pendingListChange = () => Swap(list, index, index + 1);

        ImGui.Separator();
        if (ImGui.MenuItem("Delete"))
            RequestDelete(list, item);
    }

    private void DrawEditField(ChecklistItem item)
    {
        if (focusEditField)
        {
            ImGui.SetKeyboardFocusHere();
            focusEditField = false;
        }

        ImGui.SetNextItemWidth(-1);
        if (ImGui.InputText("##edit", ref editingText, MaxTextLength, ImGuiInputTextFlags.EnterReturnsTrue))
        {
            if (!string.IsNullOrWhiteSpace(editingText))
            {
                item.Text = editingText.Trim();
                Save();
            }

            editingId = null;
        }
        else if (ImGui.IsItemDeactivated())
        {
            editingId = null;
        }
    }

    private static void DrawResetTag(ResetType reset)
    {
        var slotWidth = Math.Max(ImGui.CalcTextSize(ResetType.Daily.Label()).X, ImGui.CalcTextSize(ResetType.Weekly.Label()).X);
        var labelWidth = 0f;

        ImGui.AlignTextToFramePadding();
        if (reset != ResetType.None)
        {
            var label = reset.Label();
            ImGui.TextColored(reset == ResetType.Daily ? ImGuiColors.HealerGreen : ImGuiColors.TankBlue, label);
            ImGui.SameLine(0, 0);
            labelWidth = ImGui.CalcTextSize(label).X;
        }

        ImGui.Dummy(new Vector2(slotWidth - labelWidth, ImGui.GetTextLineHeight()));
    }

    private void ToggleDone(ChecklistItem item)
    {
        item.SetDone(!item.Done);
        Save();
    }

    private void RequestDelete(CharacterChecklist list, ChecklistItem item)
    {
        pendingListChange = () =>
        {
            list.Items.Remove(item);
            if (editingId == item.Id)
                editingId = null;
        };
    }

    private static void Swap(CharacterChecklist list, int a, int b) =>
        (list.Items[a], list.Items[b]) = (list.Items[b], list.Items[a]);
}
