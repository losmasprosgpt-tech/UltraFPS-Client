// JJFOOX ClientMC 3.0. Original Windows Forms interface and client installer.
// Prism Launcher is the external game/authentication engine.
using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Linq;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Threading;

namespace JJFOOXClient {
    static class Program {
        [STAThread] static void Main(string[] args) {
            if(args.Length>0&&(args[0]=="--self-test"||args[0]=="--self-test-ci")){
                bool ci=args[0]=="--self-test-ci";
                try{Installer.SelfTest();Extras.Test();if(ci)File.WriteAllText("build-self-test.txt","PASS: instance metadata, hashes, presets, shader config, safe extraction.");else MessageBox.Show("Pruebas locales: OK","JJFOOX"); Environment.ExitCode=0;}
                catch(Exception e){if(ci)File.WriteAllText("build-self-test.txt","FAIL: "+e);else MessageBox.Show(e.ToString(),"Prueba fallida");Environment.ExitCode=1;}
                return;
            }
            try{
                ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;
                Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Launcher());
            }catch(Exception e){MessageBox.Show(e.ToString(),"JJFOOX",MessageBoxButtons.OK,MessageBoxIcon.Error);Environment.ExitCode=1;}
        }
    }
    sealed class GameVersion {
        public readonly string Mc,Java,Description;
        public GameVersion(string mc){
            Mc=mc;Java=mc.StartsWith("1.")?"21":"25";
            Description="Fabric  /  "+mc+"  /  Java automático";
        }
        public override string ToString(){return Mc;}
        public static GameVersion[] All=new[]{"1.21.11","26.1","26.1.1","26.1.2","26.2","26.3","26.4","26.4.1"}.Select(x=>new GameVersion(x)).ToArray();
        public static GameVersion[] Filter(Dictionary<string,object> doc){
            return Catalog.Arr(Catalog.Val(doc,"versions")).Select(Catalog.Obj)
                .Where(x=>Catalog.S(x,"type")=="release").Select(x=>Catalog.S(x,"id"))
                .Where(x=>Regex.IsMatch(x,@"^\d+\.\d+(\.\d+)?$")&&new Version(x).CompareTo(new Version("1.21.11"))>=0)
                .Distinct().OrderBy(x=>new Version(x)).Select(x=>new GameVersion(x)).ToArray();
        }
        public string InstanceId{get{return "JJFOOX-"+Mc;}}
    }

    sealed class ModSpec{
        public readonly string Name,Slug,Pin; public readonly bool Required;
        public ModSpec(string name,string slug,string pin,bool required){Name=name;Slug=slug;Pin=pin;Required=required;}
    }
    sealed class Profile {
        public readonly string Name;public readonly int Width,Height,Distance,Fps,Particles,Mip;public readonly string Entities;
        public Profile(string name,int w,int h,int d,int fps,int pp,int mm,string en){Name=name;Width=w;Height=h;Distance=d;Fps=fps;Particles=pp;Mip=mm;Entities=en;}
        public static readonly Profile[] All={
            new Profile("Turbo FPS",960,540,4,260,2,0,"0.5"),
            new Profile("Equilibrado",1280,720,8,120,1,2,"0.75"),
            new Profile("Calidad ligera",1280,720,10,90,1,2,"0.85")
        };
        public Dictionary<string,string> Options(bool shaders){
            return new Dictionary<string,string>{{"renderDistance",(shaders?Math.Min(Distance,6):Distance).ToString()},{"simulationDistance","5"},{"maxFps",(shaders?60:Fps).ToString()},
                {"enableVsync","false"},{"graphicsMode","0"},{"renderClouds","false"},{"particles",Particles.ToString()},
                {"entityShadows","false"},{"entityDistanceScaling",Entities},{"biomeBlendRadius","0"},{"mipmapLevels",Mip.ToString()},{"fullscreen","false"},{"ao","false"}};
        }
        public Dictionary<string,string> Instance(GameVersion v,int ram){
            return new Dictionary<string,string>{{"InstanceType","OneSix"},{"name","JJFOOX FPS SUPER PLUS - ClientMC "+v.Mc},{"iconKey","default"},
                {"OverrideMemory","true"},{"MinMemAlloc","512"},{"MaxMemAlloc",ram.ToString()},
                {"OverrideWindow","true"},{"LaunchMaximized","false"},{"MinecraftWinWidth",Width.ToString()},{"MinecraftWinHeight",Height.ToString()},
                {"OverrideMiscellaneous","true"},{"CloseAfterLaunch","true"},{"QuitAfterGameStop","true"}};
        }
    }
    static class Catalog{
        const string Api="https://api.modrinth.com/v2";
        public static readonly UTF8Encoding Utf8=new UTF8Encoding(false);
        static readonly JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=32*1024*1024,RecursionLimit=128};
        public static Dictionary<string,object> Obj(object o){return (Dictionary<string,object>)o;}
        public static object Val(Dictionary<string,object> d,string k){object v;return d.TryGetValue(k,out v)?v:null;}
        public static string S(Dictionary<string,object> d,string k){return Convert.ToString(Val(d,k));}
        public static object[] Arr(object o){return o as object[]??new object[0];}
        static bool Has(object o,string v){return Arr(o).Any(x=>Convert.ToString(x)==v);}
        static void Id(string s){if(!Regex.IsMatch(s??"","^[A-Za-z0-9_.-]+$"))throw new InvalidDataException("ID no valido.");}
        public static string Serialize(object o){return Json.Serialize(o);}
        public static Dictionary<string,object> Read(string path){return Obj(Json.DeserializeObject(File.ReadAllText(path)));}
        public static Dictionary<string,object> Parse(string json){return Obj(Json.DeserializeObject(json));}
        sealed class TimedClient:WebClient{
            protected override WebRequest GetWebRequest(Uri uri){WebRequest r=base.GetWebRequest(uri);r.Timeout=90000;HttpWebRequest h=r as HttpWebRequest;if(h!=null)h.ReadWriteTimeout=90000;return r;}
        }
        static WebClient Client(){var c=new TimedClient();c.Encoding=Encoding.UTF8;c.Headers[HttpRequestHeader.UserAgent]="JJFOOX-Client/3.0 (personal Windows launcher)";return c;}
        public static object Get(string url){using(var c=Client()){return Json.DeserializeObject(c.DownloadString(url));}}
        public static void Download(string url,string path){using(var c=Client()){c.DownloadFile(url,path);}}
        public static string Sha(string path,bool sha256){using(Stream f=File.OpenRead(path))using(HashAlgorithm h=sha256?(HashAlgorithm)SHA256.Create():SHA512.Create()){return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();}}
        public static ModSpec[] Specs(GameVersion v){
            var list=new List<ModSpec> {
                new ModSpec("Fabric API","fabric-api",null,true),
                // Resolve Iris first so a required Sodium version declared by Iris wins.
                new ModSpec("Iris","iris",null,true),
                new ModSpec("Sodium","sodium",null,true),
                new ModSpec("Sodium Extra","sodium-extra",null,false),
                new ModSpec("Lithium","lithium",null,false),
                new ModSpec("FerriteCore","ferrite-core",null,false),
                new ModSpec("ModernFix","modernfix",null,false),
                new ModSpec("ImmediatelyFast","immediatelyfast",null,false),
                new ModSpec("Entity Culling","entityculling",null,false),
                new ModSpec("More Culling","moreculling",null,false),
                new ModSpec("Enhanced Block Entities","ebe",null,false),
                new ModSpec("BadOptimizations","badoptimizations",null,false),
                new ModSpec("Krypton","krypton",null,false),
                new ModSpec("Dynamic FPS","dynamic-fps",null,false),
                new ModSpec("FastQuit","fastquit",null,false),
                new ModSpec("Reese's Sodium Options","reeses-sodium-options",null,false),
                new ModSpec("Mod Menu","modmenu",null,false)
            };
            list.Add(new ModSpec("Zoomify (C)","zoomify",null,false));
            // These two client-side perspective mods use Left Alt by default.
            list.Add(new ModSpec("Vista 360 (Alt izquierdo)",CameraProject(v),null,false));
            if(Social.Discord)list.Add(new ModSpec("Discord","25psa7hI",null,false));
            if(Social.Cosmetics){
                list.Add(new ModSpec("Cosmetica","cosmetica",null,false));
                list.Add(new ModSpec("Capas animadas","wavey-capes",null,false));
                list.Add(new ModSpec("Skin 3D","3dskinlayers",null,false));
            }
            if(Social.Emotes)list.Add(new ModSpec("Emotecraft","emotecraft",null,false));
            return list.ToArray();
        }
        internal static string CameraProject(GameVersion v){
            return v.Mc.StartsWith("1.",StringComparison.Ordinal)?"freelookperspective":"freelook-unsense";
        }
        internal static bool PermittedRelease(string project,string channel){
            // Emotecraft publishes beta builds for 1.21.11. Prefer stable and avoid alphas.
            return channel=="release"||((project=="emotecraft"||project=="pZ2wrerK")&&channel=="beta");
        }
        sealed class Resolver{
            readonly GameVersion v;
            public Dictionary<string,Dictionary<string,object>> Chosen=new Dictionary<string,Dictionary<string,object>>(StringComparer.Ordinal);
            readonly Dictionary<string,string> aliases=new Dictionary<string,string>(StringComparer.Ordinal);
            public Resolver(GameVersion version){v=version;}
            Dictionary<string,object> Pick(string project,string pin){
                if(!String.IsNullOrEmpty(pin)){
                    Id(pin);var r=Obj(Get(Api+"/version/"+pin));
                    if(!String.IsNullOrEmpty(project)){Id(project);string id;
                        if(!aliases.TryGetValue(project,out id)){id=S(Obj(Get(Api+"/project/"+project)),"id");aliases[project]=id;}
                        if(id!=S(r,"project_id"))throw new InvalidDataException("Version no pertenece a "+project);
                    }
                    return r;
                }
                Id(project);return Latest(project,v.Mc,"fabric");
            }
            public void Resolve(string project,string pin){
                string id=project;
                if(!String.IsNullOrEmpty(project)&&aliases.ContainsKey(project))id=aliases[project];
                if(!String.IsNullOrEmpty(id)&&Chosen.ContainsKey(id)){
                    if(!String.IsNullOrEmpty(pin)&&S(Chosen[id],"id")!=pin)throw new InvalidDataException("Dependencia exacta incompatible: "+project);
                    return;
                }
                var ver=Pick(project,pin);
                if(!Has(Val(ver,"game_versions"),v.Mc)||!Has(Val(ver,"loaders"),"fabric"))throw new InvalidDataException("Version incompatible: "+S(ver,"name"));
                id=S(ver,"project_id");Id(id);if(!String.IsNullOrEmpty(project))aliases[project]=id;
                if(Chosen.ContainsKey(id)){if(!String.IsNullOrEmpty(pin)&&S(Chosen[id],"id")!=pin)throw new InvalidDataException("Conflicto: "+S(ver,"name"));return;}
                Chosen[id]=ver;
                foreach(object x in Arr(Val(ver,"dependencies"))){var d=Obj(x);if(S(d,"dependency_type")!="required")continue;
                    string p=S(d,"project_id"),n=S(d,"version_id");if(p==""&&n=="")throw new InvalidDataException("Dependencia no resoluble.");Resolve(p,n);
                }
            }
            public void Check(){
                foreach(var ver in Chosen.Values)foreach(object x in Arr(Val(ver,"dependencies"))){var d=Obj(x);
                    if(S(d,"dependency_type")!="incompatible")continue;
                    string pin=S(d,"version_id"),p=S(d,"project_id");
                    if((pin!=""&&Chosen.Values.Any(a=>S(a,"id")==pin))||(pin==""&&p!=""&&Chosen.ContainsKey(p)))throw new InvalidDataException("Conflicto declarado: "+S(ver,"name"));
                }
            }
        }
        static IEnumerable<Dictionary<string,object>> Releases(string project,string mc,string loader){
            Id(project);string url=Api+"/project/"+project+"/version?loaders="+Uri.EscapeDataString("[\""+loader+"\"]")+"&game_versions="+Uri.EscapeDataString("[\""+mc+"\"]");
            return Arr(Get(url)).Select(Obj).Where(x=>PermittedRelease(project,S(x,"version_type"))&&Has(Val(x,"game_versions"),mc)&&Has(Val(x,"loaders"),loader))
                .OrderByDescending(x=>S(x,"version_type")=="release").ThenByDescending(x=>S(x,"date_published"));
        }
        public static Dictionary<string,object> Latest(string project,string mc,string loader){
            var r=Releases(project,mc,loader).FirstOrDefault();
            if(r==null)throw new InvalidDataException("No hay versión admitida "+loader+" "+mc+" de "+project);
            return r;
        }
        public static Dictionary<string,object> Asset(Dictionary<string,object> version,string folder,string extension){
            var files=Arr(Val(version,"files")).Select(Obj).Where(x=>S(x,"filename").EndsWith(extension,StringComparison.OrdinalIgnoreCase)).ToList();
            var f=files.FirstOrDefault(x=>Convert.ToBoolean(Val(x,"primary")??false))??files.FirstOrDefault(x=>!Regex.IsMatch(S(x,"filename"),"(sources|javadoc|dev)\\.jar$",RegexOptions.IgnoreCase));
            if(f==null)throw new InvalidDataException("Archivo no disponible: "+S(version,"name"));
            string filename=S(f,"filename"),url=S(f,"url");Uri u=new Uri(url);
            if(filename!=Path.GetFileName(filename)||filename.IndexOfAny(Path.GetInvalidFileNameChars())>=0||u.Scheme!="https"||u.Host!="cdn.modrinth.com")throw new InvalidDataException("Archivo no valido.");
            string hash=S(Obj(Val(f,"hashes")),"sha512");long size=Convert.ToInt64(Val(f,"size"));
            if(!Regex.IsMatch(hash,"^[a-fA-F0-9]{128}$")||size<=0||size>300L*1024*1024)throw new InvalidDataException("Hash/tamano no valido: "+filename);
            return new Dictionary<string,object>{{"path",folder+"/"+filename},{"sha512",hash},{"url",url},{"size",size},{"project",S(version,"project_id")},{"version",S(version,"id")}};
        }
        // Fabric's embedded requirements can be stricter than Modrinth's dependency list.
        static Dictionary<string,object> Manifest(Dictionary<string,object> version,Action<string> log){
            var item=Asset(version,"mods",".jar");
            string temp=Path.Combine(Path.GetTempPath(),"JJFOOX-check-"+Guid.NewGuid().ToString("N"));
            try{
                Installer.DownloadAsset(item,temp,log);
                using(var stream=File.OpenRead(SafePath(temp,S(item,"path"))))
                using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
                    var entry=zip.GetEntry("fabric.mod.json");
                    if(entry==null||entry.Length>1048576)throw new InvalidDataException("Manifiesto Fabric inválido.");
                    using(var reader=new StreamReader(entry.Open()))return Parse(reader.ReadToEnd());
                }
            }finally{if(Directory.Exists(temp))Directory.Delete(temp,true);}
        }
        internal static bool AcceptsSodium(object rule,string installed){
            // Only accept verifiable exact requirements. Skip unfamiliar ranges conservatively.
            if(String.IsNullOrWhiteSpace(installed)||rule==null)return false;
            if(rule is object[])return Arr(rule).Any(x=>AcceptsSodium(x,installed));
            string wanted=Convert.ToString(rule).Trim();
            if(wanted.StartsWith("="))wanted=wanted.Substring(1).Trim();
            return wanted=="*"||wanted==installed||wanted==installed.Split('+')[0];
        }
        static void AddOptions(Resolver resolver,ModSpec mod,GameVersion game,Action<string> log){
            var sodium=resolver.Chosen["AANobbMI"];
            string installed=S(Manifest(sodium,log),"version");
            foreach(var release in Releases(mod.Slug,game.Mc,"fabric").Take(5)){
                var previous=new Dictionary<string,Dictionary<string,object>>(resolver.Chosen,StringComparer.Ordinal);
                try{
                    var metadata=Manifest(release,log);
                    var deps=Val(metadata,"depends") as Dictionary<string,object>;
                    if(deps==null||!AcceptsSodium(Val(deps,"sodium"),installed)){
                        log(mod.Name+" "+S(metadata,"version")+" descartado para Sodium "+installed);
                        continue;
                    }
                    resolver.Resolve(mod.Slug,S(release,"id"));
                    resolver.Check();
                    log(mod.Name+" "+S(metadata,"version")+" para Sodium "+installed);
                    return;
                }catch(Exception ex){resolver.Chosen=previous;log(mod.Name+": "+ex.Message);}
            }
            throw new InvalidDataException("No se verificó una versión para Sodium "+installed);
        }
        static void CheckNames(List<Dictionary<string,object>> files){if(files.Select(x=>S(x,"path")).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=files.Count)throw new InvalidDataException("Nombres de archivos duplicados.");}
        public static List<Dictionary<string,object>> Resolve(GameVersion v,Action<string> log,List<string> omitted,Dictionary<string,string> shaderFiles){
            Resolver resolver=new Resolver(v);
            foreach(ModSpec m in Specs(v)){
                log("Buscando "+m.Name+" para "+v.Mc+"...");
                var backup=new Dictionary<string,Dictionary<string,object>>(resolver.Chosen,StringComparer.Ordinal);
                try{
                    if(m.Slug=="sodium-extra"||m.Slug=="reeses-sodium-options")AddOptions(resolver,m,v,log);
                    else resolver.Resolve(m.Slug,m.Pin);
                    resolver.Check();CheckNames(resolver.Chosen.Values.Select(x=>Asset(x,"mods",".jar")).ToList());}
                catch(Exception e){resolver.Chosen=backup;if(m.Required)throw new InvalidOperationException("No se pudo preparar "+m.Name+": "+e.Message,e);omitted.Add(m.Name+": "+e.Message);log("Opcional omitido: "+m.Name);}
            }
            foreach(var chosen in resolver.Chosen.Values.Where(x=>S(x,"version_type")!="release"))
                log("Versión preliminar: "+S(chosen,"name")+" ("+S(chosen,"version_type")+")");
            var result=resolver.Chosen.Values.Select(x=>Asset(x,"mods",".jar")).ToList();
            foreach(string slug in new[]{"makeup-ultra-fast-shaders","complementary-reimagined"}){
                log("Buscando shader "+slug+"...");
                try{
                    var a=Asset(Latest(slug,v.Mc,"iris"),"shaderpacks",".zip");
                    result.Add(a);shaderFiles[slug]=Path.GetFileName(S(a,"path"));
                }catch(Exception e){omitted.Add(slug+": "+e.Message);log("Shader opcional omitido: "+slug);}
            }
            CheckNames(result);return result;
        }
        public static string Loader(GameVersion v){
            foreach(object row in Arr(Get("https://meta.fabricmc.net/v2/versions/loader/"+v.Mc))){var l=Obj(Val(Obj(row),"loader"));if(Convert.ToBoolean(Val(l,"stable")??false)){string s=S(l,"version");Id(s);return s;}}
            throw new InvalidDataException("No se encontro Fabric Loader estable.");
        }
        public static string SafePath(string root,string relative){
            string basis=Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar;
            string dest=Path.GetFullPath(Path.Combine(root,relative));
            if(!dest.StartsWith(basis,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Ruta no segura: "+relative);
            return dest;
        }
        public static void Save(string path,string contents){
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp=path+".ultrafps.tmp";File.WriteAllText(temp,contents,Utf8);
            if(File.Exists(path))File.Replace(temp,path,path+".ultrafps.bak");else File.Move(temp,path);
        }
        public static void Merge(string path,Dictionary<string,string> changes,char separator){
            var lines=File.Exists(path)?File.ReadAllLines(path).ToList():new List<string>();var found=new HashSet<string>(StringComparer.Ordinal);
            for(int i=0;i<lines.Count;i++){int p=lines[i].IndexOf(separator);if(p<1)continue;string key=lines[i].Substring(0,p);
                if(changes.ContainsKey(key)){lines[i]=key+separator+changes[key];found.Add(key);}
            }
            foreach(var kv in changes)if(!found.Contains(kv.Key))lines.Add(kv.Key+separator+kv.Value);
            Save(path,String.Join(Environment.NewLine,lines)+Environment.NewLine);
        }
    }
    static class Installer{
        public static readonly string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"JJFOOXClient");
        public static string Root{get{return Path.Combine(Home,"prism");}}
        static string Cache{get{return Path.Combine(Home,"cache-v3");}}
        public static string Instance(GameVersion v){return Path.Combine(Root,"instances",v.InstanceId);}
        public static string Game(GameVersion v){string modern=Path.Combine(Instance(v),"minecraft");return Directory.Exists(modern)&&!Directory.Exists(Path.Combine(Instance(v),".minecraft"))?modern:Path.Combine(Instance(v),".minecraft");}
        static string Receipt(GameVersion v){return Path.Combine(Instance(v),"jjfoox-v3.json");}
        public static bool HasReceipt(GameVersion v){return File.Exists(Receipt(v))&&File.Exists(Path.Combine(Instance(v),"mmc-pack.json"));}
        static bool Valid(string path,Dictionary<string,object> item){
            return File.Exists(path)&&new FileInfo(path).Length==Convert.ToInt64(Catalog.Val(item,"size"))&&Catalog.Sha(path,false)==Catalog.S(item,"sha512").ToLowerInvariant();
        }
        public static void DownloadAsset(Dictionary<string,object> item,string target,Action<string> log){
            Directory.CreateDirectory(Cache);
            string hash=Catalog.S(item,"sha512").ToLowerInvariant();string source=Path.Combine(Cache,hash+".bin");
            if(!Valid(source,item)){
                string tmp=source+".part";if(File.Exists(tmp))File.Delete(tmp);
                log("Descargando "+Path.GetFileName(Catalog.S(item,"path"))+"...");
                try{Catalog.Download(Catalog.S(item,"url"),tmp);if(!Valid(tmp,item))throw new InvalidDataException("SHA-512 o tamano incorrecto.");
                    if(File.Exists(source))File.Delete(source);File.Move(tmp,source);
                }finally{if(File.Exists(tmp))File.Delete(tmp);}
            }else log("Cache verificada: "+Path.GetFileName(Catalog.S(item,"path")));
            string dest=Catalog.SafePath(target,Catalog.S(item,"path"));Directory.CreateDirectory(Path.GetDirectoryName(dest));
            if(File.Exists(dest)&&!Valid(dest,item))File.Copy(dest,dest+".bak",true);
            File.Copy(source,dest,true);
        }
        static string PackJson(GameVersion v,string loader){
            return Catalog.Serialize(new {formatVersion=1,components=new object[]{
                // Prism resolves the LWJGL version specified by the Minecraft component.
                new {uid="net.minecraft",version=v.Mc,important=true},
                new {uid="net.fabricmc.intermediary",version=v.Mc,dependencyOnly=true},
                new {uid="net.fabricmc.fabric-loader",version=loader}
            }});
        }
        static bool HasGraphicsStack(IEnumerable<Dictionary<string,object>> files){
            var ids=new HashSet<string>(files.Where(x=>Catalog.S(x,"path").StartsWith("mods/")).Select(x=>Catalog.S(x,"project")),StringComparer.Ordinal);
            return ids.Contains("YL57xq9U")&&ids.Contains("AANobbMI");
        }
        public static string ShaderFolder(GameVersion v){return Path.Combine(Game(v),"shaderpacks");}
        static bool Validate(GameVersion v,Action<string> log){
            try{
                if(!HasReceipt(v))return false;var doc=Catalog.Read(Receipt(v));
                if(Catalog.S(doc,"features")!=Social.Key||Catalog.S(doc,"minecraft")!=v.Mc||Catalog.S(doc,"schema")!="6"||Catalog.Arr(Catalog.Val(doc,"files")).Length<1)return false;
                if(!HasGraphicsStack(Catalog.Arr(Catalog.Val(doc,"files")).Select(Catalog.Obj)))return false;
                foreach(object a in Catalog.Arr(Catalog.Val(doc,"files"))){var m=Catalog.Obj(a);if(!Valid(Catalog.SafePath(Game(v),Catalog.S(m,"path")),m))return false;}
                return true;
            }catch(Exception e){log("No se pudo verificar el cliente: "+e.Message);return false;}
        }
        public static void Prepare(GameVersion v,Profile profile,int ram,string shader,bool repair,Action<string> log){
            Directory.CreateDirectory(Home);Directory.CreateDirectory(Path.Combine(Root,"instances"));
            // Exclusive per launcher data root; do not create duplicate installations.
            using(var installLock=new FileStream(Path.Combine(Home,"install-v3.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
                if(repair||!Validate(v,log)){
                    log("Preparando cliente Fabric "+v.Mc+"...");
                    string stage=Path.Combine(Home,"stage-"+Guid.NewGuid().ToString("N"));
                    string stageGame=Path.Combine(stage,".minecraft");
                    string dest=Instance(v), gd=Game(v);
                    Directory.CreateDirectory(Path.Combine(stageGame,"mods"));Directory.CreateDirectory(Path.Combine(stageGame,"shaderpacks"));
                    try{
                        var omitted=new List<string>();var shaders=new Dictionary<string,string>();var files=Catalog.Resolve(v,log,omitted,shaders);
                        if(shader!=""&&!shader.EndsWith(".zip",StringComparison.OrdinalIgnoreCase)&&!shaders.ContainsKey(shader))throw new InvalidOperationException("No hay version compatible del shader elegido. Selecciona Sin shaders y reintenta.");
                        if(!HasGraphicsStack(files))throw new InvalidDataException("Faltan Iris o Sodium oficiales para "+v.Mc+". Prueba otra versión.");
                        string loader=Catalog.Loader(v);
                        int n=0;
                        foreach(var file in files){
                            log("Archivo "+(++n)+"/"+files.Count+": "+Path.GetFileName(Catalog.S(file,"path")));
                            DownloadAsset(file,stageGame,log);
                        }
                        File.WriteAllText(Path.Combine(stage,"mmc-pack.json"),PackJson(v,loader),Catalog.Utf8);
                        Catalog.Merge(Path.Combine(stage,"instance.cfg"),profile.Instance(v,ram),'=');
                        File.WriteAllText(Path.Combine(stage,"jjfoox-v3.json"),Catalog.Serialize(new{schema=6,features=Social.Key,minecraft=v.Mc,fabric=loader,files=files,shaders=shaders,omitted=omitted}),Catalog.Utf8);
                        if(!Directory.Exists(dest))Directory.Move(stage,dest);
                        else{
                            // Preserve all world saves, settings and user data. Back up old mod folders.
                            string backup=Path.Combine(dest,"backup-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff"));
                            Directory.CreateDirectory(backup);Directory.CreateDirectory(gd);
                            var swapped=new List<string>();
                            try{
                                // Keep user zip files, unpacked shaders and per-pack settings in place.
                                string packs=Path.Combine(gd,"shaderpacks");Directory.CreateDirectory(packs);
                                foreach(string pack in Directory.GetFiles(Path.Combine(stageGame,"shaderpacks"),"*.zip")){
                                    string target=Path.Combine(packs,Path.GetFileName(pack));
                                    if(File.Exists(target)){
                                        if(Catalog.Sha(target,false)==Catalog.Sha(pack,false))continue;
                                        File.Copy(target,Path.Combine(backup,Path.GetFileName(pack)));
                                    }
                                    File.Copy(pack,target,true);
                                }
                                foreach(string folder in new[]{"mods"}){
                                    string old=Path.Combine(gd,folder),newDir=Path.Combine(stageGame,folder);
                                    if(Directory.Exists(old))Directory.Move(old,Path.Combine(backup,folder));
                                    swapped.Add(folder);
                                    Directory.Move(newDir,old);
                                }
                                Catalog.Save(Path.Combine(dest,"mmc-pack.json"),File.ReadAllText(Path.Combine(stage,"mmc-pack.json")));
                                Catalog.Save(Receipt(v),File.ReadAllText(Path.Combine(stage,"jjfoox-v3.json")));
                            }catch{
                                foreach(string folder in swapped){string old=Path.Combine(gd,folder),bk=Path.Combine(backup,folder);
                                    if(Directory.Exists(old))Directory.Delete(old,true);
                                    if(Directory.Exists(bk))Directory.Move(bk,old);
                                }throw;
                            }
                            log("Copia de mods anteriores: "+backup);
                        }
                        log("Cliente listo: "+files.Count+" archivos. Opcionales omitidos: "+omitted.Count+".");
                    }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
                }else log("Cliente instalado y archivos verificados.");
                var receipt=Catalog.Read(Receipt(v));
                var shaderFiles=Catalog.Obj(Catalog.Val(receipt,"shaders"));
                if(shader.EndsWith(".zip",StringComparison.OrdinalIgnoreCase)&&Path.GetFileName(shader)==shader)shaderFiles[shader]=shader;
                if(shader!=""&&!shaderFiles.ContainsKey(shader))throw new InvalidOperationException("El shader seleccionado no esta disponible. Elige Sin shaders o repara.");
                string chosen=shader==""?"":Catalog.S(shaderFiles,shader);
                Extras.Sync(v);
                if(chosen!=""&&!File.Exists(Path.Combine(Game(v),"shaderpacks",chosen)))throw new IOException("Vuelve a descargar el shader o elige Sin shaders.");
                Apply(v,profile,ram,chosen);
                if(Catalog.Arr(Catalog.Val(receipt,"files")).Select(Catalog.Obj).Any(x=>Catalog.S(x,"project")=="w7ThoJFB"&&Catalog.S(x,"path").StartsWith("mods/")))
                    ConfigureZoomKey(Game(v));
            }
        }
        static void ConfigureZoomKey(string gd){
            string options=Path.Combine(gd,"options.txt"), marker=Path.Combine(gd,"jjfoox-controls-v1.txt");
            if(File.Exists(marker))return;
            const string toolbar="key_key.saveToolbarActivator";
            var current=File.Exists(options)?File.ReadAllLines(options).LastOrDefault(x=>x.StartsWith(toolbar+":",StringComparison.Ordinal)):null;
            // Free the vanilla Creative save-toolbar C binding. Preserve all other user bindings.
            if(current==null||current==toolbar+":key.keyboard.c")
                Catalog.Merge(options,new Dictionary<string,string>{{toolbar,"key.keyboard.unknown"}},':');
            Catalog.Save(marker,"Zoomify: configuración inicial de C"+Environment.NewLine);
        }
        static void Apply(GameVersion v,Profile profile,int ram,string shaderFile){
            string gd=Game(v);Directory.CreateDirectory(Path.Combine(gd,"config"));
            Catalog.Merge(Path.Combine(Instance(v),"instance.cfg"),profile.Instance(v,ram),'=');
            string options=Path.Combine(gd,"options.txt");
            if(!File.Exists(options))File.WriteAllText(options,"lang:es_mx"+Environment.NewLine,Catalog.Utf8);
            Catalog.Merge(options,profile.Options(shaderFile!=""),':');
            var iris=new Dictionary<string,string>{{"enableShaders",shaderFile==""?"false":"true"},{"shaderPack",shaderFile}};
            string irisFile=Path.Combine(gd,"config","iris.properties");
            SaveIris(irisFile,iris,Social.KeepIris);
        }
        static void SaveIris(string path,Dictionary<string,string> settings,bool keep){
            if(keep&&File.Exists(path))return;
            Catalog.Merge(path,settings,'=');
        }
        public static void SelfTest(){
            if(Catalog.CameraProject(new GameVersion("1.21.11"))!="freelookperspective"||
               Catalog.CameraProject(new GameVersion("26.2"))!="freelook-unsense"||
               !Catalog.PermittedRelease("emotecraft","beta")||
               !Catalog.PermittedRelease("pZ2wrerK","beta")||
               Catalog.PermittedRelease("emotecraft","alpha")||
               Catalog.PermittedRelease("sodium","beta")||
               !Catalog.PermittedRelease("zoomify","release"))
                throw new Exception("Error en la selección de controles y emotes.");
            const string installed="0.8.14+mc1.21.11";
            if(Catalog.AcceptsSodium("0.8.15+mc1.21.11",installed)||
               Catalog.AcceptsSodium("=0.8.15",installed)||
               Catalog.AcceptsSodium(null,installed)||
               !Catalog.AcceptsSodium("="+installed,installed)||
               !Catalog.AcceptsSodium(new object[]{"0.8.15", "0.8.14"},installed))
                throw new Exception("Error al verificar los complementos de Sodium.");
            string temp=Path.Combine(Path.GetTempPath(),"JJFOOX-v3-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
            try{
                foreach(GameVersion v in GameVersion.All){
                    var doc=Catalog.Parse(PackJson(v,"0.16.14"));var comps=Catalog.Arr(Catalog.Val(doc,"components")).Select(Catalog.Obj).ToList();
                    if(!comps.Any(x=>Catalog.S(x,"uid")=="net.minecraft"&&Catalog.S(x,"version")==v.Mc)||!comps.Any(x=>Catalog.S(x,"uid")=="net.fabricmc.fabric-loader"))throw new Exception("Metadata de instancia incorrecta");
                }
                var enabled=Catalog.Specs(GameVersion.All[0]).Where(x=>x.Required).Select(x=>x.Slug).ToList();
                if(!enabled.Contains("iris")||!enabled.Contains("sodium")||enabled.IndexOf("iris")>enabled.IndexOf("sodium"))throw new Exception("La pila gráfica es obligatoria.");
                string irisPath=Path.Combine(temp,"iris.properties");
                string original="enableShaders=true\nshaderPack=Test.zip\n";
                File.WriteAllText(irisPath,original);
                var off=new Dictionary<string,string>{{"enableShaders","false"},{"shaderPack",""}};
                SaveIris(irisPath,off,true);
                if(File.ReadAllText(irisPath)!=original)throw new Exception("Se sobrescribió la selección de Iris");
                SaveIris(irisPath,off,false);
                if(!File.ReadAllText(irisPath).Contains("enableShaders=false"))throw new Exception("No se pudo apagar Iris");
                string cfg=Path.Combine(temp,"options.txt");File.WriteAllText(cfg,"lang:es_mx\nrenderDistance:12\n");
                Catalog.Merge(cfg,Profile.All[0].Options(false),':');if(!File.ReadAllText(cfg).Contains("renderDistance:4"))throw new Exception("Preset incorrecto.");
                string controls=Path.Combine(temp,"controls");Directory.CreateDirectory(controls);
                string keyfile=Path.Combine(controls,"options.txt");
                File.WriteAllText(keyfile,"lang:es_mx\nkey_key.saveToolbarActivator:key.keyboard.c\nkey_key.jump:key.keyboard.space\n");
                ConfigureZoomKey(controls);
                if(!File.ReadAllText(keyfile).Contains("key_key.saveToolbarActivator:key.keyboard.unknown")||
                   !File.ReadAllText(keyfile).Contains("key_key.jump:key.keyboard.space"))
                    throw new Exception("No se respetaron los controles existentes.");
                File.WriteAllText(keyfile,"key_key.saveToolbarActivator:key.keyboard.k\n");
                ConfigureZoomKey(controls);
                if(!File.ReadAllText(keyfile).Contains("key_key.saveToolbarActivator:key.keyboard.k"))
                    throw new Exception("Los controles se sobrescribieron en otro inicio.");
                string custom=Path.Combine(temp,"custom");Directory.CreateDirectory(custom);
                File.WriteAllText(Path.Combine(custom,"options.txt"),"key_key.saveToolbarActivator:key.keyboard.k\n");
                ConfigureZoomKey(custom);
                if(!File.ReadAllText(Path.Combine(custom,"options.txt")).Contains("key_key.saveToolbarActivator:key.keyboard.k"))
                    throw new Exception("Se eliminó un atajo personalizado.");
                var controlsMods=Catalog.Specs(new GameVersion("1.21.11"));
                if(!controlsMods.Any(x=>x.Slug=="zoomify")||!controlsMods.Any(x=>x.Slug=="freelookperspective")||
                   !controlsMods.Any(x=>x.Slug=="emotecraft"))
                    throw new Exception("Faltan los módulos de controles por defecto.");
                string result=Path.Combine(temp,"hash.txt");File.WriteAllText(result,"test",Catalog.Utf8);
                if(Catalog.Sha(result,true)!="9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08")throw new Exception("SHA-256 incorrecto.");
                bool blocked=false;try{Catalog.SafePath(temp,"../escape");}catch(InvalidDataException){blocked=true;}if(!blocked)throw new Exception("Ruta no bloqueada");
                var fake=Catalog.Parse("{\"name\":\"fixture\",\"files\":[{\"filename\":\"fixture.zip\",\"primary\":true,\"url\":\"https://cdn.modrinth.com/data/fixture.zip\",\"size\":123,\"hashes\":{\"sha512\":\""+new string('a',128)+"\"}}]}");
                if(Catalog.S(Catalog.Asset(fake,"shaderpacks",".zip"),"path")!="shaderpacks/fixture.zip")throw new Exception("Shader metadata incorrecta");
                string zipPath=Path.Combine(temp,"test.zip"),outDir=Path.Combine(temp,"out");
                using(var z=new ZipArchive(File.Create(zipPath),ZipArchiveMode.Create)){using(var w=new StreamWriter(z.CreateEntry("test/file.txt").Open()))w.Write("ok");}
                Engine.Extract(zipPath,outDir);
                if(File.ReadAllText(Path.Combine(outDir,"test","file.txt"))!="ok")throw new Exception("Extraccion incorrecta");
            }finally{Directory.Delete(temp,true);}
        }
    }
    static class Engine{
        static string PathFile{get{return Path.Combine(Installer.Home,"engine.txt");}}
        static string Portable{get{return Path.Combine(Installer.Home,"engine-v3");}}
        public static string Find(){
            if(File.Exists(PathFile)){string p=File.ReadAllText(PathFile).Trim();if(Valid(p))return p;}
            var dirs=new[]{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"PrismLauncher"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"PrismLauncher"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","PrismLauncher"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PrismLauncher"),Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PrismLauncher")};
            foreach(string d in dirs){string p=Path.Combine(d,"prismlauncher.exe");if(Valid(p))return p;}
            if(Directory.Exists(Portable))return Directory.GetFiles(Portable,"prismlauncher.exe",SearchOption.AllDirectories).FirstOrDefault();
            return null;
        }
        static bool Valid(string p){return File.Exists(p)&&String.Equals(Path.GetFileName(p),"prismlauncher.exe",StringComparison.OrdinalIgnoreCase);}
        public static void Save(string p){if(!Valid(p))throw new InvalidOperationException("Selecciona prismlauncher.exe oficial.");Catalog.Save(PathFile,p);}
        public static void Extract(string zipPath,string target){
            Directory.CreateDirectory(target);long total=0;
            using(var zip=new ZipArchive(File.OpenRead(zipPath),ZipArchiveMode.Read)){
                foreach(var e in zip.Entries){
                    string p=Catalog.SafePath(target,e.FullName.Replace('/',Path.DirectorySeparatorChar));
                    total+=e.Length;if(total>1024L*1024*1024)throw new InvalidDataException("Archivo portable demasiado grande.");
                    if(e.Name==""){Directory.CreateDirectory(p);continue;}
                    Directory.CreateDirectory(Path.GetDirectoryName(p));
                    using(Stream from=e.Open())using(Stream to=new FileStream(p,FileMode.CreateNew,FileAccess.Write))from.CopyTo(to);
                }
            }
        }
        public static string Ensure(Action<string> log){
            string existing=Find();if(existing!=null)return existing;
            if(!Environment.Is64BitOperatingSystem)throw new InvalidOperationException("Necesitas Windows de 64 bits.");
            log("Consultando la version estable oficial de Prism Launcher...");
            var release=Catalog.Obj(Catalog.Get("https://api.github.com/repos/PrismLauncher/PrismLauncher/releases/latest"));
            var assets=Catalog.Arr(Catalog.Val(release,"assets")).Select(Catalog.Obj).ToList();
            // Portable x64 official release only, no unofficial forks or ARM archives.
            var asset=assets.FirstOrDefault(a=>Regex.IsMatch(Catalog.S(a,"name"),"^PrismLauncher-Windows-MSVC-Portable-[A-Za-z0-9._-]+\\.zip$",RegexOptions.IgnoreCase));
            if(asset==null)throw new InvalidOperationException("No aparece el portable x64 oficial. Instala Prism desde Ajustes.");
            string url=Catalog.S(asset,"browser_download_url"),digest=Catalog.S(asset,"digest");
            Uri u=new Uri(url);
            if(u.Scheme!="https"||u.Host!="github.com"||!u.AbsolutePath.StartsWith("/PrismLauncher/PrismLauncher/releases/download/",StringComparison.Ordinal)||!Regex.IsMatch(digest,"^sha256:[a-fA-F0-9]{64}$"))
                throw new InvalidOperationException("No hay SHA-256 oficial para la descarga. Usa la pagina de Prism en Ajustes.");
            string stage=Path.Combine(Installer.Home,"engine-stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);
            try{
                string zip=Path.Combine(stage,"engine.zip"),unzip=Path.Combine(stage,"files");
                log("Descargando motor Prism portable oficial...");
                Catalog.Download(url,zip);
                if(Catalog.Sha(zip,true)!=digest.Substring(7).ToLowerInvariant())throw new InvalidDataException("SHA-256 de Prism incorrecto.");
                Extract(zip,unzip);string p=Directory.GetFiles(unzip,"prismlauncher.exe",SearchOption.AllDirectories).FirstOrDefault();if(p==null)throw new InvalidDataException("No se encontro el ejecutable de Prism.");
                string relative=p.Substring(unzip.Length).TrimStart(Path.DirectorySeparatorChar);
                if(Directory.Exists(Portable))Directory.Move(Portable,Portable+"-backup-"+Guid.NewGuid().ToString("N"));
                Directory.Move(unzip,Portable);string exe=Path.Combine(Portable,relative);Save(exe);log("Motor Prism verificado y listo.");return exe;
            }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
        }
        public static bool Running(){return Process.GetProcessesByName("prismlauncher").Length>0;}
        public static bool GameRunning(){foreach(Process p in Process.GetProcessesByName("javaw")){try{if(p.MainWindowTitle.IndexOf("Minecraft",StringComparison.OrdinalIgnoreCase)>=0)return true;}catch{}}return false;}
        static string Quote(string s){return "\""+s.Replace("\"","\\\"")+"\"";}
        public static void Start(string exe,string id){
            if(!Valid(exe))throw new InvalidOperationException("El motor Prism no esta disponible.");
            Directory.CreateDirectory(Installer.Root);
            string cmd="--dir "+Quote(Installer.Root)+(String.IsNullOrEmpty(id)?"":" --launch "+Quote(id));
            Process.Start(new ProcessStartInfo(exe,cmd){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)});
        }
    }
    sealed class Hit {
        public string Id,Title,Author,Details;
        public override string ToString(){return Title+"    ·    "+Author;}
    }
    static class Extras {
        public static string Base(GameVersion v){return Path.Combine(Installer.Home,"library-v3",v.Mc);}
        public static string Folder(bool shader){return shader?"shaderpacks":"resourcepacks";}
        public static string[] Local(GameVersion v,bool shader){
            string d=Path.Combine(Base(v),Folder(shader));
            return Directory.Exists(d)?Directory.GetFiles(d,"*.zip").Select(x=>Path.GetFileName(x)).OrderBy(x=>x).ToArray():new string[0];
        }
        static string Query(GameVersion v,bool shader,string term){
            var f=new List<string[]>{new[]{"project_type:"+(shader?"shader":"resourcepack")},new[]{"versions:"+v.Mc}};
            if(shader)f.Add(new[]{"categories:iris"});
            return "https://api.modrinth.com/v2/search?limit=30&index="+(term==""?"downloads":"relevance")+"&query="+Uri.EscapeDataString(term)+"&facets="+Uri.EscapeDataString(Catalog.Serialize(f));
        }
        public static Hit[] Find(GameVersion v,bool shader,string term){
            var d=Catalog.Obj(Catalog.Get(Query(v,shader,term)));
            return Catalog.Arr(Catalog.Val(d,"hits")).Select(Catalog.Obj).Select(x=>new Hit{Id=Catalog.S(x,"project_id"),Title=Catalog.S(x,"title"),Author=Catalog.S(x,"author"),Details=Catalog.S(x,"description")}).ToArray();
        }
        public static string Fetch(GameVersion v,bool shader,Hit hit,Action<string> log){
            var ver=Catalog.Latest(hit.Id,v.Mc,shader?"iris":"minecraft");
            if(Catalog.S(ver,"project_id")!=hit.Id)throw new InvalidDataException("El proyecto cambió.");
            var asset=Catalog.Asset(ver,Folder(shader),".zip");
            string name=Path.GetFileName(Catalog.S(asset,"path"));
            if(name.Contains("\n")||name.Contains("\r"))throw new InvalidDataException();
            Installer.DownloadAsset(asset,Base(v),log);
            if(shader){
                string dir=Installer.ShaderFolder(v);Directory.CreateDirectory(dir);
                string target=Path.Combine(dir,name);
                if(File.Exists(target))File.Copy(target,target+".bak",true);
                File.Copy(Path.Combine(Base(v),Folder(true),name),target,true);
            }else if(Installer.HasReceipt(v)&&!Engine.GameRunning())Sync(v);
            return name;
        }
        public static void Sync(GameVersion v){
            foreach(bool shader in new[]{false,true}){
                string folder=Folder(shader),dest=Path.Combine(Installer.Game(v),folder);
                Directory.CreateDirectory(dest);
                foreach(string name in Local(v,shader)){
                    string src=Path.Combine(Base(v),folder,name),file=Path.Combine(dest,name);
                    if(File.Exists(file)&&(shader||Catalog.Sha(file,false)==Catalog.Sha(src,false)))continue;
                    if(File.Exists(file))File.Copy(file,file+".bak",true);
                    File.Copy(src,file,true);
                }
            }
        }
        public static void Test(){
            var versions=GameVersion.Filter(Catalog.Parse(Catalog.Serialize(new{versions=new[]{new{id="26.4",type="release"},new{id="1.21.11",type="release"},new{id="1.21.10",type="release"},new{id="26.5",type="snapshot"}}})));
            if(versions.Length!=2||versions[0].Mc!="1.21.11"||versions[1].Mc!="26.4")throw new Exception("Version filter failed");

            foreach(var v in GameVersion.All)foreach(bool shader in new[]{true,false}){
                string q=Uri.UnescapeDataString(Query(v,shader,"snow + ice"));
                if(!q.Contains("versions:"+v.Mc)||!q.Contains(shader?"project_type:shader":"project_type:resourcepack")||q.Contains("categories:iris")!=shader)throw new Exception("Filtro incorrecto");
            }
        }
    }
    static class Social {
        public static bool Discord=true,Cosmetics=true,Emotes=true,KeepIris=true;
        public static string Key{get{return (Discord?"D":"-")+(Cosmetics?"C":"-")+(Emotes?"E":"-");}}
    }
    sealed class Vista:Panel {
        public Vista(){DoubleBuffered=true;}
        protected override void OnPaint(PaintEventArgs e){
            Graphics g=e.Graphics;g.ScaleTransform(Width/808f,Height/192f);
            using(var sky=new LinearGradientBrush(new Rectangle(0,0,808,192),Color.FromArgb(23,13,68),Color.FromArgb(194,99,255),90f))g.FillRectangle(sky,0,0,808,192);
            using(var brush=new SolidBrush(Color.FromArgb(227,250,255)))g.FillEllipse(brush,581,36,85,85);
            var rand=new Random(13);
            for(int i=0;i<60;i++)g.FillRectangle(Brushes.Lavender,rand.Next(808),rand.Next(55),2,2);
            for(int layer=0;layer<3;layer++){
                using(var b=new SolidBrush(new[]{Color.FromArgb(107,79,123),Color.FromArgb(54,53,93),Color.FromArgb(24,33,58)}[layer])){
                    for(int x=0;x<808;x+=8){
                        int y=88+layer*34+(int)(24*Math.Cos(x/53.0+layer)+13*Math.Sin(x/25.0)+rand.Next(6));
                        y=(y/5)*5;g.FillRectangle(b,x,y,8,200-y);
                        if(layer==2&&rand.Next(5)==0){g.FillRectangle(b,x,y-38,4,46);for(int a=1;a<5;a++)g.FillRectangle(b,x+2-4*a,y-48+8*a,8*a,9);}
                    }
                }
            }
            using(var shade=new LinearGradientBrush(new Rectangle(0,0,808,192),Color.FromArgb(220,11,17,34),Color.Transparent,0f))g.FillRectangle(shade,0,0,808,192);
            string[] fox={"OO          OO","OPO        OPO","OPPOOOOOOOOPPO","OOWOOOOOOOOWOO"," OOOOOWWOOOOO "," OOKKOWWOKKOO "," WWWWWWWWWWWW ","  WWWWKKWWWW  ","    WWWWWW    "};
            using(var orange=new SolidBrush(Color.FromArgb(255,142,67)))
            using(var pink=new SolidBrush(Color.FromArgb(255,183,205))){
                for(int row=0;row<fox.Length;row++)for(int col=0;col<fox[row].Length;col++){
                    char c=fox[row][col];if(c==' ')continue;
                    Brush fill=c=='O'?orange:c=='P'?pink:c=='W'?Brushes.White:Brushes.MidnightBlue;
                    g.FillRectangle(fill,447+col*9,54+row*9,9,9);
                }
            }
            using(var font=new Font("Segoe UI",34,FontStyle.Bold))g.DrawString("JJFOOX",font,Brushes.White,31,39);
            using(var font=new Font("Segoe UI",15,FontStyle.Bold))g.DrawString("FPS SUPER PLUS - ClientMC",font,Brushes.Lavender,35,103);
        }
    }
    sealed class Launcher:Form{
        readonly Color bg=Color.FromArgb(15,12,35),tile=Color.FromArgb(43,32,77),mint=Color.FromArgb(199,169,255),sub=Color.FromArgb(176,187,208);
        readonly Panel body=new Panel();readonly Label status=new Label();readonly ProgressBar bar=new ProgressBar();
        readonly List<Button> tabs=new List<Button>();
        readonly string[] titles={"Jugar","Texturas","Shaders","Ajustes","Estilo y Discord"};
        readonly string logPath=Path.Combine(Installer.Home,"launcher-v3.log"),prefs=Path.Combine(Installer.Home,"v3-settings.txt");
        GameVersion v=GameVersion.All[0];int profile=0,ram=2048,page=0;bool busy;
        string shader="keep";string[] builtins={"keep","","makeup-ultra-fast-shaders","complementary-reimagined"};
        string[] names={"Elegir en Iris · Conservar mi selección","Apagar shaders al iniciar","MakeUp Ultra Fast","Complementary Reimagined"};
        Label LabelAt(Control p,string text,int x,int y,int w,int h,int size,bool bold){
            var l=new Label{Text=text,Bounds=new Rectangle(x,y,w,h),Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=bold?Color.White:sub,AutoEllipsis=true,UseMnemonic=false};p.Controls.Add(l);return l;
        }
        Button Btn(Control p,string text,int x,int y,int w,int h,bool primary,Action action){
            var b=new Button{Text=text,Bounds=new Rectangle(x,y,w,h),BackColor=primary?mint:tile,ForeColor=primary?bg:Color.White,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,Font=new Font("Segoe UI",10,FontStyle.Bold)};
            b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>Guard(action);p.Controls.Add(b);return b;
        }
        ComboBox Choice(int x,int y,int w,string[] items,int selected){
            var c=new ComboBox{Bounds=new Rectangle(x,y,w,34),Font=new Font("Segoe UI",12),BackColor=tile,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList};
            c.Items.AddRange(items);c.SelectedIndex=Math.Max(0,selected);body.Controls.Add(c);return c;
        }
        public Launcher(){
            Directory.CreateDirectory(Installer.Home);
            Text="JJFOOX FPS SUPER PLUS - ClientMC  |  Controles";Font=new Font("Segoe UI",10);BackColor=bg;ForeColor=Color.White;ClientSize=new Size(856,540);
            StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
            AutoScaleMode=AutoScaleMode.Dpi;
            string saved=Path.Combine(Installer.Home,"versions.json");
            if(File.Exists(saved))try{var vs=GameVersion.Filter(Catalog.Read(saved));if(vs.Length>0){GameVersion.All=vs;v=vs[0];}}catch{}
            if(File.Exists(prefs)){
                string[] a=File.ReadAllLines(prefs);int n;
                if(a.Length>=6){Social.Discord=a[4].Contains("D");Social.Cosmetics=a[4].Contains("C");Social.Emotes=a[4].Contains("E");Social.KeepIris=a[5]=="keep";}
                if(a.Length>=4){v=GameVersion.All.FirstOrDefault(x=>x.Mc==a[0])??v;
                    if(Int32.TryParse(a[1],out n)&&n>=0&&n<3)profile=n;
                    if(Int32.TryParse(a[2],out n)&&new[]{1536,2048,2560,3072}.Contains(n))ram=n;
                    shader="keep";Social.KeepIris=true;}
            }
            LabelAt(this,"JJFOOX",24,22,125,36,15,true).ForeColor=mint;
            for(int i=0;i<5;i++){int n=i;tabs.Add(Btn(this,titles[i],144+139*i,15,135,39,false,()=>ShowPage(n)));}
            body.Bounds=new Rectangle(24,72,808,392);Controls.Add(body);
            status.Bounds=new Rectangle(24,478,808,29);status.AutoEllipsis=true;status.ForeColor=sub;status.UseMnemonic=false;Controls.Add(status);
            bar.Bounds=new Rectangle(24,509,808,5);Controls.Add(bar);
            FormClosing+=(s,e)=>{if(busy){e.Cancel=true;Notice("Espera a que termine la descarga.");}};
            ShowPage(0);
            Shown+=(s,e)=>{
                var w=new BackgroundWorker();
                w.DoWork+=(sender,args)=>{
                    using(var web=new WebClient()){
                        web.Encoding=Encoding.UTF8;
                        args.Result=web.DownloadString("https://piston-meta.mojang.com/mc/game/version_manifest_v2.json");
                    }
                };
                w.RunWorkerCompleted+=(sender,args)=>{
                    if(IsDisposed||args.Error!=null)return;
                    try{var vs=GameVersion.Filter(Catalog.Parse((string)args.Result));if(vs.Length==0)return;
                        Catalog.Save(saved,(string)args.Result);
                        if(busy)return;
                        GameVersion.All=vs;v=vs.FirstOrDefault(x=>x.Mc==v.Mc)??vs[0];if(page==0)ShowPage(0);
                    }catch(Exception ex){Notice(ex.Message);}
                };w.RunWorkerAsync();
            };
        }
        void Remember(){Catalog.Save(prefs,String.Join("\n",new[]{v.Mc,profile.ToString(),ram.ToString(),shader,Social.Key,Social.KeepIris?"keep":"reset"})+"\n");}
        void Notice(string s){status.Text=s;try{File.AppendAllText(logPath,DateTime.Now.ToString("s")+" "+s+Environment.NewLine,Catalog.Utf8);}catch(IOException){}}
        void Error(Exception e){Notice(e.Message);MessageBox.Show(e.Message+"\n\nEn Ajustes puedes abrir el registro y elegir Prism manualmente.","JJFOOX",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        void Guard(Action a){try{a();}catch(Exception e){Error(e);}}
        void Run(Func<Action<string>,object> work,Action<object> done){
            if(busy)return;busy=true;body.Enabled=false;foreach(var t in tabs)t.Enabled=false;bar.Style=ProgressBarStyle.Marquee;
            var worker=new BackgroundWorker{WorkerReportsProgress=true};
            worker.DoWork+=(s,e)=>{e.Result=work(x=>worker.ReportProgress(0,x));};
            worker.ProgressChanged+=(s,e)=>Notice(Convert.ToString(e.UserState));
            worker.RunWorkerCompleted+=(s,e)=>{
                busy=false;body.Enabled=true;foreach(var t in tabs)t.Enabled=true;bar.Style=ProgressBarStyle.Continuous;bar.Value=e.Error==null?100:0;
                if(e.Error!=null)Error(e.Error);else Guard(()=>done(e.Result));worker.Dispose();
            };worker.RunWorkerAsync();
        }
        void ShowPage(int index){
            if(busy)return;page=index;body.SuspendLayout();
            while(body.Controls.Count>0)body.Controls[0].Dispose();
            for(int i=0;i<5;i++){tabs[i].BackColor=i==page?tile:bg;tabs[i].ForeColor=i==page?mint:sub;}
            bar.Value=0;status.Text="";
            if(page==0)Home();else if(page==4)SocialPage();else if(page==3)SettingsPage();else LibraryPage(page==2);
            body.ResumeLayout();
        }
        void Home(){
            body.Controls.Add(new Vista{Bounds=new Rectangle(0,0,808,192)});
            LabelAt(body,"Versión",0,211,330,27,11,true);LabelAt(body,"Shader de Iris",340,211,450,27,11,true);
            var version=Choice(0,241,316,GameVersion.All.Select(x=>x.ToString()).ToArray(),Array.IndexOf(GameVersion.All,v));
            var keys=builtins.Concat(Extras.Local(v,true)).ToArray();
            var sh=Choice(340,241,468,names.Concat(Extras.Local(v,true)).ToArray(),Array.IndexOf(keys,shader));
            version.SelectedIndexChanged+=(s,e)=>{v=GameVersion.All[version.SelectedIndex];shader="keep";Social.KeepIris=shader=="keep";Remember();BeginInvoke(new Action(()=>ShowPage(0)));};
            sh.SelectedIndexChanged+=(s,e)=>{shader=keys[sh.SelectedIndex];Social.KeepIris=shader=="keep";Remember();status.Text=shader=="keep"?"Iris conservará la selección del juego.":shader==""?"Se desactivarán al iniciar.":"Se aplicará este shader en el próximo inicio.";};
            LabelAt(body,Profile.All[profile].Name+"   ·   "+ram+" MB   ·   Java "+v.Java,0,302,460,34,14,true);
            Btn(body,"Abrir carpeta de Iris",0,341,232,40,false,()=>{
                string dir=Installer.ShaderFolder(v);
                Directory.CreateDirectory(dir);
                Process.Start("explorer.exe","\""+dir+"\"");
                Notice("Copia aquí los ZIP sin extraer. Al jugar, abre Gráficos > Paquetes de shaders.");
            });
            LabelAt(body,"Iris + Sodium obligatorios",247,351,242,31,10,false);
            Btn(body,"JUGAR",495,300,313,77,true,()=>Launch(false));
            status.Text=Installer.HasReceipt(v)?"Se comprobarán los archivos antes de jugar.":"La primera vez se descargarán Prism si hace falta, Fabric, mods y shaders compatibles.";
        }
        void Launch(bool repair){
            if(Engine.Running()||Engine.GameRunning()){Notice("Cierra Prism y Minecraft antes de preparar la instancia.");return;}
            if(Engine.Find()==null&&MessageBox.Show("¿Descargar Prism Launcher portable oficial y usarlo para iniciar Minecraft? Se verificará el SHA-256 publicado en GitHub.","Primer inicio",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
            string privacy=Path.Combine(Installer.Home,"discord-confirmed.txt");
            if(Social.Discord&&!File.Exists(privacy)){
                if(MessageBox.Show("¿Mostrar tu actividad de Minecraft en Discord? Según la configuración del mod, puede incluir detalles de la partida. Puedes cambiarlo en Estilo y Discord.","Discord Rich Presence",MessageBoxButtons.YesNo)==DialogResult.Yes)
                    File.WriteAllText(privacy,"yes");
                else Social.Discord=false;
            }
            Remember();Notice("Preparando "+v.Mc+"…");
            Run(log=>{var exe=Engine.Ensure(log);Installer.Prepare(v,Profile.All[profile],ram,shader=="keep"?"":shader,repair,log);return exe;},o=>{
                var report=Catalog.Read(Path.Combine(Installer.Instance(v),"jjfoox-v3.json"));
                var omitted=Catalog.Arr(Catalog.Val(report,"omitted")).Select(x=>Convert.ToString(x).Split(':')[0]).ToArray();
                string marker=Path.Combine(Installer.Instance(v),"seen.txt");
                string sig=Social.Key+String.Join(",",omitted);
                if(omitted.Length>0&&(!File.Exists(marker)||File.ReadAllText(marker)!=sig)){
                    if(MessageBox.Show("Sin instalar para "+v.Mc+" por disponibilidad, conexión o conflicto:\n"+String.Join(", ",omitted)+"\n\n¿Jugar con los demás componentes?","JJFOOX",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
                    File.WriteAllText(marker,sig);
                }
                Engine.Start((string)o,v.InstanceId);Close();
            });
        }
        void LibraryPage(bool isShader){
            LabelAt(body,(isShader?"Shaders para Iris":"Paquetes de texturas")+"   /   "+v.Mc,0,0,800,40,18,true);
            var query=new TextBox{Bounds=new Rectangle(0,53,622,32),Font=new Font("Segoe UI",13),BackColor=tile,ForeColor=Color.White,BorderStyle=BorderStyle.FixedSingle};body.Controls.Add(query);
            var results=new ListBox{Bounds=new Rectangle(0,104,459,278),BackColor=tile,ForeColor=Color.White,BorderStyle=BorderStyle.None,IntegralHeight=false,HorizontalScrollbar=true,Font=new Font("Segoe UI",11)};body.Controls.Add(results);
            var title=LabelAt(body,"Modrinth",482,104,326,54,14,true);
            var desc=LabelAt(body,"Busca por nombre o deja el campo vacío para ver los más descargados.",482,162,325,121,10,false);
            var download=Btn(body,isShader?"Descargar para Iris":"Descargar textura",482,304,326,48,true,()=>{
                Hit hit=results.SelectedItem as Hit;if(hit==null)return;
                Run(log=>Extras.Fetch(v,isShader,hit,log),o=>{
                    if(isShader){shader="keep";Social.KeepIris=true;Remember();}
                    Notice(isShader?"Descargado. Elígelo en Gráficos > Paquetes de shaders al jugar.":"Descarga lista. Al jugar, actívala en Opciones > Paquetes de recursos.");
                });
            });download.Enabled=false;
            results.SelectedIndexChanged+=(s,e)=>{var hit=results.SelectedItem as Hit;download.Enabled=hit!=null;if(hit!=null){title.Text=hit.Title;desc.Text=hit.Details;}};
            Action search=()=>{string q=query.Text.Trim();Notice("Buscando en Modrinth…");
                Run(log=>Extras.Find(v,isShader,q),o=>{var hits=(Hit[])o;results.Items.Clear();results.Items.AddRange(hits);if(hits.Length>0)results.SelectedIndex=0;else{title.Text="Sin resultados";desc.Text="Prueba otra búsqueda.";download.Enabled=false;}
                    Notice(hits.Length+" resultados para "+v.Mc+"   ·   "+Extras.Local(v,isShader).Length+" descargas en tu biblioteca.");});};
            Btn(body,"Buscar",642,48,166,39,false,search);
            query.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Guard(search);}};
            Btn(body,isShader?"Abrir carpeta de Iris":"Abrir descargas",482,358,326,32,false,()=>{string d=isShader?Installer.ShaderFolder(v):Path.Combine(Extras.Base(v),Extras.Folder(false));Directory.CreateDirectory(d);Process.Start("explorer.exe","\""+d+"\"");});
            search();
        }
        void SocialPage(){
            LabelAt(body,"Estilo y Discord    /    "+v.Mc,0,0,798,45,18,true);
            string[] features={"Mostrar actividad en Discord","Cosméticos y capas","Emotes"};
            string[] hints={"Phase’s Rich Presence · Abre Discord en tu PC y permite compartir tu actividad.",
                "Cosmetica, Wavey Capes y 3D Skin Layers · Se configuran dentro del juego.",
                "Emotecraft · Pulsa B en el juego. Si falta una versión estable, se admite una beta."};
            bool[] flags={Social.Discord,Social.Cosmetics,Social.Emotes};
            for(int i=0;i<3;i++){
                int ix=i;
                var c=new CheckBox{Text=features[i],Checked=flags[i],Bounds=new Rectangle(0,55+79*i,790,30),ForeColor=mint,Font=new Font("Segoe UI",12,FontStyle.Bold)};
                body.Controls.Add(c);LabelAt(body,hints[i],22,88+79*i,780,40,10,false);
                c.CheckedChanged+=(sender,args)=>{if(ix==0)Social.Discord=c.Checked;else if(ix==1)Social.Cosmetics=c.Checked;else Social.Emotes=c.Checked;Remember();Notice("Cambios guardados. Se aplican al volver a jugar.");};
            }
            Btn(body,"Comprobar compatibilidad",0,309,316,54,true,()=>{
                Run(log=>{
                    var missing=new List<string>();var found=new List<string>();
                    foreach(var m in Catalog.Specs(v)){
                        log("Consultando "+m.Name+"…");
                        try{var release=Catalog.Latest(m.Slug,v.Mc,"fabric");found.Add(m.Name+(Catalog.S(release,"version_type")=="beta"?" (beta)":""));}catch(Exception e){missing.Add(m.Name+" · "+e.Message);}
                    }
                    return "Con versión publicada para "+v.Mc+"\n"+String.Join(", ",found)+"\n\nSin confirmar\n"+(missing.Count==0?"Ninguno":String.Join("\n",missing));
                },o=>{Notice("Consulta completa. La instalación comprueba dependencias.");MessageBox.Show((string)o,"Compatibilidad en Modrinth");});
            });
            Btn(body,"Ver mods instalados",328,309,265,54,false,()=>{
                if(!Installer.HasReceipt(v)){Notice("Juega por primera vez para crear la instancia.");return;}
                Process.Start("explorer.exe","\""+Path.Combine(Installer.Game(v),"mods")+"\"");
            });
            Btn(body,"Carpeta de emotes",605,309,203,54,false,()=>{
                if(!Installer.HasReceipt(v)){Notice("Juega por primera vez para crear la instancia.");return;}
                string folder=Path.Combine(Installer.Game(v),"emotes");Directory.CreateDirectory(folder);
                Process.Start("explorer.exe","\""+folder+"\"");
            });
            LabelAt(body,"C: zoom   •   Alt izquierdo: vista 360°   •   B: emotes",0,369,808,23,11,true);
            status.Text="Los extras se instalan según la versión. Respeta las reglas del servidor.";
        }
        void SettingsPage(){
            LabelAt(body,"Ajustes de juego",0,0,755,42,19,true);
            LabelAt(body,"Gráficos",0,64,350,27,11,true);LabelAt(body,"RAM máxima (MB)",416,64,370,27,11,true);
            var pr=Choice(0,99,384,Profile.All.Select(x=>x.Name).ToArray(),profile);
            var vals=new[]{"1536","2048","2560","3072"};var mem=Choice(416,99,392,vals,Array.IndexOf(vals,ram.ToString()));
            pr.SelectedIndexChanged+=(s,e)=>{profile=pr.SelectedIndex;Remember();};mem.SelectedIndexChanged+=(s,e)=>{ram=Int32.Parse(mem.Text);Remember();};
            LabelAt(body,"Instalación y cuenta",0,165,752,35,14,true);
            Btn(body,"Abrir Prism",0,217,256,46,false,()=>Run(log=>Engine.Ensure(log),o=>Engine.Start((string)o,"")));
            Btn(body,"Elegir Prism.exe",275,217,256,46,false,()=>{using(var d=new OpenFileDialog{Filter="Prism Launcher|prismlauncher.exe"})if(d.ShowDialog()==DialogResult.OK){Engine.Save(d.FileName);Notice("Prism seleccionado.");}});
            Btn(body,"Sitio oficial de Prism",550,217,258,46,false,()=>Process.Start("https://prismlauncher.org/download/windows/"));
            Btn(body,"Ver registro",0,279,256,46,false,()=>{Notice("Registro de JJFOOX 3");Process.Start("notepad.exe","\""+logPath+"\"");});
            Btn(body,"Archivos del cliente",275,279,256,46,false,()=>Process.Start("explorer.exe","\""+Installer.Home+"\""));
            Btn(body,"Reparar y jugar",550,279,258,46,false,()=>Launch(true));
            LabelAt(body,"La reparación guarda una copia de los mods y shaders anteriores. Conserva tus mundos.",0,348,800,40,10,false);
            status.Text="La cuenta de Microsoft y Java se configuran en Prism.";
        }
    }
}
