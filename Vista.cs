using System;
using System.Drawing;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Linq;
using Microsoft.Win32;

partial class Vista : Form {
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 static string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VistaFamilia");
 static string file=Path.Combine(dir,"uso.tsv");
 ListView list=new ListView {Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true};
 Label state=new Label {Dock=DockStyle.Top,Height=54,Padding=new Padding(12),ForeColor=Color.White};
 Button pause=new Button {Text="Pausar",AutoSize=true};
 Timer timer=new Timer {Interval=1000};
 bool active=true,locked;
 string last="";
 DateTime day;
 void LoadData(){
  Directory.CreateDirectory(dir);
  var today=DateTime.Today;
  string cutoff=today.AddDays(-6).ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
  list.Items.Clear();
  if(!File.Exists(file)){day=today;return;}
  var rows=File.ReadAllLines(file).Where(s=>s.Length>20 && s[19]=='\t' && String.CompareOrdinal(s.Substring(0,10),cutoff)>=0).ToArray();
  File.WriteAllLines(file+".tmp",rows);
  File.Replace(file+".tmp",file,null);
  list.BeginUpdate();
  foreach(var row in rows.Reverse())list.Items.Add(new ListViewItem(row.Split('\t')));
  list.EndUpdate();day=today;last="";
 }
 void Status(){
  Text="Vista Familia | "+(active?"Registro activo":"En pausa");
  state.Text=active?"Registro activo   ·   Aplicaciones en primer plano":"Registro en pausa";
  state.BackColor=active?Color.Teal:Color.DimGray;
  pause.Text=active?"Pausar":"Reanudar";
  last="";
 }
 void Check(){
  
  Heartbeat();
  if(!active||locked)return;
  int pid;
  GetWindowThreadProcessId(GetForegroundWindow(),out pid);
  if(pid<=0)return;
  string name;DateTime start=DateTime.MinValue;
  try{using(var p=Process.GetProcessById(pid)){name=p.ProcessName;try{start=p.StartTime;}catch(System.ComponentModel.Win32Exception){}}}
  catch(ArgumentException){return;}catch(InvalidOperationException){return;}catch(System.ComponentModel.Win32Exception){return;}
  string identity=pid+"-"+start.Ticks;
  if(identity==last)return;
  Record(name,Classify(pid,start));last=identity;
 }
 void Safe(Action action){
  try{action();}catch(Exception ex){active=false;Status();timer.Stop();MessageBox.Show("Registro detenido. "+ex.Message);}
 }
 void Session(object sender,SessionSwitchEventArgs e){
  if(e.Reason==SessionSwitchReason.SessionLock || e.Reason==SessionSwitchReason.SessionUnlock){
   locked=e.Reason==SessionSwitchReason.SessionLock;last="";Safe(delegate{Event(locked?"Bloqueo":"Desbloqueo");});
  }
 }
 public Vista(){
  Font=new Font("Segoe UI",11);ClientSize=new Size(1020,540);MinimumSize=new Size(625,350);
  list.Columns.Add("Hora local",190);list.Columns.Add("Proceso o referencia",235);list.Columns.Add("Evento u origen estimado",390);list.Columns.Add("Ejecución",115);
  var bar=new FlowLayoutPanel {Dock=DockStyle.Top,Height=58,Padding=new Padding(8)};
  var clear=new Button {Text="Borrar historial",AutoSize=true};
  var help=new Button {Text="Guía",AutoSize=true};
  bar.Controls.AddRange(new Control[]{pause,clear,help});
  var telegram=new Button{Text="Configuración",AutoSize=true};
  var report=new Button{Text="Exportar TXT",AutoSize=true};
  telegram.Click+=delegate{SettingsPanel();};
  report.Click+=delegate{Export();};
  delivery.Text="Telegram desactivado · Solo registro local";
  Controls.Add(delivery);
  FormClosing+=delegate(object sender,FormClosingEventArgs e){if(e.CloseReason==CloseReason.UserClosing)e.Cancel=!Allow();};
  bar.Controls.AddRange(new Control[]{telegram,report});
  Controls.Add(list);Controls.Add(bar);Controls.Add(state);
  Controls.Add(new Label {Dock=DockStyle.Bottom,Height=52,Padding=new Padding(8),Text="Últimos 7 días en este equipo. Cerrar detiene el registro de programas.\nEl historial web se consulta y controla desde la extensión."});
  pause.Click+=delegate{if(!Allow())return;active=!active;Status();timer.Start();Safe(delegate{Event(active?"Reanudación":"Pausa");});};
  clear.Click+=delegate{if(Allow() && MessageBox.Show("¿Eliminar el historial de programas?","Vista Familia",MessageBoxButtons.YesNo)==DialogResult.Yes)Safe(delegate{File.Delete(file);list.Items.Clear();active=false;Status();});};
  help.Click+=delegate{Safe(delegate{Process.Start("notepad.exe","\""+Path.Combine(Application.StartupPath,"Guia.txt")+"\"");});};
  SystemEvents.SessionSwitch+=Session;
  FormClosed+=delegate(object sender,FormClosedEventArgs e){SystemEvents.SessionSwitch-=Session;timer.Dispose();try{Event(e.CloseReason==CloseReason.WindowsShutDown?"Cierre por Windows":e.CloseReason==CloseReason.UserClosing?"Cierre normal":"Cierre del proceso");}catch(IOException){}catch(UnauthorizedAccessException){}};
  timer.Tick+=delegate{Safe(Check);Deliver();};
  Status();Safe(BeginLog);if(active)timer.Start();Shown+=delegate{try{if((!File.Exists(marker) || (File.Exists(link) && File.ReadAllText(marker)!=Application.ExecutablePath)) && !System.Diagnostics.Debugger.IsAttached)Startup();}catch{MessageBox.Show("No se pudo configurar el inicio automático. Revisa la guía.");}Deliver();CheckUpdates(false);};
 }
 [STAThread] static void Main(){
  using(var mutex=new System.Threading.Mutex(false,"Local\\VistaFamiliaMonitor")){
   try{if(!mutex.WaitOne(0)){MessageBox.Show("Vista Familia ya está abierto.");return;}
   }catch(System.Threading.AbandonedMutexException){} Application.EnableVisualStyles();Directory.CreateDirectory(dir);Application.Run(new Vista());
  }
 }
}



