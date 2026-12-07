using BmSDK;
using BmSDK.BmGame;
using BmSDK.Engine;
using BmSDK.BmScript;
using ArkhamModMenu.Client;
using BmSDK.GFxUI;

[Script]
public partial class BatSignalSelector : Script
{
    static ModMenu s_menu = null!;
    static ModMenu s_tabMenu = null!;

    public override void Main() => Setup();
    public override void OnLoad() => Setup();

    void Setup()
    {
        instance = this;
        RegisterGallery();
        s_menu = new ModMenu(Mod, "batsignalselector", "Bat-Signal Selector")
            .Title("BAT-SIGNAL", "SELECTOR")
            .Page("Design")
            .Choice(
                "Design",
                "Bat-Signal Design",
                "original",
                LoadDesigns(),
                "Choose a design to apply during gameplay."
            )
            .LoadLocalOnly();
        s_menu.Changed += key => { if (key == "Design") nextCheck = 0; };
        string settingsDir = System.IO.Path.Combine(Mod.DirectoryPath, "TabSettings");
        System.IO.Directory.CreateDirectory(settingsDir);
        s_tabMenu = new ModMenu(settingsDir, "batsignalsettings", "Bat-Signal Settings")
            .Title("BAT-SIGNAL", "SETTINGS")
            .Page("Gallery")
            .Choice("TabPosition", "Tab Position", "before_customization", new[] {
                "before_customization=Before Suits and Batmobiles",
                "before_suits=Before Suits",
                "before_batmobiles=Before Batmobiles"
            }, "Changes apply when the tab menu is rebuilt. Restart the game if needed.")
            .Button("RestoreTabPosition", "Restore Default Tab Position")
            .Page("Automatic Matching")
            .Choice("AutoMatch", "Automatic Suit Matching", "off", new[] { "off=Off", "on=On" })
            .Choice("AutoFallback", "Unassociated Suit", "keep", new[] { "keep=Keep current signal", "original=Restore original signal" })
            .Register();
        if (s_tabMenu.Str("TabPosition") != "before_customization" && s_tabMenu.Str("TabPosition") != "before_suits" && s_tabMenu.Str("TabPosition") != "before_batmobiles")
            s_tabMenu.Set("TabPosition", "before_customization");
        s_tabMenu.Changed += key => { if (key == "RestoreTabPosition") s_tabMenu.Set("TabPosition", "before_customization"); if (key == "TabPosition") Log("Tab position changed: " + s_tabMenu.Str("TabPosition")); if (key == "AutoMatch") MatchingChanged(); };
        ResetSuitAssociation();
        string migration = System.IO.Path.Combine(Mod.DirectoryPath, "RC2SafetyReset.txt");
        if (!System.IO.File.Exists(migration)) { s_tabMenu.Set("AutoMatch", "off"); System.IO.File.WriteAllText(migration, "RC2 safety reset"); }

        nextCheck = 0;
        Debug.Log("[Bat-Signal Selector] 1.1.0 loaded.");
    }

    readonly System.Collections.Generic.Dictionary<string,string> packages = new();
    string[] LoadDesigns()
    {
        packages.Clear();
        var options = new System.Collections.Generic.List<string>();
        void Add(string key, string label, string package)
        {
            if (packages.ContainsKey(key)) return;
            packages.Add(key, package); options.Add(key + "=" + label);
        }
        Add("original", "Original Arkham Knight", "");
        try
        {
            string dir = System.IO.Path.Combine(Mod.DirectoryPath, "Designs");
            if (System.IO.Directory.Exists(dir))
            {
                var files = System.IO.Directory.GetFiles(dir, "*.txt");
                System.Array.Sort(files, System.StringComparer.OrdinalIgnoreCase);
                foreach (string file in files)
                foreach (string line in System.IO.File.ReadAllLines(file))
                {
                    var parts = line.Split('|');
                    if (parts.Length != 3) continue;
                    string key = parts[0].Trim(), label = parts[1].Trim(), package = parts[2].Trim();
                    if (!System.Text.RegularExpressions.Regex.IsMatch(key, "^[a-zA-Z0-9_]+$") || !System.Text.RegularExpressions.Regex.IsMatch(package, "^[a-zA-Z0-9_]+$") || label.Length == 0 || label.Contains(",") || label.Contains("=")) continue;
                    Add(key, label, package);
                }
            }
        }
        catch (System.Exception e) { Log("Registry error: " + e); }
        Log("Registered designs: " + options.Count);
        try {
            string order = System.IO.Path.Combine(Mod.DirectoryPath, "ManagerOrder.tsv");
            if (System.IO.File.Exists(order)) {
                var sorted = new System.Collections.Generic.List<string>();
                var seen = new System.Collections.Generic.HashSet<string>();
                foreach (var line in System.IO.File.ReadAllLines(order)) {
                    var p = line.Split('|');
                    if (p.Length != 2 || !packages.ContainsKey(p[0]) || p[1].Trim().Length == 0 || p[1].Contains(",") || p[1].Contains("=") || !seen.Add(p[0])) continue;
                    sorted.Add(p[0] + "=" + p[1]);
                }
                foreach (var option in options) if (seen.Add(option.Split('=')[0])) sorted.Add(option);
                options = sorted;
            }
        } catch (System.Exception e) { Log("Manager order error: " + e); }
        try {
            string disabled = System.IO.Path.Combine(Mod.DirectoryPath, "ManagerDisabled.txt");
            if (System.IO.File.Exists(disabled)) {
                foreach (string line in System.IO.File.ReadAllLines(disabled)) {
                    string key = line.Trim();
                    if (key == "original") continue;
                    packages.Remove(key);
                    options.RemoveAll(x => x.StartsWith(key + "=", System.StringComparison.Ordinal));
                }
            }
        } catch (System.Exception e) { Log("Disabled registry error: " + e); }
        Log("Enabled designs: " + options.Count);
        return options.ToArray();
    }

