using BmSDK;
using BmSDK.BmGame;
using BmSDK.BmScript;
using BmSDK.Engine;
using BmSDK.GFxUI;
using System;
using System.IO;
using System.Text;

public partial class BatSignalSelector
{
    static BatSignalSelector instance;
    const string GalleryPage = "BatSignals";
    static int tabCount;
    void RegisterGallery()
    {
        try {
            var package = Package.GetTransientPackage();
            foreach (var name in new[] { "Screen_BatSignals", "Icon_BatSignals" }) {
                var bytes = File.ReadAllBytes(Path.Combine(Mod.DirectoryPath, "assets", name + ".swf"));
                var movie = BmSDK.Framework.Game.FindObject<SwfMovie>("Transient." + name) ?? new SwfMovie(package, name);
                movie.AddToRoot(); var raw = movie.RawData; raw.Clear(); raw.Push(bytes);
                Log("Gallery registered " + name);
            }
        } catch (Exception e) { Log("Gallery registration error: " + e); }
    }
    static bool buildingTabs, galleryAdded, insertingGallery;
    static int galleryIndex;
    static readonly System.Collections.Generic.Dictionary<string,int> pageIndices = new(System.StringComparer.OrdinalIgnoreCase);
    [Redirect(typeof(RGFxMovieBackScreen_Normal), nameof(RGFxMovieBackScreen_Normal.XI_SetupTabMenu))]
    static int GallerySetup(RGFxMovieBackScreen_Normal self, FString target)
    {
        instance?.Log("Building gallery tabs; position=" + (s_tabMenu?.Str("TabPosition") ?? "before_customization"));
        tabCount = 0; galleryAdded = false; galleryIndex = -1; pageIndices.Clear(); buildingTabs = true;
        try {
            int result = self.XI_SetupTabMenu(target);
            if (!galleryAdded) {
                try { galleryIndex = tabCount; self.UC_AddTabMenuButton("Transient", GalleryPage, false); galleryAdded = true; instance?.Log("Gallery appended: requested target not encountered"); }
                catch (Exception e) { instance?.Log("Gallery append error: " + e); return result; }
            }
            string selected = self.Params_TargetScreen.ToString();
            if (string.Equals(selected, GalleryPage, StringComparison.OrdinalIgnoreCase)) return galleryIndex;
            if (pageIndices.TryGetValue(selected, out int index)) return index;
            return result;
        } catch (Exception e) { instance?.Log("Gallery tab error: " + e); throw; }
        finally { buildingTabs = false; insertingGallery = false; }
    }
    [Redirect(typeof(RGFxMovieBackScreen), nameof(RGFxMovieBackScreen.UC_AddTabMenuButton))]
    static FString GalleryCount(RGFxMovieBackScreen self, FString package, FString page, bool isNew)
    {
        string name = page.ToString();
        string position = s_tabMenu?.Str("TabPosition") ?? "before_customization";
        if (position != "before_customization" && position != "before_suits" && position != "before_batmobiles") position = "before_customization";
        if (buildingTabs && !insertingGallery) instance?.Log("Tab encountered: " + package.ToString() + " / " + name);
        bool suits = string.Equals(name, "Suits", StringComparison.OrdinalIgnoreCase);
        bool cars = string.Equals(name, "Batmobiles", StringComparison.OrdinalIgnoreCase);
        bool match = (position == "before_suits" && suits || position == "before_batmobiles" && cars || position == "before_customization" && (suits || cars));
        if (buildingTabs && !galleryAdded && !insertingGallery && match && !string.Equals(name, GalleryPage, StringComparison.OrdinalIgnoreCase)) {
            insertingGallery = true;
            try {
                galleryIndex = tabCount;
                self.UC_AddTabMenuButton("Transient", GalleryPage, false);
                galleryAdded = true;
                // Redirect calls may bypass this hook; count the inserted button exactly once.
                if (tabCount == galleryIndex) tabCount++;
                instance?.Log("Gallery inserted before " + name);
            } catch (Exception e) { instance?.Log("Gallery insertion error: " + e); }
            finally { insertingGallery = false; }
        }
        if (buildingTabs) pageIndices[name] = tabCount;
        tabCount++;
        return self.UC_AddTabMenuButton(package, page, isNew);
    }
    [Redirect(typeof(RGFxMovieBackScreen_Normal), nameof(RGFxMovieBackScreen_Normal.XI_PlayDialog))]
    static FString GalleryDialog(RGFxMovieBackScreen_Normal self, FString reference)
    {
        string request = reference.ToString() ?? "";
        if (!request.StartsWith("BSSG|", StringComparison.Ordinal)) return self.XI_PlayDialog(reference);
        try { return instance == null ? "" : instance.GalleryRequest(request.Substring(5)); }
        catch (Exception e) { instance?.Log("Gallery request error: " + e); return "error:" + e.Message; }
    }
    string GalleryRequest(string request)
    {
        var parts = request.Split('|', 2); string arg = parts.Length > 1 ? parts[1] : "";
        Log("Gallery request: " + request);
        switch (parts[0]) {
            case "list":
                var sb = new StringBuilder();
                sb.Append("C\tsignals\tBat-Signals\tP\t").Append(s_menu.Str("Design")).Append('\n');
                foreach (var option in LoadDesigns()) {
                    var pair = option.Split('=', 2);
                    sb.Append("S\t").Append(pair[0]).Append('\t').Append(pair[0]).Append('\t').Append(pair[1].Replace('\t',' ')).Append("\tBat-Signal design\n");
                }
                return sb.ToString();
            case "thumb":
                if (!packages.TryGetValue(arg, out var pack)) return "";
                string path = pack == "" ? "VFX_Generic.Textures.BM3_Batsymbol_Clouds" : pack + ".BatSignalSelector.BM3_Batsymbol_Clouds";
                var tex = BmSDK.Framework.Game.FindObject<Texture2D>(path);
                if (tex == null && pack != "") { BmSDK.Package loaded; BmSDK.Framework.Game.TryLoadPackage(pack, out loaded, 1024, null); tex = BmSDK.Framework.Game.FindObject<Texture2D>(path); }
                if (tex == null) { Log("Gallery texture missing: " + path); return ""; }
                tex.AddToRoot(); tex.bForceMiplevelsToBeResident = true;
                Log("Gallery thumbnail: " + tex.GetPathName()); return "img://" + tex.GetPathName();
            case "equip":
                if (!packages.ContainsKey(arg)) return "error:unknown signal";
                s_menu.Set("Design", arg); nextCheck = 0; return "ok";
            case "text": return arg == "title" || arg == "title_batmobiles" ? "BAT-SIGNALS" : arg == "empty" ? "No signals available" : arg == "changesuit" ? "Apply Signal" : "";
            default: return "";
        }
    }
}
