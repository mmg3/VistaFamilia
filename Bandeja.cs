using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

partial class Vista {
 readonly NotifyIcon tray=new NotifyIcon();
 void RestoreWindow(){
  ShowInTaskbar=true;
  Show();
  WindowState=FormWindowState.Normal;
  Activate();
 }
 void TraySetup(){
  var menu=new ContextMenuStrip();
  menu.Items.Add("Abrir Vista Familia",null,delegate{RestoreWindow();});
  menu.Items.Add("Configuración",null,delegate{RestoreWindow();SettingsPanel();});
  menu.Items.Add("Salir",null,delegate{Close();});
  tray.ContextMenuStrip=menu;
  tray.Icon=SystemIcons.Information;
  tray.Text="Vista Familia · Registro de programas y títulos";
  tray.DoubleClick+=delegate{RestoreWindow();};
  tray.Visible=true;
  FormClosed+=delegate{tray.Visible=false;tray.Dispose();menu.Dispose();};
  Shown+=delegate{Resize+=delegate{if(WindowState==FormWindowState.Minimized && Visible)Hide();};};
  WindowState=FormWindowState.Minimized;
  ShowInTaskbar=false;
 }
 string[] TelegramConfig(){
  return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(tg),null,DataProtectionScope.CurrentUser)).Split('|');
 }
 static bool Detailed(string[] config){return config.Length==4 && config[3]=="txt";}
 void ChangeDetail(){
  if(busy){MessageBox.Show("Espera a que termine el envío.");return;}
  var config=TelegramConfig();
  bool enable=!Detailed(config);
  string question=enable?"¿Enviar al chat privado "+config[1]+" el TXT de cada día pendiente con programas, horas y títulos de pestañas y documentos? Pueden contener datos privados. Informa a quien usa el equipo antes de activar. Tras la aceptación del archivo se borrará ese día del registro local.":"¿Volver a enviar solo el resumen y conservar el detalle local hasta exportarlo o cumplir siete días?";
  if(MessageBox.Show(question,"Vista Familia · Telegram",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  var value=string.Join("|",config.Take(3))+(enable?"|txt":"");
  File.WriteAllBytes(tg,ProtectedData.Protect(Encoding.UTF8.GetBytes(value),null,DataProtectionScope.CurrentUser));
  next=DateTime.MinValue;
  Deliver();
  tray.ShowBalloonTip(8000,"Vista Familia",delivery.Text,ToolTipIcon.Info);
 }
 static string[] ForDate(string[] rows,string date){
  return rows.Where(s=>s.StartsWith(date+" ",StringComparison.Ordinal)).ToArray();
 }
 static MultipartFormDataContent Package(string id,string date,string[] rows){
  var day=ForDate(rows,date);
  var msg=Summary(day,date);
  var form=new MultipartFormDataContent();
  form.Add(new StringContent(id),"chat_id");
  form.Add(new StringContent(msg.Length<=1000?msg:"Vista Familia · "+date+" · Resumen completo y detalle en el TXT."),"caption");
  var text=msg+Environment.NewLine+Environment.NewLine+string.Join(Environment.NewLine,ExportLines(day));
  var part=new ByteArrayContent(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(text)).ToArray());
  part.Headers.ContentType=new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
  form.Add(part,"document","VistaFamilia-"+date+".txt");
  return form;
 }
 static bool Confirmed(string json,string id){
  try{
   dynamic r=new JavaScriptSerializer().DeserializeObject(json);
   return r["ok"]==true && r["result"]["message_id"]>0 &&
    r["result"]["chat"]["type"]=="private" && r["result"]["chat"]["id"].ToString()==id &&
    !string.IsNullOrEmpty(r["result"]["document"]["file_id"]);
  }catch{return false;}
 }
 static async Task SendDetail(string[] config,string date,string[] rows){
  using(var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}))
  using(var form=Package(config[1],date,rows))
  using(var response=await http.PostAsync("https://api.telegram.org/bot"+config[0]+"/sendDocument",form)){
   response.EnsureSuccessStatusCode();
   if(!Confirmed(await response.Content.ReadAsStringAsync(),config[1]))throw new IOException();
  }
 }
}
