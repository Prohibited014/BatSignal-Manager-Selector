using System.Text.Json.Nodes;
using System.Windows.Forms;
using System.Diagnostics;
static class Setup {
 static readonly string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BatSignalManager");
 static readonly string App=Path.Combine(Home,"CompiledApplication");
 static readonly string Settings=Path.Combine(Home,"Window.json");
 static readonly string Marker=Path.Combine(Home,"CompiledInstall.json");
 static readonly string[] ModFiles={"mod.toml","LICENSE-InGameSuitSelector.txt","scripts/ModMenuClient.cs","scripts/Gallery.cs","scripts/BatSignalSelector.cs","scripts/SuitAssociations.cs","scripts/BatSignalSuitProbe.cs","scripts/BatSignalCatalogueProbe.cs","assets/Screen_BatSignals.swf","assets/Icon_BatSignals.swf"};
 static readonly string[] AppFiles={"BatSignalManager.exe","Original.dds","ImportTemplate.upk"};
 static Stream Resource(string name){var a=typeof(Setup).Assembly;var key=a.GetManifestResourceNames().SingleOrDefault(n=>n.Replace('\\','/')==name);return key==null?throw new IOException("Missing embedded payload: "+name):a.GetManifestResourceStream(key)??throw new IOException("Cannot open embedded payload: "+name);}
 static void CopySource(string source,string dest){if(!source.StartsWith("Payload/",StringComparison.Ordinal)){Copy(source,dest);return;}Check(dest);Directory.CreateDirectory(Path.GetDirectoryName(dest)!);using var input=Resource(source);using var output=new FileStream(dest,FileMode.Create,FileAccess.Write,FileShare.None);input.CopyTo(output);}
 static void Check(string p){for(string? q=Path.GetFullPath(p);q!=null;q=Path.GetDirectoryName(q))if((File.Exists(q)||Directory.Exists(q))&&(File.GetAttributes(q)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked path: "+q);}
 static void Copy(string a,string b){Check(a);Check(b);Directory.CreateDirectory(Path.GetDirectoryName(b)!);File.Copy(a,b,true);}
 static DialogResult Notice(string s, MessageBoxButtons buttons=MessageBoxButtons.OK, MessageBoxIcon icon=MessageBoxIcon.Information){using var owner=new Form{TopMost=true,ShowInTaskbar=false,StartPosition=FormStartPosition.CenterScreen,Size=new System.Drawing.Size(1,1),Opacity=0};owner.Show();owner.Activate();return MessageBox.Show(owner,s,"Bat-Signal Setup",buttons,icon);}
 static bool Confirm(string s)=>Notice(s,MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes;
 static string[] Links()=>new[]{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Bat-Signal Manager.lnk"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Bat-Signal Manager.lnk")};
 static void Shortcut(string p){Check(p);Directory.CreateDirectory(Path.GetDirectoryName(p)!);var type=Type.GetTypeFromProgID("WScript.Shell")??throw new IOException("Windows shortcut service unavailable.");dynamic shell=Activator.CreateInstance(type)!;dynamic link=shell.CreateShortcut(p);link.TargetPath=Path.Combine(App,"BatSignalManager.exe");link.WorkingDirectory=App;link.IconLocation=Path.Combine(App,"BatSignalManager.exe")+",0";link.Description="Bat-Signal Manager";link.Save();}
 static bool OwnLink(string p){if(!File.Exists(p))return true;Check(p);var type=Type.GetTypeFromProgID("WScript.Shell")??throw new IOException("Windows shortcut service unavailable.");dynamic shell=Activator.CreateInstance(type)!;dynamic link=shell.CreateShortcut(p);return string.Equals((string)link.TargetPath,Path.Combine(App,"BatSignalManager.exe"),StringComparison.OrdinalIgnoreCase);}
 public static void Run(){string? backup=null;var changed=new List<(string Dest,string Saved,bool Existed)>();try{
 if(Process.GetProcessesByName("BatmanAK").Length>0)throw new IOException("Close Arkham Knight first.");
 if(Process.GetProcessesByName("BatSignalManager").Any(p=>p.Id!=Environment.ProcessId))throw new IOException("Close other manager windows first.");
 if(Path.GetFullPath(AppContext.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar).Equals(App,StringComparison.OrdinalIgnoreCase))throw new IOException("Run setup from the retained publish folder, not the installed application.");
 Check(Settings);Check(Marker);JsonObject cfg=File.Exists(Settings)?JsonNode.Parse(File.ReadAllText(Settings))?.AsObject()??new():new();
 string? installed=File.Exists(Marker)?JsonNode.Parse(File.ReadAllText(Marker))?["Root"]?.GetValue<string>():null;
 using var w=new Form{Text="Bat-Signal Setup — 1.1.0",TopMost=true,Width=520,Height=245,StartPosition=FormStartPosition.CenterScreen,BackColor=System.Drawing.Color.FromArgb(16,28,40),ForeColor=System.Drawing.Color.White};
 var bar=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,Padding=new Padding(16),WrapContents=false};w.Controls.Add(bar);bar.Controls.Add(new Label{Text="BAT-SIGNAL // INSTALLATION CONTROL",AutoSize=true,ForeColor=System.Drawing.Color.LightSkyBlue});bar.Controls.Add(new Label{Text="Install or upgrade, or remove the compiled installation.\nPersonal signal data is retained.",AutoSize=true});
 foreach(var pair in new[]{("Install / upgrade",DialogResult.Yes),("Uninstall (keep collection)",DialogResult.No),("Cancel",DialogResult.Cancel)}){var b=new Button{Text=pair.Item1,Width=440,Height=30,DialogResult=pair.Item2,FlatStyle=FlatStyle.Flat,ForeColor=System.Drawing.Color.LightSkyBlue};bar.Controls.Add(b);}var choice=w.ShowDialog();if(choice is not (DialogResult.Yes or DialogResult.No))return;
 bool install=choice==DialogResult.Yes;string root;
 if(!install&&installed==null)throw new IOException("No compiled installation recorded. Legacy installations are not removed by this tool.");
 if(!install&&Directory.Exists(installed))root=Path.GetFullPath(installed!);
 else {using var d=new FolderBrowserDialog{Description="Select Arkham Knight game folder"};var old=installed??cfg["Root"]?.GetValue<string>();if(Directory.Exists(old))d.SelectedPath=old;using var owner=new Form{TopMost=true,ShowInTaskbar=false,Size=new System.Drawing.Size(1,1),Opacity=0};owner.Show();owner.Activate();if(d.ShowDialog(owner)!=DialogResult.OK)return;root=Path.GetFullPath(d.SelectedPath);}
 Check(root);
 if(installed!=null&&!string.Equals(Path.GetFullPath(installed),root,StringComparison.OrdinalIgnoreCase))throw new IOException("This Windows account already has a compiled installation for another game folder. Uninstall it first or use a separate test account.");
 if(!File.Exists(Path.Combine(root,"Binaries","Win64","BatmanAK.exe"))||!Directory.Exists(Path.Combine(root,"BmGame","CookedPCConsole")))throw new IOException("Invalid game folder.");
 if(!install&&installed==null)throw new IOException("No compiled installation recorded. Legacy installations are not removed by this tool.");
 var mod=Path.Combine(root,"BmGame","Mods","BatSignalSelector");var source="Payload/BmGame/Mods/BatSignalSelector/";
 var operations=new List<(string Dest,string? Src)>();foreach(var f in ModFiles)operations.Add((Path.Combine(mod,f),install?source+f:null));
 foreach(var f in AppFiles)operations.Add((Path.Combine(App,f),install?(f.EndsWith(".exe")?Environment.ProcessPath!:"Payload/"+f):null));
 if(install){if(!File.Exists(Path.Combine(root,"BmGame","Mods","ArkhamModMenu","mod.toml")))throw new IOException("Install Arkham Mod Menu first.");if(!Confirm("Confirm BmSDK-AK is installed. Install / upgrade into:\n"+root+"\nExisting library data is retained."))return;}
 else if(!Confirm("Remove compiled manager and selector code from:\n"+root+"\nImported packages, registry, backups, settings and legacy manager remain."))return;
 foreach(var op in operations){Check(op.Dest);if(op.Src!=null){if(op.Src.StartsWith("Payload/",StringComparison.Ordinal)){using var resource=Resource(op.Src);}else{Check(op.Src);if(!File.Exists(op.Src))throw new IOException("Missing executable: "+op.Src);}}}
 if(install&&new FileInfo(Environment.ProcessPath!).Length<10000000)throw new IOException("Use the self-contained single-file publish command in README, not dotnet build.");
 var links=Links();foreach(var l in links)if(!OwnLink(l))throw new IOException("Shortcut belongs to another application: "+l);
 backup=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"BatSignalSetupBackup-"+Guid.NewGuid().ToString("N"));Check(backup);Directory.CreateDirectory(backup);
 var targets=operations.Select(x=>x.Dest).Concat(links).Concat(new[]{Settings,Marker}).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
 var snapshots=new Dictionary<string,(string Saved,bool Existed)>(StringComparer.OrdinalIgnoreCase);for(int i=0;i<targets.Length;i++){var p=targets[i];Check(p);var saved=Path.Combine(backup,i.ToString("D3")+"-"+Path.GetFileName(p));bool exists=File.Exists(p);if(exists)Copy(p,saved);snapshots[p]=(saved,exists);}
 File.WriteAllText(Path.Combine(backup,"Manifest.json"),System.Text.Json.JsonSerializer.Serialize(snapshots.Select(x=>new{Destination=x.Key,Backup=x.Value.Saved,Existed=x.Value.Existed}),new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
 void Touch(string p){var s=snapshots[p];changed.Add((p,s.Saved,s.Existed));}
 foreach(var op in operations){Touch(op.Dest);if(op.Src!=null)CopySource(op.Src,op.Dest);else if(File.Exists(op.Dest))File.Delete(op.Dest);}
 foreach(var l in links){Touch(l);if(install)Shortcut(l);else if(File.Exists(l))File.Delete(l);}
 if(install){Check(Path.Combine(mod,"Designs"));Directory.CreateDirectory(Path.Combine(mod,"Designs"));Directory.CreateDirectory(Home);cfg["Root"]=root;Touch(Settings);File.WriteAllText(Settings,cfg.ToJsonString());Touch(Marker);File.WriteAllText(Marker,new JsonObject{["Root"]=root}.ToJsonString());}
 else{Touch(Marker);File.Delete(Marker);}
 Notice((install?"Installed. Open Bat-Signal Manager from the desktop or Start menu.":"Compiled manager and selector code removed. Collection retained.")+"\nBackup: "+backup);
 }catch(Exception e){var failures=new List<string>();foreach(var item in changed.AsEnumerable().Reverse())try{Check(item.Dest);if(item.Existed)Copy(item.Saved,item.Dest);else if(File.Exists(item.Dest))File.Delete(item.Dest);}catch(Exception ex){failures.Add(item.Dest+": "+ex.Message);}Notice("Setup stopped: "+e.Message+"\n"+(failures.Count==0?"No changes or file rollback completed.":"Rollback incomplete:\n"+string.Join("\n",failures))+"\nBackup: "+backup);}}
}
