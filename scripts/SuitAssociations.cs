using BmSDK;
using BmSDK.BmGame;
using System;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;

public partial class BatSignalSelector
{
    string candidateSuit = "", appliedSuit = "";
    long candidateSince;
    long readySince;
    bool wasAuto;
    readonly HashSet<string> discovered = new(StringComparer.OrdinalIgnoreCase);
    void ResetSuitAssociation() { candidateSuit = appliedSuit = ""; candidateSince = 0; readySince = 0; wasAuto = false; }
    void MatchingChanged() { ResetCandidate(); appliedSuit = ""; wasAuto = s_tabMenu.Str("AutoMatch") == "on"; Log("Automatic matching changed: " + (wasAuto ? "on" : "off")); }
    void ResetCandidate() { candidateSuit = ""; candidateSince = 0; readySince = 0; }
    bool GameplayReady()
    {
        if (BmSDK.Framework.Game.IsPaused) return false;
        if (!BmSDK.Framework.Game.TryGetPlayerController(out RPlayerController pc, 0) || pc == null || pc.Pawn == null) return false;
        return !pc.IsLoadingScreenVisible() && pc.IsLoadingFinished;
    }
    int SuitDelay(string suit)
    {
        int fallback = string.Equals(suit, "Playable_Batman_Absolute", StringComparison.OrdinalIgnoreCase) ? 20 : 6;
        string path = Path.Combine(Mod.DirectoryPath, "SuitDelays.tsv");
        if (File.Exists(path)) foreach (string line in File.ReadAllLines(path)) {
            var parts = line.Split('|');
            if (parts.Length != 2 || !string.Equals(parts[0], suit, StringComparison.OrdinalIgnoreCase)) continue;
            if (parts[1] == "Default") return 6;
            if (int.TryParse(parts[1], out int seconds) && (seconds == 4 || seconds == 6 || seconds == 8 || seconds == 10 || seconds == 12 || seconds == 15 || seconds == 20 || seconds == 30)) return seconds;
        }
        return fallback;
    }
    bool CheckSuitAssociation(long now)
    {
        if (readySince == 0) readySince = now;
        bool auto = s_tabMenu != null && s_tabMenu.Str("AutoMatch") == "on";
        if (auto != wasAuto) { appliedSuit = ""; wasAuto = auto; ResetCandidate(); Log("Automatic matching: " + (auto ? "on" : "off")); return false; }
        if (!auto) return now - readySince >= System.Diagnostics.Stopwatch.Frequency * 10;
        var gri = Game.GetGameRI();
        if (gri == null || gri.PersistentOptions == null) { ResetCandidate(); return false; }
        var suits = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var skin in gri.PersistentOptions.ActivePlayerSkins)
            if (string.Equals(skin.Id.ToString(), "Batman", StringComparison.OrdinalIgnoreCase)) {
                string name = skin.Skin.ToString();
                if (name.StartsWith("Playable_Batman_", StringComparison.OrdinalIgnoreCase)) suits.Add(name);
            }
        if (suits.Count != 1) { ResetCandidate(); return false; }
        string current = ""; foreach (string suit in suits) current = suit;
        if (!string.Equals(current, candidateSuit, StringComparison.OrdinalIgnoreCase)) { candidateSuit = current; candidateSince = now; Log("Suit candidate: " + current); return false; }
        int delay = SuitDelay(current);
        if (now - candidateSince < System.Diagnostics.Stopwatch.Frequency * delay || now - readySince < System.Diagnostics.Stopwatch.Frequency * delay) return false;
        if (string.Equals(current, appliedSuit, StringComparison.OrdinalIgnoreCase)) return true;
        string selected = "";
        string path = Path.Combine(Mod.DirectoryPath, "SuitAssociations.tsv");
        if (File.Exists(path)) foreach (string line in File.ReadAllLines(path)) {
            var parts = line.Split('|');
            if (parts.Length == 2 && string.Equals(parts[0], current, StringComparison.OrdinalIgnoreCase) && packages.ContainsKey(parts[1])) { selected = parts[1]; break; }
        }
        if (selected == "" && s_tabMenu.Str("AutoFallback") == "original") selected = "original";
        if (selected != "") s_menu.Set("Design", selected);
        appliedSuit = current;
        Log("Suit association: " + current + " => " + (selected == "" ? "keep" : selected) + " (delay " + delay + "s)");
        return false; // apply on a later tick, never in the selection tick
    }
}
