using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;

partial class Vista {
 static string mailFile=Path.Combine(dir,"correo");
 static string Address(){
  return File.Exists(mailFile)?File.ReadAllText(mailFile):"";
 }
 void SettingsPanel(){
  if(!Allow())return;
  try{
   using(var dialog=new Form{Text="Configuración de Vista Familia",ClientSize=new Size(510,525),Font=Font,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
    var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,Padding=new Padding(14),WrapContents=false,AutoScroll=true};
    dialog.Controls.Add(panel);
    Action<string,Action> button=(text,action)=>{
     var b=new Button{Text=text,Width=455,Height=37};
     b.Click+=delegate{try{action();}catch(Exception){MessageBox.Show("No se pudo completar el cambio. Comprueba los permisos y las aplicaciones instaladas.");}};
     panel.Controls.Add(b);
    };
    button("Buscar actualizaciones",()=>{dialog.Close();CheckUpdates(true);});
    button(File.Exists(key)?"Cambiar contraseña familiar":"Crear contraseña familiar",()=>{if(Setup())dialog.Close();});
    if(File.Exists(key))button("Quitar contraseña",()=>{
     if(MessageBox.Show("¿Permitir cierre, exportación y cambios sin contraseña?","Configuración",MessageBoxButtons.YesNo)==DialogResult.Yes){File.Delete(key);dialog.Close();}
    });
    button(File.Exists(link)?"No abrir Vista Familia al iniciar sesión":"Abrir Vista Familia al iniciar sesión",()=>{
     if(File.Exists(link)){File.Delete(link);File.WriteAllText(marker,Application.ExecutablePath);}
     else{File.Delete(marker);Startup();}
     dialog.Close();
    });
    button(File.Exists(tg)?"Telegram diario activo · Desactivar":"Activar resumen diario por Telegram",()=>{Configure();dialog.Close();});
    if(File.Exists(tg))button(Detailed(TelegramConfig())?"Telegram · Quitar TXT diario":"Telegram · Adjuntar TXT diario",()=>{ChangeDetail();dialog.Close();});
    panel.Controls.Add(new Label{Text="Correo opcional · Deja vacío para desactivar",Width=450,Height=28});
    var email=new TextBox{Width=455,Text=Address(),MaxLength=254};
    panel.Controls.Add(email);
    button("Guardar correo",()=>{
     string value=email.Text.Trim();
     if(value.Length==0)File.Delete(mailFile);
     else{
      try{if(new System.Net.Mail.MailAddress(value).Address!=value||value.IndexOfAny(new[]{'?', '&', '#', '\r','\n',','})>=0)throw new FormatException();}
      catch(FormatException){MessageBox.Show("Escribe una dirección válida.");return;}
      File.WriteAllText(mailFile,value);
     }
     MessageBox.Show("Preferencia guardada.");
    });
    button("Preparar correo con el resumen de ayer",()=>{
     string addr=Address();
     if(addr==""||addr!=email.Text.Trim()){MessageBox.Show("Guarda primero el destinatario.");return;}
     string date=DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd");
     string msg=Summary(File.Exists(file)?File.ReadAllLines(file):new string[0],date);
     Process.Start(new ProcessStartInfo("mailto:"+Uri.EscapeDataString(addr).Replace("%40","@")+"?subject=Vista%20Familia%20"+date+"&body="+Uri.EscapeDataString(msg)){UseShellExecute=true});
    });
    panel.Controls.Add(new Label{Text="El correo se revisa y envía desde tu cliente de correo. Sin canales configurados, el historial queda en la PC.",Width=455,Height=56});
    dialog.ShowDialog(this);
   }
  }catch{MessageBox.Show("No se pudo abrir la configuración.");}
 }
}


