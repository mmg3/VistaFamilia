using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Runtime.InteropServices;

partial class Vista {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]
 static extern int GetWindowText(IntPtr window,StringBuilder title,int capacity);

 static string CleanTitle(string raw){
  var text=Regex.Replace(raw,@"[\p{Cc}\p{Cf}\s]+"," ").Trim();
  if(text.Length==0)return "Sin título";
  if(Regex.IsMatch(text,@"https?://|www\.|[?&]\w+=|Google Search|Buscar con Google|Búsqueda de Google| - Bing|DuckDuckGo|contraseña|password|passkey|iniciar sesión|sign in|\b(token|secret|api.key)\b",RegexOptions.IgnoreCase))
   return "Título omitido";
  return text;
 }
 static string WindowTitle(IntPtr window){
  var text=new StringBuilder(512);
  GetWindowText(window,text,text.Capacity);
  return CleanTitle(text.ToString());
 }
 static string[] Display(string line){
  string[] r=line.Split('\t');
  if(r.Length==5)return new[]{r[0],r[1],r[4],r[2]=="Foco"?"":r[2],r[3]};
  if(r.Length==4)return new[]{r[0],r[1],r[2]=="Foco"?"Sin título anterior":r[2],"",r[3]};
  return r;
 }
 static string[] Remaining(string[] rows,string date){
  return rows.Where(s=>!s.StartsWith(date+" ",StringComparison.Ordinal)).ToArray();
 }
 static void ReplaceLog(string path,string[] rows){
  string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.WriteAllLines(temp,rows,Encoding.UTF8);
   File.Replace(temp,path,null);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 static string[] ExportLines(string[] rows){
  return new[]{"Hora local\tProceso o referencia\tEvento\tOrigen estimado\tEjecución"}
    .Concat(rows.Select(s=>string.Join("\t",Display(s)))).ToArray();
 }
 static void SaveExport(string path,string[] rows){
  var lines=ExportLines(rows);
  File.WriteAllLines(path,lines,Encoding.UTF8);
  if(!File.ReadAllLines(path,Encoding.UTF8).SequenceEqual(lines))throw new IOException();
 }
 void Export(){
  if(busy){MessageBox.Show("Espera a que finalice el envío por Telegram.");return;}
  if(!Allow())return;
  using(var dialog=new SaveFileDialog{FileName="Programas-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt",Filter="Texto|*.txt",OverwritePrompt=true}){
   if(dialog.ShowDialog()!=DialogResult.OK)return;
   if(Path.GetFullPath(dialog.FileName).StartsWith(Path.GetFullPath(dir)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
    ||!string.Equals(Path.GetExtension(dialog.FileName),".txt",StringComparison.OrdinalIgnoreCase)){
    MessageBox.Show("Elige un TXT fuera de la carpeta interna de Vista Familia.");return;
   }
   if(MessageBox.Show("Se exportarán los títulos y se vaciará el registro local. Los próximos resúmenes no incluirán esas filas. ¿Continuar?","Exportar TXT",MessageBoxButtons.YesNo)!=DialogResult.Yes||busy)return;
   try{
    var rows=File.ReadAllLines(file);
    SaveExport(dialog.FileName,rows);
    var current=File.ReadAllLines(file);
    if(!current.Take(rows.Length).SequenceEqual(rows))throw new IOException();
    ReplaceLog(file,current.Skip(rows.Length).ToArray());
    LoadData();
    Record(login==DateTime.MinValue?"Desconocida":Stamp(login),"Sesión");
    Event("Continúa ejecución anterior");
    MessageBox.Show("TXT verificado. El registro continúa.");
   }catch(Exception){MessageBox.Show("No se pudo completar la exportación o la limpieza. Comprueba el TXT y el registro.");}
  }
 }
}
