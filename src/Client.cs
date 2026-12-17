// UltraFPS Client 2.0 - Original WinForms frontend, Prism Launcher backend.
// Builds with the Windows .NET Framework C# compiler. No PowerShell.
using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Threading;

namespace UltraFPSClient {
    static class Program {
        [STAThread]
        static void Main(string[] args) {
            // Headless variant for CI; never opens a modal dialog.
            if(args.Length>0 && args[0]=="--self-test-ci") {
                string report=Path.Combine(Environment.CurrentDirectory,"build-self-test.txt");
                try {
                    PackBuilder.SelfTest();
                    File.WriteAllText(report,"PASS: ZIP, JSON, preset and file metadata checks.",PackBuilder.Utf8);
                    Environment.ExitCode=0;
                } catch(Exception e) {
                    File.WriteAllText(report,"FAIL: "+e.ToString(),PackBuilder.Utf8);
                    Environment.ExitCode=1;
                }
                return;
            }
            if(args.Length>0 && args[0]=="--self-test") {
                try { PackBuilder.SelfTest(); MessageBox.Show("Pruebas locales: OK\nCompilacion, ZIP, JSON y presets verificados.","UltraFPS"); }
                catch(Exception e){MessageBox.Show(e.ToString(),"Error de prueba");Environment.ExitCode=1;}
                return;
            }
            try {
                // TLS 1.2 for .NET Framework.
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new Launcher());
            } catch(Exception ex) { MessageBox.Show(ex.ToString(),"UltraFPS: error",MessageBoxButtons.OK,MessageBoxIcon.Error); }
        }
    }
    sealed class Preset {
        public string Name; public int Width,Height,Distance,Simulation,Fps,Particles,Mip;
        public string Entities;
        public Preset(string name,int w,int h,int d,int sim,int fps,int p,int mip,string entities){
            Name=name;Width=w;Height=h;Distance=d;Simulation=sim;Fps=fps;Particles=p;Mip=mip;Entities=entities;
        }
        public static Preset[] All = {
            new Preset("TURBO FPS",960,540,4,5,260,2,0,"0.5"),
            new Preset("EQUILIBRADO",1280,720,8,5,120,1,2,"0.75"),
            new Preset("IRIS LISTO",960,540,6,5,60,2,1,"0.5")
        };
        public Dictionary<string,string> Graphics() {
            return new Dictionary<string,string>{
                {"renderDistance",Distance.ToString()}, {"simulationDistance",Simulation.ToString()},
                {"maxFps",Fps.ToString()}, {"enableVsync","false"}, {"graphicsMode","0"},
                {"renderClouds","false"}, {"particles",Particles.ToString()}, {"entityShadows","false"},
                {"entityDistanceScaling",Entities}, {"biomeBlendRadius","0"}, {"mipmapLevels",Mip.ToString()},
                {"fullscreen","false"}, {"ao","false"}
            };
        }
        public Dictionary<string,string> Instance(int ram){
            return new Dictionary<string,string>{
                {"OverrideMemory","true"},{"MinMemAlloc","512"},{"MaxMemAlloc",ram.ToString()},
                {"OverrideWindow","true"},{"LaunchMaximized","false"},{"MinecraftWinWidth",Width.ToString()},
                {"MinecraftWinHeight",Height.ToString()},
                {"OverrideMiscellaneous","true"},{"CloseAfterLaunch","true"},{"QuitAfterGameStop","true"}
            };
        }
    }
    sealed class ModSpec {
        public string Name,Slug,Pin;public bool Required;
        public ModSpec(string name,string slug,string pin,bool required){Name=name;Slug=slug;Pin=pin;Required=required;}
    }
    static class PackBuilder {
        public const string MC="1.20.1", Brand="UltraFPS Client", Version="2.0";
        const string Api="https://api.modrinth.com/v2", Meta="https://meta.fabricmc.net/v2";
        public static readonly UTF8Encoding Utf8=new UTF8Encoding(false);
        public static readonly ModSpec[] Mods={
            new ModSpec("Sodium","sodium","ygf8cVZg",true),
            new ModSpec("Iris Shaders","iris","1CMVXDHo",true),
            new ModSpec("Fabric API","fabric-api",null,true),
            new ModSpec("Sodium Extra","sodium-extra","mDbF0LZT",true),
            new ModSpec("Lithium","lithium","iEcXOkz4",true),
            new ModSpec("FerriteCore","ferrite-core",null,true),
            new ModSpec("ModernFix","modernfix","rPmgLeZC",false),
            new ModSpec("ImmediatelyFast","immediatelyfast",null,false),
            new ModSpec("Entity Culling","entityculling",null,false),
            new ModSpec("Indium","indium","gofbpynL",false),
            new ModSpec("More Culling","moreculling",null,false),
            new ModSpec("Enhanced Block Entities","ebe",null,false),
            new ModSpec("BadOptimizations","badoptimizations",null,false),
            new ModSpec("Krypton","krypton",null,false),
            new ModSpec("Dynamic FPS","dynamic-fps",null,false),
            new ModSpec("FastQuit","fastquit",null,false),
            new ModSpec("Reese's Sodium Options","reeses-sodium-options","Rc9pkPug",false),
            new ModSpec("Mod Menu","modmenu",null,false)
        };
        static readonly JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=32*1024*1024,RecursionLimit=128};
        public static Dictionary<string,object> Obj(object o){return (Dictionary<string,object>)o;}
        static object Val(Dictionary<string,object> d,string k){object v;return d.TryGetValue(k,out v)?v:null;}
        static string S(Dictionary<string,object> d,string k){return Convert.ToString(Val(d,k));}
        static object[] Arr(object value){return value as object[] ?? new object[0];}
        static bool Has(object value,string expected){return Arr(value).Any(x=>Convert.ToString(x)==expected);}
        static void Id(string value){if(!Regex.IsMatch(value??"","^[A-Za-z0-9_.-]+$"))throw new InvalidDataException("ID de proyecto no valido.");}
        public static string Serialize(object o){return Json.Serialize(o);}
        public static Dictionary<string,object> ReadObject(string path){return Obj(Json.DeserializeObject(File.ReadAllText(path)));}
        sealed class TimedClient:WebClient{
            protected override WebRequest GetWebRequest(Uri uri){WebRequest r=base.GetWebRequest(uri);r.Timeout=45000;HttpWebRequest h=r as HttpWebRequest;if(h!=null)h.ReadWriteTimeout=45000;return r;}
        }
        static object Get(string url){
            using(TimedClient client=new TimedClient()){
                client.Encoding=Encoding.UTF8;
                client.Headers[HttpRequestHeader.UserAgent]="UltraFPS-Client/2.0 (personal modpack builder)";
                return Json.DeserializeObject(client.DownloadString(url));
            }
        }
        sealed class Resolver{
            public Dictionary<string,Dictionary<string,object>> Chosen=new Dictionary<string,Dictionary<string,object>>(StringComparer.Ordinal);
            public Dictionary<string,string> Alias=new Dictionary<string,string>(StringComparer.Ordinal);
            public List<string> Omitted=new List<string>();
            public Dictionary<string,object> VersionFor(string project,string pin){
                if(!String.IsNullOrEmpty(pin)){
                    Id(pin);
                    Dictionary<string,object> v=Obj(Get(Api+"/version/"+pin));
                    if(!String.IsNullOrEmpty(project)){
                        Id(project);string expected;
                        if(!Alias.TryGetValue(project,out expected)){
                            expected=S(Obj(Get(Api+"/project/"+project)),"id");Alias[project]=expected;
                        }
                        if(expected!=S(v,"project_id"))throw new InvalidDataException("Una version no coincide con "+project);
                    }
                    return v;
                }
                Id(project);
                string url=Api+"/project/"+project+"/version?loaders="+Uri.EscapeDataString("[\"fabric\"]")+"&game_versions="+Uri.EscapeDataString("[\""+MC+"\"]");
                Dictionary<string,object> selected=Arr(Get(url)).Select(Obj).Where(v=>S(v,"version_type")=="release").OrderByDescending(v=>S(v,"date_published")).FirstOrDefault();
                if(selected==null)throw new InvalidDataException("No hay release Fabric "+MC+" para "+project);
                return selected;
            }
            public void Resolve(string project,string pin){
                string id=project;
                if(!String.IsNullOrEmpty(project) && Alias.ContainsKey(project))id=Alias[project];
                if(!String.IsNullOrEmpty(id) && Chosen.ContainsKey(id)){
                    if(!String.IsNullOrEmpty(pin) && S(Chosen[id],"id")!=pin)throw new InvalidDataException("Conflicto exacto de dependencia: "+project);
                    return;
                }
                Dictionary<string,object> v=VersionFor(project,pin);
                if(!Has(Val(v,"game_versions"),MC)||!Has(Val(v,"loaders"),"fabric"))throw new InvalidDataException("Version no compatible: "+S(v,"name"));
                id=S(v,"project_id");Id(id);
                if(!String.IsNullOrEmpty(project))Alias[project]=id;
                if(Chosen.ContainsKey(id)){
                    if(!String.IsNullOrEmpty(pin) && S(Chosen[id],"id")!=pin)throw new InvalidDataException("Versiones en conflicto: "+S(v,"name"));
                    return;
                }
                Chosen[id]=v;
                foreach(object dependency in Arr(Val(v,"dependencies"))){
                    Dictionary<string,object> d=Obj(dependency);
                    if(S(d,"dependency_type")!="required")continue;
                    string p=S(d,"project_id"), dep=S(d,"version_id");
                    if(String.IsNullOrEmpty(p)&&String.IsNullOrEmpty(dep))throw new InvalidDataException("Dependencia externa que no puedo resolver: "+S(d,"file_name"));
                    Resolve(p,dep);
                }
            }
            public void Check(){
                foreach(Dictionary<string,object> v in Chosen.Values)
                    foreach(object dependency in Arr(Val(v,"dependencies"))){
                        Dictionary<string,object> d=Obj(dependency);
                        if(S(d,"dependency_type")!="incompatible")continue;
                        string pin=S(d,"version_id"), p=S(d,"project_id");
                        if((pin!=""&&Chosen.Values.Any(x=>S(x,"id")==pin))||(pin==""&&p!=""&&Chosen.ContainsKey(p)))
                            throw new InvalidDataException("Conflicto declarado: "+S(v,"name"));
                    }
            }
        }
        static Dictionary<string,object> FileEntry(Dictionary<string,object> version){
            var files=Arr(Val(version,"files")).Select(Obj).Where(x=>S(x,"filename").EndsWith(".jar",StringComparison.OrdinalIgnoreCase)).ToList();
            var f=files.FirstOrDefault(x=>Convert.ToBoolean(Val(x,"primary")??false))??files.FirstOrDefault(x=>!Regex.IsMatch(S(x,"filename"),"(sources|javadoc|dev)\\.jar$",RegexOptions.IgnoreCase));
            if(f==null)throw new InvalidDataException("Mod sin JAR: "+S(version,"name"));
            string name=S(f,"filename"), url=S(f,"url");
            Uri uri=new Uri(url);
            if(name!=Path.GetFileName(name)||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||uri.Scheme!="https"||uri.Host!="cdn.modrinth.com")
                throw new InvalidDataException("Archivo u origen no valido: "+name);
            Dictionary<string,object> hashes=Obj(Val(f,"hashes"));
            string sha1=S(hashes,"sha1"),sha512=S(hashes,"sha512");
            if(!Regex.IsMatch(sha1,"^[a-fA-F0-9]{40}$")||!Regex.IsMatch(sha512,"^[a-fA-F0-9]{128}$"))throw new InvalidDataException("Hash ausente: "+name);
            long size=Convert.ToInt64(Val(f,"size"));
            if(size<=0)throw new InvalidDataException("Tamano invalido: "+name);
            return new Dictionary<string,object>{
                {"path","mods/"+name},{"hashes",new Dictionary<string,string>{{"sha1",sha1},{"sha512",sha512}}},
                {"env",new Dictionary<string,string>{{"client","required"},{"server","unsupported"}}},
                {"downloads",new[]{url}},{"fileSize",size}
            };
        }
        static string Loader(){
            foreach(object entry in Arr(Get(Meta+"/versions/loader/"+MC))){
                var l=Obj(Val(Obj(entry),"loader"));
                if(Convert.ToBoolean(Val(l,"stable")??false)){string s=S(l,"version");Id(s);return s;}
            }
            throw new InvalidDataException("No se encontro Fabric Loader estable.");
        }
        static void Entry(ZipArchive zip,string path,string text){
            using(Stream st=zip.CreateEntry(path,CompressionLevel.Optimal).Open())
            using(StreamWriter writer=new StreamWriter(st,Utf8))writer.Write(text);
        }
        static object MakeIndex(List<Dictionary<string,object>> files,string loader){
            return new Dictionary<string,object>{
                {"formatVersion",1},{"game","minecraft"},{"versionId",Version},{"name",Brand+" "+MC},
                {"summary","Cliente de rendimiento UltraFPS para Fabric, sin shaders activos por defecto."},
                {"files",files},{"dependencies",new Dictionary<string,string>{{"minecraft",MC},{"fabric-loader",loader}}}
            };
        }
        static string MakeOptions(Preset preset){return "version:3465\nlang:es_mx\n"+String.Join("\n",preset.Graphics().Select(x=>x.Key+":"+x.Value))+"\n";}
        static void WritePack(string path,List<Dictionary<string,object>> files,string loader,Preset preset,string[] omitted){
            string tmp=path+".tmp";
            try{
                using(FileStream fs=new FileStream(tmp,FileMode.Create,FileAccess.ReadWrite,FileShare.None))
                using(ZipArchive zip=new ZipArchive(fs,ZipArchiveMode.Create)){
                    Entry(zip,"modrinth.index.json",Serialize(MakeIndex(files,loader)));
                    Entry(zip,"overrides/options.txt",MakeOptions(preset));
                    Entry(zip,"overrides/config/iris.properties","enableShaders=false\n");
                    Entry(zip,"overrides/ultrafps-client.json",Serialize(new { brand=Brand, minecraft=MC, version=Version, mods=files.Count, omitted=omitted, created=DateTime.UtcNow.ToString("o") }));
                    Entry(zip,"overrides/ULTRAFPS-LEEME.txt","UltraFPS Client "+Version+"\nMods originales de Modrinth. Shaders apagados. Presiona F3 para medir FPS.\n");
                }
                using(ZipArchive zip=new ZipArchive(File.OpenRead(tmp),ZipArchiveMode.Read)){
                    var e=zip.GetEntry("modrinth.index.json");if(e==null)throw new InvalidDataException("Falta manifiesto");
                    using(StreamReader r=new StreamReader(e.Open()))if(S(Obj(Json.DeserializeObject(r.ReadToEnd())),"game")!="minecraft")throw new InvalidDataException("Manifiesto invalido");
                }
                if(File.Exists(path)){string bak=path+".bak";File.Replace(tmp,path,bak);}else File.Move(tmp,path);
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        public static string Build(string path,Preset preset,Action<string> report){
            Resolver r=new Resolver();
            foreach(ModSpec mod in Mods){
                report("Resolviendo "+mod.Name+"...");
                var backup=new Dictionary<string,Dictionary<string,object>>(r.Chosen,StringComparer.Ordinal);
                try{
                    r.Resolve(mod.Slug,mod.Pin);r.Check();
                    var validated=r.Chosen.Values.Select(FileEntry).ToList();
                    if(validated.Select(x=>S(x,"path")).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=validated.Count)throw new InvalidDataException("Archivos JAR duplicados.");
                    report("  OK: "+mod.Name);
                }
                catch(Exception e){
                    r.Chosen=backup;
                    if(mod.Required)throw new InvalidOperationException("No se pudo preparar "+mod.Name+": "+e.Message,e);
                    r.Omitted.Add(mod.Name+": "+e.Message);report("  Opcional omitido: "+mod.Name+" ("+e.Message+")");
                }
            }
            report("Validando hashes y archivos...");
            var files=r.Chosen.Values.Select(FileEntry).ToList();
            if(files.Select(x=>S(x,"path")).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=files.Count)throw new InvalidDataException("Archivos JAR duplicados.");
            string loader=Loader();report("Fabric Loader "+loader+"; "+files.Count+" archivos.");
            WritePack(path,files,loader,preset,r.Omitted.ToArray());report("Pack completo: "+path);
            return files.Count+" archivos; "+r.Omitted.Count+" opcionales omitidos.";
        }
        public static void Merge(string path,Dictionary<string,string> settings,char separator){
            List<string> lines=File.Exists(path)?File.ReadAllLines(path).ToList():new List<string>();
            if(File.Exists(path))File.Copy(path,path+".ultrafps.bak",true);
            var found=new HashSet<string>(StringComparer.Ordinal);
            for(int i=0;i<lines.Count;i++){
                int p=lines[i].IndexOf(separator);if(p<=0)continue;
                string key=lines[i].Substring(0,p);
                if(settings.ContainsKey(key)){
                    lines[i]=key+separator+settings[key];found.Add(key);
                }
            }
            foreach(var kv in settings)if(!found.Contains(kv.Key))lines.Add(kv.Key+separator+kv.Value);
            string temp=path+".ultrafps.tmp";File.WriteAllLines(temp,lines,Utf8);
            if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
        }
        public static void SelfTest(){
            string dir=Path.Combine(Path.GetTempPath(),"UltraFPSTest-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
            try{
                string cfg=Path.Combine(dir,"options.txt");File.WriteAllText(cfg,"lang:es_mx\nrenderDistance:12\n");
                Merge(cfg,Preset.All[0].Graphics(),':');
                string text=File.ReadAllText(cfg);if(!text.Contains("lang:es_mx")||!text.Contains("renderDistance:4")||text.Contains("renderDistance:12"))throw new Exception("Merge incorrecto");
                string pack=Path.Combine(dir,"test.mrpack");
                // Synthetic metadata only; no network or real mod downloads in CI.
                var fakeVersion = Obj(Json.DeserializeObject(
                    "{\"name\":\"fixture\",\"files\":[{\"filename\":\"fixture.jar\",\"primary\":true,"+
                    "\"url\":\"https://cdn.modrinth.com/data/example/versions/example/fixture.jar\",\"size\":123,"+
                    "\"hashes\":{\"sha1\":\""+new string('a',40)+"\",\"sha512\":\""+new string('b',128)+"\"}}]}"));
                var files = new List<Dictionary<string,object>> { FileEntry(fakeVersion) };
                if(S(files[0],"path")!="mods/fixture.jar")throw new Exception("Ruta de archivo incorrecta");
                WritePack(pack,files,"0.16.14",Preset.All[0],new string[0]);
                using(ZipArchive z=new ZipArchive(File.OpenRead(pack),ZipArchiveMode.Read)){
                    if(z.GetEntry("overrides/ultrafps-client.json")==null||z.GetEntry("overrides/config/iris.properties")==null)throw new Exception("Pack incompleto");
                }
            }finally{Directory.Delete(dir,true);}
        }
    }

    sealed class Launcher:Form{
        readonly Color Bg=Color.FromArgb(15,20,26), Card=Color.FromArgb(24,32,41), Green=Color.FromArgb(92,242,173), TextColor=Color.FromArgb(235,244,248), Muted=Color.FromArgb(160,176,189);
        readonly string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"UltraFPSClient");
        string Root{get{return Path.Combine(home,"prism");}}
        string Pack{get{return Path.Combine(home,"UltraFPS-Client-1.20.1.mrpack");}}
        string LogPath{get{return Path.Combine(home,"client.log");}}
        string EngineConfig{get{return Path.Combine(home,"engine.txt");}}
        string engine;
        ComboBox mode,ram;
        Label info,engineLabel,clientLabel,presetInfo;
        Button build,import,play,settings,choose,download,folder;
        CheckBox apply;
        ProgressBar progress;
        BackgroundWorker worker;
        System.Windows.Forms.Timer timer;
        bool busy;
        [StructLayout(LayoutKind.Sequential)] struct MemoryStatus {
            public uint length,memoryLoad;public ulong totalPhys,availPhys,totalPageFile,availPageFile,totalVirtual,availVirtual,availExtendedVirtual;
        }
        [DllImport("kernel32.dll",SetLastError=true)] static extern bool GlobalMemoryStatusEx(ref MemoryStatus stat);
        static int TotalRam(){
            MemoryStatus m=new MemoryStatus();m.length=(uint)Marshal.SizeOf(typeof(MemoryStatus));return GlobalMemoryStatusEx(ref m)?(int)(m.totalPhys/1048576):0;
        }
        Label L(Control parent,string text,int x,int y,int w,int h,int size,Color c,bool bold){
            Label l=new Label{Text=text,Bounds=new Rectangle(x,y,w,h),ForeColor=c,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular)};
            parent.Controls.Add(l);return l;
        }
        Panel P(int x,int y,int w,int h){Panel p=new Panel{Bounds=new Rectangle(x,y,w,h),BackColor=Card};Controls.Add(p);return p;}
        Button B(Control p,string text,int x,int y,int w,int h,bool primary){
            Button b=new Button{Text=text,Bounds=new Rectangle(x,y,w,h),FlatStyle=FlatStyle.Flat,BackColor=primary?Green:Card,ForeColor=primary?Color.FromArgb(8,34,20):TextColor,Font=new Font("Segoe UI",10,FontStyle.Bold)};
            b.FlatAppearance.BorderColor=Color.FromArgb(60,78,88);b.FlatAppearance.BorderSize=primary?0:1;p.Controls.Add(b);return b;
        }
        ComboBox C(Control p,int x,int y,int w){
            ComboBox c=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(x,y,w,30),Font=new Font("Segoe UI",11)};p.Controls.Add(c);return c;
        }
        public Launcher(){
            Directory.CreateDirectory(home);Directory.CreateDirectory(Root);
            Text="UltraFPS Client 2.0";ClientSize=new Size(900,615);StartPosition=FormStartPosition.CenterScreen;
            BackColor=Bg;ForeColor=TextColor;Font=new Font("Segoe UI",10);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;AutoScaleMode=AutoScaleMode.Dpi;
            L(this,"UltraFPS Client",24,15,490,45,29,Green,true);
            L(this,"MINECRAFT 1.20.1   /   FABRIC   /   JAVA 17",26,63,540,23,10,Muted,false);
            int total=TotalRam();
            L(this,total>0?String.Format("{0:0.0} GB RAM detectados",total/1024.0):"RAM no detectada",605,25,270,30,12,TextColor,true);
            L(this,"Instancia aislada · motor Prism",605,55,270,26,10,Muted,false);
            Panel left=P(24,100,394,312);
            L(left,"Configuracion",18,13,350,32,17,TextColor,true);
            L(left,"Perfil grafico",19,57,350,24,10,Muted,false);
            mode=C(left,19,83,356);foreach(Preset p in Preset.All)mode.Items.Add(p.Name);
            presetInfo=L(left,"",19,117,356,42,10,Green,false);
            L(left,"Memoria de Minecraft (MB)",19,164,350,24,10,Muted,false);
            ram=C(left,19,191,356);
            int[] choices=total>=6800?new[]{1536,2048,2560,3072}:new[]{1024,1536,1792,2048};
            foreach(int n in choices)ram.Items.Add(n.ToString());
            ram.SelectedIndex=1;
            apply=new CheckBox{Text="Aplicar el preset al jugar",Checked=true,ForeColor=TextColor,BackColor=Card,Bounds=new Rectangle(19,232,350,28)};left.Controls.Add(apply);
            L(left,"Iris incluido; shaders desactivados de inicio.",19,270,356,31,10,Muted,false);
            mode.SelectedIndexChanged+=(s,e)=>UpdatePreset();mode.SelectedIndex=0;
            Panel right=P(434,100,442,312);
            L(right,"Mods de rendimiento",18,13,406,32,17,TextColor,true);
            L(right,"Versiones Fabric y dependencias de Modrinth",19,47,408,24,10,Muted,false);
            ListBox list=new ListBox{Bounds=new Rectangle(19,77,404,221),BackColor=Card,ForeColor=TextColor,BorderStyle=BorderStyle.None,IntegralHeight=false};right.Controls.Add(list);
            foreach(ModSpec m in PackBuilder.Mods)list.Items.Add(m.Name+(m.Required?"":"  ·  opcional"));
            engineLabel=L(this,"",25,422,850,24,10,Muted,false);
            clientLabel=L(this,"",25,446,850,24,11,Green,true);
            progress=new ProgressBar{Bounds=new Rectangle(25,474,851,8),Style=ProgressBarStyle.Continuous};Controls.Add(progress);
            download=B(this,"1  MOTOR PRISM",24,493,181,46,false);
            build=B(this,"2  CREAR MODPACK",215,493,208,46,true);
            import=B(this,"3  IMPORTAR",433,493,187,46,false);
            play=B(this,"4  JUGAR",630,493,246,46,true);
            choose=B(this,"Elegir Prism.exe",24,550,159,33,false);
            settings=B(this,"Abrir motor",192,550,145,33,false);
            folder=B(this,"Carpeta del cliente",346,550,171,33,false);
            Button logs=B(this,"Ver registro",526,550,135,33,false);
            Button refresh=B(this,"Actualizar",670,550,206,33,false);
            info=L(this,"Cuenta y licencia se gestionan en Prism Launcher.",25,590,850,21,9,Muted,false);
            download.Click+=(s,e)=>Safe(()=>Process.Start("https://prismlauncher.org/download/windows/"));
            choose.Click+=(s,e)=>Safe(ChooseEngine);
            build.Click+=(s,e)=>Safe(StartBuild);
            import.Click+=(s,e)=>Safe(Import);
            play.Click+=(s,e)=>Safe(Play);
            settings.Click+=(s,e)=>Safe(()=>StartPrism(""));
            folder.Click+=(s,e)=>Safe(()=>Process.Start("explorer.exe",Quote(home)));
            logs.Click+=(s,e)=>Safe(()=>{if(!File.Exists(LogPath))File.WriteAllText(LogPath,"UltraFPS Client 2.0\r\n",PackBuilder.Utf8);Process.Start("notepad.exe",Quote(LogPath));});
            refresh.Click+=(s,e)=>Safe(UpdateState);
            engine=FindEngine();
            timer=new System.Windows.Forms.Timer{Interval=1500};timer.Tick+=(s,e)=>{if(!busy){try{UpdateState();}catch{}}};timer.Start();
            FormClosing+=(s,e)=>{if(busy){e.Cancel=true;MessageBox.Show("Espera a que termine la preparacion del pack.","UltraFPS");}};
            UpdateState();
        }
        void Safe(Action action){try{action();}catch(Exception e){Report("ERROR: "+e.ToString());MessageBox.Show(e.Message,"UltraFPS",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
        void Report(string text){
            try{File.AppendAllText(LogPath,"["+DateTime.Now.ToString("HH:mm:ss")+"] "+text+Environment.NewLine,PackBuilder.Utf8);}catch{}
            if(!IsDisposed && info!=null)info.Text=text.Length>126?text.Substring(0,123)+"...":text;
        }
        void UpdatePreset(){if(mode.SelectedIndex<0)return;Preset p=Preset.All[mode.SelectedIndex];presetInfo.Text=p.Distance+" chunks  |  "+p.Width+" x "+p.Height+"  |  shaders OFF";}
        static string Quote(string s){return "\""+s.Replace("\"","\\\"")+"\"";}
        string FindEngine(){
            if(File.Exists(EngineConfig)){
                string saved=File.ReadAllText(EngineConfig).Trim();if(File.Exists(saved))return saved;
            }
            var roots=new[]{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"PrismLauncher"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"PrismLauncher"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","PrismLauncher"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PrismLauncher"),Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PrismLauncher")};
            foreach(string dir in roots){string path=Path.Combine(dir,"prismlauncher.exe");if(File.Exists(path))return path;}
            return null;
        }
        void ChooseEngine(){
            using(OpenFileDialog d=new OpenFileDialog{Title="Selecciona prismlauncher.exe oficial",Filter="Prism Launcher (prismlauncher.exe)|prismlauncher.exe|Programas (*.exe)|*.exe",CheckFileExists=true}){
                if(d.ShowDialog()!=DialogResult.OK)return;
                if(!String.Equals(Path.GetFileName(d.FileName),"prismlauncher.exe",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Selecciona el ejecutable oficial prismlauncher.exe.");
                engine=d.FileName;File.WriteAllText(EngineConfig,engine,PackBuilder.Utf8);UpdateState();
            }
        }
        string Instance(){
            string dir=Path.Combine(Root,"instances");if(!Directory.Exists(dir))return null;
            var candidates=new List<KeyValuePair<string,DateTime>>();
            foreach(string child in Directory.GetDirectories(dir)){
                try{
                    string gd=GameDir(child);string marker=Path.Combine(gd,"ultrafps-client.json");
                    if(!File.Exists(marker)||!File.Exists(Path.Combine(child,"mmc-pack.json"))||!File.Exists(Path.Combine(child,"instance.cfg")))continue;
                    var json=PackBuilder.ReadObject(marker);
                    if(Convert.ToString(json["brand"])==PackBuilder.Brand&&Convert.ToString(json["minecraft"])==PackBuilder.MC)
                        candidates.Add(new KeyValuePair<string,DateTime>(child,File.GetLastWriteTimeUtc(marker)));
                }catch{}
            }
            return candidates.OrderByDescending(x=>x.Value).Select(x=>x.Key).FirstOrDefault();
        }
        static string GameDir(string instance){
            string mc=Path.Combine(instance,".minecraft");string other=Path.Combine(instance,"minecraft");
            if(File.Exists(Path.Combine(other,"ultrafps-client.json")))return other;
            if(File.Exists(Path.Combine(mc,"ultrafps-client.json")))return mc;
            return Directory.Exists(other)?other:mc;
        }
        void UpdateState(){
            if(engine==null||!File.Exists(engine))engine=FindEngine();
            bool hasEngine=engine!=null&&File.Exists(engine), hasPack=File.Exists(Pack);string inst=Instance();
            engineLabel.Text=hasEngine?"Motor: Prism Launcher detectado":"Motor: instala Prism Launcher oficial o selecciona su EXE.";
            clientLabel.Text=inst!=null?"CLIENTE LISTO · "+Path.GetFileName(inst):hasPack?"MODPACK LISTO · pulsa IMPORTAR":"CLIENTE SIN INSTALAR · crea el modpack";
            build.Enabled=!busy;import.Enabled=!busy&&hasEngine&&hasPack;play.Enabled=!busy&&hasEngine&&inst!=null;
            mode.Enabled=!busy;ram.Enabled=!busy;choose.Enabled=!busy;settings.Enabled=!busy&&hasEngine;apply.Enabled=!busy;
        }
        void StartBuild(){
            if(busy)return;
            Preset p=Preset.All[mode.SelectedIndex];busy=true;progress.Style=ProgressBarStyle.Marquee;UpdateState();
            Report("Empezando a preparar el modpack...");
            worker=new BackgroundWorker{WorkerReportsProgress=true};
            worker.DoWork+=(s,e)=>{e.Result=PackBuilder.Build(Pack,p,m=>worker.ReportProgress(0,m));};
            worker.ProgressChanged+=(s,e)=>Report(Convert.ToString(e.UserState));
            worker.RunWorkerCompleted+=(s,e)=>{
                busy=false;progress.Style=ProgressBarStyle.Continuous;progress.Value=e.Error==null?100:0;
                if(e.Error!=null){Report("ERROR: "+e.Error.ToString());MessageBox.Show(e.Error.Message+"\nPulsa Ver registro si necesitas ayuda.","No se pudo crear el pack");}
                else{Report("Pack creado: "+Convert.ToString(e.Result));MessageBox.Show("Modpack preparado. Ahora pulsa IMPORTAR. Prism descargara los archivos y verificara sus hashes.","UltraFPS");}
                UpdateState();
            };
            worker.RunWorkerAsync();
        }
        void StartPrism(string args){
            if(engine==null||!File.Exists(engine))throw new InvalidOperationException("Instala Prism Launcher oficial y selecciona su ejecutable.");
            Directory.CreateDirectory(Root);
            // Dedicated data root: does not modify existing Prism or official Minecraft instances.
            Process.Start(new ProcessStartInfo(engine,"--dir "+Quote(Root)+(String.IsNullOrEmpty(args)?"":" "+args)){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(engine)});
        }
        void Import(){
            if(!File.Exists(Pack))throw new InvalidOperationException("Primero crea el modpack.");
            if(Instance()!=null&&MessageBox.Show("Ya hay un cliente importado. Importar otro creara una instancia distinta; no se borraran los mundos. Quieres continuar?","UltraFPS",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
            Report("Abriendo importador de Prism...");
            StartPrism("--import "+Quote(Pack));
            MessageBox.Show("En Prism, confirma la importacion de UltraFPS. Completa la configuracion inicial, activa Java automatico e inicia sesion con tu cuenta Microsoft. Cuando termine, cierra Prism y vuelve a este launcher; pulsa Actualizar y luego JUGAR.","Instalar cliente");
        }
        void Play(){
            string inst=Instance();if(inst==null)throw new InvalidOperationException("Importa el cliente primero.");
            // Prevent another launcher or game from holding settings in memory.
            if(Process.GetProcessesByName("prismlauncher").Length>0)throw new InvalidOperationException("Cierra la ventana de Prism Launcher antes de jugar desde UltraFPS.");
            foreach(Process p in Process.GetProcessesByName("javaw")){try{if(p.MainWindowTitle.IndexOf("Minecraft",StringComparison.OrdinalIgnoreCase)>=0)throw new InvalidOperationException("Cierra Minecraft antes de cambiar el perfil.");}catch(System.ComponentModel.Win32Exception){}}
            Preset preset=Preset.All[mode.SelectedIndex];int memory=Int32.Parse(Convert.ToString(ram.SelectedItem));string gd=GameDir(inst);
            if(!Directory.Exists(gd))throw new InvalidOperationException("La carpeta del cliente no existe.");
            PackBuilder.Merge(Path.Combine(inst,"instance.cfg"),preset.Instance(memory),'=');
            if(apply.Checked){
                PackBuilder.Merge(Path.Combine(gd,"options.txt"),preset.Graphics(),':');
                string conf=Path.Combine(gd,"config");Directory.CreateDirectory(conf);
                PackBuilder.Merge(Path.Combine(conf,"iris.properties"),new Dictionary<string,string>{{"enableShaders","false"}},'=');
            }
            Report("Lanzando "+Path.GetFileName(inst)+" | RAM "+memory+" MB.");
            StartPrism("--launch "+Quote(Path.GetFileName(inst)));Close();
        }
    }
}
