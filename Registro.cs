using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Management;
using System.Collections.Generic;

partial class Vista {
 [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
 [DllImport("wtsapi32.dll",EntryPoint="WTSQuerySessionInformationW")]
 static extern bool Query(IntPtr server,int session,int type,out IntPtr data,out int size);
 [DllImport("wtsapi32.dll")] static extern void WTSFreeMemory(IntPtr data);
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Info {
  public int state,id,a,b,c,d,e,f;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string station;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=17)] public string domain;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=21)] public string user;
  public long connect,disconnect,input,login,current;
 }
 static DateTime Logon(){
  IntPtr data;int size;
  if(!Query(IntPtr.Zero,-1,24,out data,out size))return DateTime.MinValue;
  try{
   if(size<Marshal.SizeOf(typeof(Info)))return DateTime.MinValue;
   long t=((Info)Marshal.PtrToStructure(data,typeof(Info))).login;
   if(t>0 && t<=DateTime.UtcNow.ToFileTimeUtc())return DateTime.FromFileTime(t);
   return DateTime.MinValue;
  }finally{WTSFreeMemory(data);}
 }
 static string link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Vista Familia.lnk");
 static string marker=Path.Combine(dir,"inicio-v3");
 static void Startup(){
  if(File.Exists(marker)&&File.ReadAllText(marker)==Application.ExecutablePath)return;
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  dynamic shortcut=shell.CreateShortcut(link);
  shortcut.TargetPath=Application.ExecutablePath;
  shortcut.WorkingDirectory=Application.StartupPath;
  shortcut.Arguments="--login";
  shortcut.WindowStyle=1;
  shortcut.Description="Vista Familia · Registro visible de programas";
  shortcut.Save();
  File.WriteAllText(marker,Application.ExecutablePath);
  MessageBox.Show("Vista Familia se abrirá al iniciar sesión. Puedes deshabilitarlo en Aplicaciones de inicio de Windows. El informe incluye horarios de sesión y cierres.","Vista Familia");
 }
 DateTime login=Logon(),pulse;
 string run=Guid.NewGuid().ToString("N").Substring(0,8);
 readonly int ownPid=Process.GetCurrentProcess().Id;
 HashSet<string> seen=new HashSet<string>();
 static string Stamp(DateTime time){return time.ToString("yyyy-MM-dd HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture);}
 void Record(string what,string kind){
  if(day!=DateTime.Today){
   LoadData();
   Record(login==DateTime.MinValue?"Desconocida":Stamp(login),"Sesión");
   Record(Stamp(DateTime.Now.AddMilliseconds(-(double)GetTickCount64())),"Arranque estimado");
   Event("Continúa ejecución anterior");
  }
  var row=new[]{Stamp(DateTime.Now),what,kind,run};
  File.AppendAllText(file,string.Join("\t",row)+Environment.NewLine);
  list.Items.Insert(0,new ListViewItem(row));
 }
 void Event(string kind){Record("Vista Familia",kind);}
 static string Previous(string[] rows,string session){
  var last=rows.Reverse().Select(r=>r.Split('\t')).FirstOrDefault(r=>r.Length==4);
  if(last==null)return "Sin antecedente";
  var prior=rows.Reverse().Select(r=>r.Split('\t')).FirstOrDefault(r=>r.Length==4 && r[3]==last[3] && r[2]=="Sesión");
  string scope=prior==null||session=="Desconocida"||prior[1]=="Desconocida"?"Sesión incierta":prior[1]==session?"Misma sesión":"Otra sesión";
  return scope+(last[2].StartsWith("Cierre ")?", cierre registrado":", sin cierre registrado");
 }
 void BeginLog(){
  LoadData();
  var now=DateTime.Now;
  string session=login==DateTime.MinValue?"Desconocida":Stamp(login);
  string prev=Previous(File.Exists(file)?File.ReadAllLines(file):new string[0],session);
  Record(session,"Sesión");
  Record(Stamp(now.AddMilliseconds(-(double)GetTickCount64())),"Arranque estimado");
  Event(prev);
  Event(Environment.GetCommandLineArgs().Contains("--login")?"Inicio automático (acceso directo)":"Inicio directo (manual probable)");
  pulse=now;
 }
 void Heartbeat(){
  var now=DateTime.Now;
  if(now.Date!=pulse.Date || (now-pulse).Duration().TotalMinutes>=5){
   if((now-pulse).Duration().TotalMinutes>7)Event("Intervalo sin señales");
   Event(active?"En ejecución":"En pausa");
   pulse=now;
  }
 }
 static string Origin(DateTime start,DateTime login,DateTime now,bool shell){
  if(login==DateTime.MinValue || start<login || start>now)return "Origen incierto";
  if(start<login.AddMinutes(2))return "Posible inicio automático";
  if(shell && now-start<TimeSpan.FromSeconds(30))return "Manual probable";
  return "Origen incierto";
 }
 string Classify(int pid,DateTime start){
  if(pid==ownPid)return "Foco";
  if(start==DateTime.MinValue)return "Origen incierto";
  if(!seen.Add(pid+"-"+start.Ticks))return "Foco";
  bool shell=false;
  if(DateTime.Now-start<TimeSpan.FromSeconds(30)){
   try{
    using(var item=new ManagementObject("Win32_Process.Handle='"+pid+"'"))
    using(var parent=Process.GetProcessById(Convert.ToInt32(item["ParentProcessId"])))
     shell=parent.ProcessName.Equals("explorer",StringComparison.OrdinalIgnoreCase)&&parent.StartTime<=start;
   }catch(Exception){shell=false;}
  }
  return Origin(start,login,DateTime.Now,shell);
 }
}