    long nextCheck;
    long nextMaterialCheck;
    string lastCheckedDesign = "";
    static readonly System.Collections.Generic.List<Texture2D> retained = new();
    string lastError = "";
    public override void OnTick()
    {
        if (s_menu == null) return;
        s_menu.Poll();
        s_tabMenu?.Poll();
        long now = System.Diagnostics.Stopwatch.GetTimestamp();
        if (now < nextCheck) return;
        nextCheck = now + System.Diagnostics.Stopwatch.Frequency * 2;
        try {
            if (!GameplayReady()) { ResetCandidate(); nextMaterialCheck = 0; return; }
            if (!CheckSuitAssociation(now)) return;
            string design = s_menu.Str("Design");
            if (now < nextMaterialCheck && design == lastCheckedDesign) return;
            nextMaterialCheck = now + System.Diagnostics.Stopwatch.Frequency * 12;
            lastCheckedDesign = design;
            EnsureDesign(); lastError = "";
        }
        catch (System.Exception e) { if (lastError != e.Message) { lastError = e.Message; Log("Error: " + e); } }
    }
    void Log(string message)
    {
        try { System.IO.File.AppendAllText(System.IO.Path.Combine(Mod.DirectoryPath,"BatSignalDesign17.txt"), System.DateTime.Now + " | 1.1.0 | " + message + System.Environment.NewLine); }
        catch (System.Exception e) { Debug.LogError("[Bat-Signal Selector] " + e); }
    }
    void EnsureDesign()
    {
        string design = s_menu.Str("Design");
        if (!packages.TryGetValue(design, out string packageName)) packageName = "";
        string path = packageName == "" ? "VFX_Generic.Textures.BM3_Batsymbol_Clouds" : packageName + ".BatSignalSelector.BM3_Batsymbol_Clouds";
        Texture2D target = null;
        foreach (var signal in GameObject.FindObjectsSlow<RBatSignalBase>())
        {
            if (!signal.GetFullName(null).Contains(":PersistentLevel:")) continue;
            foreach (var mat in signal.MaterialInstances)
            {
                if ((object)mat is not MaterialInstanceConstant constant) continue;
                if (constant.Parent == null || !constant.Parent.GetFullName(null).EndsWith("VFX_Generic.Shaders.BM3.BatSymbol_Clouds_M_INST", System.StringComparison.Ordinal)) continue;
                bool stamp = false, t = false;
                foreach (var param in constant.TextureParameterValues)
                {
                    if (param.ParameterValue == null || !param.ParameterValue.GetFullName(null).EndsWith(" " + path, System.StringComparison.OrdinalIgnoreCase)) continue;
                    if (param.ParameterName.ToString() == "StampTex") stamp = true;
                    if (param.ParameterName.ToString() == "T") t = true;
                }
                if (stamp && t) continue;
                if (target == null)
                {
                    target = BmSDK.Framework.Game.FindObject<Texture2D>(path);
                    if (target == null && packageName != "")
                    {
                        BmSDK.Package package;
                        Log("BEGIN package load: " + packageName);
                        BmSDK.Framework.Game.TryLoadPackage(packageName, out package, 1024, null);
                        Log("END package load: " + packageName);
                        target = BmSDK.Framework.Game.FindObject<Texture2D>(path);
                    }
                    if (target == null)
                        foreach (var tex in GameObject.FindObjectsSlow<Texture2D>())
                            if (tex.GetFullName(null).EndsWith(" " + path, System.StringComparison.OrdinalIgnoreCase)) { target = tex; break; }
                    if (target == null) return;
                    var resource = typeof(Texture2D).GetProperty("Resource")?.GetValue(target);
                    if (resource == null || (resource is System.IntPtr ptr && ptr == System.IntPtr.Zero)) return;
                    if (packageName != "" && !retained.Exists(x => x.GetFullName(null) == target.GetFullName(null))) { target.AddToRoot(); retained.Add(target); }
                }
                Log("BEGIN texture apply: " + design + " | " + constant.GetFullName(null));
                if (!stamp) { constant.SetTextureParameterValue(new FName("StampTex"), target); Log("END StampTex"); }
                if (!t) { constant.SetTextureParameterValue(new FName("T"), target); Log("END T"); }
                Log("Applied " + design + " | " + constant.GetFullName(null));
            }
        }
    }
}
