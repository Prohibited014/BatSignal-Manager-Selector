using SharpCompress.Archives;
using System.IO.Compression;
using System.Text;
sealed partial class Manager {
 const int MemberLimit=64*1024*1024, TotalLimit=256*1024*1024;
 record Candidate(string Name,byte[] Raw);
 static List<Candidate> ReadCandidates(string file){
 var ext=Path.GetExtension(file).ToLowerInvariant();
 if(ext==".dds"){using var f=File.OpenRead(file);return new(){new(Path.GetFileNameWithoutExtension(file),Raw(Bounded(f,175000)))};}
 var entries=new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);long total=0;
 void Add(string name,Stream stream,long length){if(length<0||length>MemberLimit||total+length>TotalLimit)throw new IOException("Archive size limit exceeded.");var bytes=Bounded(stream,(int)length);if(bytes.Length!=length)throw new IOException("Member length mismatch.");entries.Add(name.Replace('\\','/'),bytes);total+=length;}
 if(ext==".zip"){using var f=File.OpenRead(file);if(f.Length>TotalLimit)throw new IOException("Archive exceeds 256 MB.");using var z=new ZipArchive(f);if(z.Entries.Count>4096)throw new IOException("Too many archive entries.");foreach(var e in z.Entries){if(!Relevant(e.FullName))continue;using var st=e.Open();Add(e.FullName,st,e.Length);}}
 else if(ext is ".rar" or ".7z"){using var f=File.OpenRead(file);if(f.Length>TotalLimit)throw new IOException("Archive exceeds 256 MB.");using var archive=SharpCompress.Archives.ArchiveFactory.OpenArchive(f);int count=0;long declared=0;foreach(var e in archive.Entries){if(++count>4096||e.Size<0||e.Size>MemberLimit||(declared+=e.Size)>TotalLimit)throw new IOException("Archive limits exceeded.");if(e.IsDirectory||!Relevant(e.Key??""))continue;using var st=e.OpenEntryStream();Add(e.Key!,st,e.Size);}}
 else if(ext==".tfcmapping"){foreach(var p in Directory.EnumerateFiles(Path.GetDirectoryName(file)!)){if(!Relevant(p))continue;CheckPath(p);using var f=File.OpenRead(p);Add(Path.GetFileName(p),f,f.Length);}}
 else throw new IOException("Unsupported archive format.");
 var result=new List<Candidate>();var errors=new List<string>();foreach(var (name,bytes) in entries){try{if(name.EndsWith(".dds",StringComparison.OrdinalIgnoreCase))result.Add(new(Path.GetFileNameWithoutExtension(name),Raw(bytes)));else if(name.EndsWith(".tfcmapping",StringComparison.OrdinalIgnoreCase))result.Add(new(Path.GetFileNameWithoutExtension(file),DecodeMapping(bytes,name[..(name.LastIndexOf('/')+1)],entries)));}catch(Exception e){errors.Add(name+": "+e.Message);}}
 if(result.Count==0)throw new IOException("No compatible signal. "+string.Join("; ",errors.Take(5)));return result;
 }
 static bool Relevant(string n)=>Path.GetExtension(n).ToLowerInvariant() is ".dds" or ".tfc" or ".tfcmapping";
 static byte[] DecodeMapping(byte[] map,string prefix,Dictionary<string,byte[]> entries){
 var marker=Encoding.ASCII.GetBytes("VFX_Generic\\Textures\\BM3_Batsymbol_Clouds\0");int at=map.AsSpan().IndexOf(marker);if(at<0)throw new IOException("Cloud projection mapping not found.");using var r=new BinaryReader(new MemoryStream(map));r.BaseStream.Position=at+marker.Length;using var output=new MemoryStream();int mip=0;
 for(int group=0;group<2;group++){int count=r.ReadInt32(),len=r.ReadInt32();if(count!=(group==0?2:8)||len<2||len>256)throw new IOException("Unsupported mapping layout.");var name=r.ReadBytes(len);if(name.Length!=len||name[^1]!=0)throw new IOException("Invalid cache name.");var cache=Encoding.ASCII.GetString(name,0,len-1);if(!Safe(cache))throw new IOException("Invalid cache name.");r.ReadInt32();if(!entries.TryGetValue(prefix+cache+"_0.tfc",out var data))throw new IOException("Missing cache: "+cache);
 for(int j=0;j<count;j++,mip++){int flag=r.ReadInt32(),off=r.ReadInt32(),comp=r.ReadInt32(),raw=r.ReadInt32(),w=r.ReadInt32(),h=r.ReadInt32();if(raw!=sizes[mip]||off<0||comp<0||(long)off+comp>data.Length||w!=Math.Max(4,512>>mip)||h!=w)throw new IOException("Invalid mip dimensions or size.");if(flag==0&&comp==raw)output.Write(data,off,raw);else if(flag==1&&comp>=30){if(BitConverter.ToUInt32(data,off)!=0x9e2a83c1U||BitConverter.ToInt32(data,off+12)!=raw||BitConverter.ToInt32(data,off+20)!=raw)throw new IOException("Invalid compressed chunk.");int n=BitConverter.ToInt32(data,off+16);if(n<6||n>comp-24)throw new IOException("Invalid compressed size.");using var ds=new ZLibStream(new MemoryStream(data,off+24,n),CompressionMode.Decompress);var b=Bounded(ds,raw);if(b.Length!=raw)throw new IOException("Invalid decompressed mip.");output.Write(b);}else throw new IOException("Unsupported mip compression.");}}
 return output.ToArray();}
}
