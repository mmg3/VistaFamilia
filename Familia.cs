using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Collections.Specialized;

partial class Vista {
 static string key=Path.Combine(dir,"clave");
 static string tg=Path.Combine(dir,"telegram-v3");
 static string sent=Path.Combine(dir,"enviado");
 Label delivery=new Label{Dock=DockStyle.Bottom,Height=35,Padding=new Padding(8)};
 bool busy;
 DateTime next;
 static string Ask(string title,bool secret){
  using(var f=new Form{Text=title,Width=490,Height=145,StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
   var input=new TextBox{Left=15,Top=15,Width=440,UseSystemPasswordChar=secret};
   var ok=new Button{Text="Aceptar",Left=370,Top=55,DialogResult=DialogResult.OK};
   f.Controls.AddRange(new Control[]{input,ok});f.AcceptButton=ok;
   return f.ShowDialog()==DialogResult.OK?input.Text:null;
  }
 }
 static byte[] Derive(string value,byte[] salt){
  using(var k=new Rfc2898DeriveBytes(value,salt,600000,HashAlgorithmName.SHA256))return k.GetBytes(32);
 }
 static bool Allow(){
  try{
   if(!File.Exists(key))return true;
   var pass=Ask("Contraseña familiar",true);
   if(pass==null)return false;
   var data=File.ReadAllBytes(key);
   if(data.Length==48 && Derive(pass,data.Take(16).ToArray()).SequenceEqual(data.Skip(16)))return true;
   MessageBox.Show("Contraseña incorrecta.");
  }catch{MessageBox.Show("No se pudo verificar la contraseña.");}
  return false;
 }
 static bool Setup(){
  Directory.CreateDirectory(dir);
  
  var pass=Ask("Crea una contraseña familiar de al menos 10 caracteres",true);
  if(pass==null)return false;
  if(pass.Length<10||pass!=Ask("Repite la contraseña",true)){MessageBox.Show("Clave corta o diferente. Vuelve a abrir el programa.");return false;}
  byte[] salt=new byte[16];
  using(var rng=RandomNumberGenerator.Create())rng.GetBytes(salt);
  File.WriteAllBytes(key,salt.Concat(Derive(pass,salt)).ToArray());return true;
 }
 static string Summary(string[] rows,string date){
  var day=rows.Where(s=>s.StartsWith(date+" ") && s.Length>20).Select(s=>s.Split('\t')).Where(r=>r.Length==2||r.Length==4||r.Length==5).ToArray();
  string[] focus={"Foco","Posible inicio automático","Manual probable","Origen incierto"};
  var apps=day.Where(r=>r.Length==2||focus.Contains(r[2])).ToArray();
  string[] labels={"Sesión","Arranque estimado","Continúa ejecución anterior","Inicio automático (acceso directo)","Inicio directo (manual probable)","Pausa","Reanudación","Cierre normal","Cierre por Windows","Cierre del proceso","Bloqueo","Desbloqueo","En ejecución","En pausa","Intervalo sin señales","Sin antecedente"};
  var events=day.Where(r=>r.Length==4 && Regex.IsMatch(r[0],@"^[0-9-]{10} [0-9:]{8}$") &&
    (labels.Contains(r[2])||Regex.IsMatch(r[2],@"^(Misma sesión|Otra sesión|Sesión incierta), (sin )?cierre registrado$"))).ToArray();
  var report=new StringBuilder("Vista Familia · "+date);
  report.Append("\nRegistros de foco: "+apps.Length+" · Programas: "+apps.Select(r=>r[1]).Distinct().Count());
  report.Append("\nPrimer foco por proceso en cada ejecución");
  foreach(string type in focus.Skip(1))report.Append("\n"+type+": "+apps.Count(r=>r.Length>=4&&r[2]==type));
  report.Append("\nVista Familia · Inicios automáticos: "+events.Count(r=>r[2].StartsWith("Inicio automático"))+" · Directos: "+events.Count(r=>r[2].StartsWith("Inicio directo"))+" · Cierres: "+events.Count(r=>r[2].StartsWith("Cierre ")));
  var beats=events.Where(r=>r[2]=="En ejecución"||r[2]=="En pausa").ToArray();
  if(beats.Length>0)report.Append("\nSeñales: "+beats.Length+" · "+beats.First()[0].Substring(11)+" a "+beats.Last()[0].Substring(11));
  else report.Append("\nSin señales periódicas ese día.");
  foreach(var r in events.Except(beats)){
   if(report.Length>3600){report.Append("\nMás eventos en el registro local.");break;}
   report.Append("\n"+r[0].Substring(11)+" "+r[2]);
   if((r[2]=="Sesión"||r[2]=="Arranque estimado")&&Regex.IsMatch(r[1],@"^([0-9-]{10} [0-9:]{8}|Desconocida)$"))report.Append(" "+r[1]);
  }
  return report.ToString()+"\nLas señales no prueban continuidad. El resumen excluye los títulos.";
 }
 async void Deliver(){
  if(busy||!File.Exists(tg)||DateTime.Now<next)return;
  busy=true;
  next=DateTime.Now.AddMinutes(15);
  try{
   var config=TelegramConfig();
   bool detail=Detailed(config);
   tray.Text=detail?"Vista Familia · Telegram con TXT de programas y títulos":"Vista Familia · Telegram solo resumen";
   delivery.Text=(detail?"Telegram · Resumen y TXT con títulos al chat ":"Telegram · Solo resumen al chat ")+config[1]+" · 08:00";
   DateTime start=DateTime.ParseExact(File.Exists(sent)?File.ReadAllText(sent):config[2],"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
   if(start<DateTime.Today.AddDays(-6))start=DateTime.Today.AddDays(-6);
   while(start<DateTime.Today && DateTime.Now.Hour>=8){
    string date=start.ToString("yyyy-MM-dd");
    var snapshot=File.Exists(file)?File.ReadAllLines(file):new string[0];
    if(detail){
     tray.ShowBalloonTip(8000,"Vista Familia","Envío por Telegram del TXT de programas y títulos de "+date,ToolTipIcon.Info);
     await SendDetail(config,date,snapshot);
    }else{
    string msg=Summary(snapshot,date);
    using(var client=new WebClient()){
     client.Encoding=Encoding.UTF8;
     var response=await client.UploadValuesTaskAsync(new Uri("https://api.telegram.org/bot"+config[0]+"/sendMessage"),new NameValueCollection{{"chat_id",config[1]},{"text",msg}});
     var result=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<System.Collections.Generic.Dictionary<string,object>>(Encoding.UTF8.GetString(response));
     if(!object.Equals(result["ok"],true))throw new IOException();
    }
    }
    start=start.AddDays(1);
    File.WriteAllText(sent,start.ToString("yyyy-MM-dd"));
    if(detail && File.Exists(file)){
     var current=File.ReadAllLines(file);
     if(!ForDate(current,date).SequenceEqual(ForDate(snapshot,date)))continue;
     ReplaceLog(file,Remaining(current,date));
     string prefix=date+" ";
     for(int i=list.Items.Count-1;i>=0;i--)if(list.Items[i].Text.StartsWith(prefix))list.Items.RemoveAt(i);
    }
   }
  }catch{delivery.Text="Telegram · Error de envío o configuración. Reintento en 15 minutos.";}
  finally{busy=false;}
 }
 void Configure(){
  if(busy){MessageBox.Show("Espera a que termine el envío.");return;}
  try{
   if(File.Exists(tg)){
    if(MessageBox.Show("¿Desactivar Telegram y eliminar la configuración?","Telegram",MessageBoxButtons.YesNo)==DialogResult.Yes){
     File.Delete(tg);tray.Text="Vista Familia · Registro de programas y títulos";delivery.Text="Telegram desactivado";
    }
    return;
   }
   var token=Ask("Token de un bot exclusivo de Telegram",true);
   var id=Ask("ID numérico de tu chat privado",false);
   if(!Regex.IsMatch(token??"",@"\A[0-9]+:[A-Za-z0-9_-]+\z")||!Regex.IsMatch(id??"",@"\A[1-9][0-9]{0,18}\z"))return;
   if(MessageBox.Show("¿Enviar al chat "+id+" cada mañana los recuentos por origen, horas de sesión, bloqueos, señales, inicios y cierres del día anterior sin adjuntar el detalle?","Telegram",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
   File.Delete(sent);
   File.WriteAllBytes(tg,ProtectedData.Protect(Encoding.UTF8.GetBytes(token+"|"+id+"|"+DateTime.Today.ToString("yyyy-MM-dd")),null,DataProtectionScope.CurrentUser));
   next=DateTime.MinValue;Deliver();
  }catch{MessageBox.Show("No se pudo guardar la configuración.");}
 }
}
