using BmSDK;
using BmSDK.BmGame;
using System;
using System.IO;
using System.Collections.Generic;

[Script]
public class BatSignalCatalogueProbe : Script
{
    long next;
    string previous;
    public override void OnTick()
    {
        if (previous != null) return;
        long now = System.Diagnostics.Stopwatch.GetTimestamp();
        if (now < next) return;
        next = now + System.Diagnostics.Stopwatch.Frequency * 5;
        try
        {
            var gi = Game.GetGameInfo();
            var gri = Game.GetGameRI();
            if (gi == null || gri == null) return;
            var po = gri.PersistentOptions;
            if (po == null) return;
            var rows = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in gi.ShowcaseItems)
            {
                if (!string.Equals(entry.Page.ToString(), "Players", StringComparison.OrdinalIgnoreCase)) continue;
                string skin = entry.Skin.ToString() ?? "";
                string key = entry.Item.ToString() ?? "";
                if (skin.Length == 0 || key.Length == 0) continue;
                string character = po.GetActivePlayerSkinId(skin, false).ToString() ?? "";
                if (!string.Equals(character, "Batman", StringComparison.OrdinalIgnoreCase) && !skin.StartsWith("Playable_Batman_", StringComparison.OrdinalIgnoreCase)) continue;
                string name = GameObject.GetLocalisedString("GFxUI", "Showcase", key, false).ToString() ?? "";
                rows.Add(Clean(skin) + "\t" + Clean(key) + "\t" + Clean(name) + "\t" + Clean(character) + "\t" + entry.Unlocked);
            }
            if (rows.Count == 0) return;
            string output = "Skin\tShowcaseKey\tDisplayName\tCharacterId\tUnlockedField" + Environment.NewLine + string.Join(Environment.NewLine, rows) + Environment.NewLine;
            if (output == previous) return;
            File.WriteAllText(Path.Combine(Mod.DirectoryPath, "SuitCatalogue.txt"), output, new System.Text.UTF8Encoding(true));
            previous = output;
        }
        catch (Exception e) { Debug.LogError("[BatSignalCatalogueProbe] " + e.Message); }
    }
    static string Clean(string s) { return s.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' '); }
}
