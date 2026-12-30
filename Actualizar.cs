using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Diagnostics;

[assembly:System.Reflection.AssemblyVersion("3.3.0.0")]
partial class Vista {
 static readonly Version CurrentVersion=new Version("3.3.0");
 static bool VerifyUpdate(string tag,byte[] data,byte[] signature){
  using(var rsa=RSA.Create())
  using(var reader=new StreamReader(typeof(Vista).Assembly.GetManifestResourceStream("VistaFamilia.Actualizaciones.xml"))){
   rsa.FromXmlString(reader.ReadToEnd());
   return rsa.VerifyData(Encoding.ASCII.GetBytes(tag+"\n").Concat(data).ToArray(),signature,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
  }
 }
 static void ApplyUpdate(byte[] data){
  var names=new[]{"Guia.txt","Extension/manifest.json","Extension/panel.html","Extension/panel.js","Extension/worker.js","VistaFamilia.exe"};
  string root=Application.StartupPath;
  string stage=Path.Combine(root,"update-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(stage);
  Directory.CreateDirectory(Path.Combine(stage,"Extension"));
  using(var zip=new ZipArchive(new MemoryStream(data))){
   foreach(var name in names){
    var entry=zip.Entries.Single(x=>x.FullName.Replace('\\','/')==name);
    entry.ExtractToFile(Path.Combine(stage,name));
   }
  }
  var changed=new Stack<string>();
  try{
   foreach(var name in names){
    string dest=Path.Combine(root,name);
    Directory.CreateDirectory(Path.GetDirectoryName(dest));
    if(File.Exists(dest))File.Move(dest,Path.Combine(stage,name+".old"));
    changed.Push(name);
    File.Move(Path.Combine(stage,name),dest);
   }
  }catch{
   while(changed.Count>0){
    string name=changed.Pop(),dest=Path.Combine(root,name),backup=Path.Combine(stage,name+".old");
    if(File.Exists(dest))File.Move(dest,Path.Combine(stage,name));
    if(File.Exists(backup))File.Move(backup,dest);
   }
   throw;
  }
 }
 bool checking;
 async void CheckUpdates(bool manual){
  if(checking)return;
  checking=true;
  try{
   using(var web=new WebClient()){
    web.Headers["User-Agent"]="VistaFamilia";
    var json=await web.DownloadStringTaskAsync(new Uri("https://api.github.com/repos/mmg3/VistaFamilia/releases/latest"));
    var tag=(string)new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json)["tag_name"];
    Version v;
    if(!tag.StartsWith("v")||!Version.TryParse(tag.Substring(1),out v)||tag!="v"+v.ToString(3))throw new InvalidDataException();
    if(v<=CurrentVersion){if(manual)MessageBox.Show("Ya tienes la última versión.");return;}
    var url="https://github.com/mmg3/VistaFamilia/releases/download/"+tag+"/VistaFamilia.zip";
    var sig=await web.DownloadDataTaskAsync(new Uri(url+".sig"));
    var data=await web.DownloadDataTaskAsync(new Uri(url));
    if(!VerifyUpdate(tag,data,sig))throw new InvalidDataException();
    if(IsDisposed||MessageBox.Show(this,"Versión verificada "+tag+". ¿Actualizar y reiniciar Vista Familia?","Actualización",MessageBoxButtons.YesNo)!=DialogResult.Yes||!Allow())return;
    ApplyUpdate(data);
    Application.Restart();
   }
  }catch(Exception){if(manual)MessageBox.Show("No se pudo comprobar o aplicar la actualización. Comprueba GitHub y los permisos de la carpeta.");}
  finally{checking=false;}
 }
}
