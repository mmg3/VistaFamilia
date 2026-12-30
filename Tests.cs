using System;
using System.Linq;
partial class Vista {
 static void Assert(bool ok){if(!ok)throw new Exception("Comprobación fallida");}
 [STAThread] static void TestMain(){
  var t=DateTime.Today;
  Assert(Origin(t,t,t,true)=="Posible inicio automático");
  Assert(Origin(t.AddHours(1),t,t.AddHours(1),true)=="Manual probable");
  Assert(Origin(t.AddHours(1),t,t.AddHours(1),false)=="Origen incierto");
  string date="2026-12-23", session=date+" 07:30:00";
  string[] rows={session+"\t"+session+"\tSesión\tabcd",session+"\tVista Familia\tInicio automático (acceso directo)\tabcd",session+"\tprivado\tManual probable\tabcd",session+"\tVista Familia\tEn ejecución\tabcd"};
  Assert(Previous(rows,session)=="Misma sesión, sin cierre registrado");
  rows=rows.Concat(new[]{session+"\tVista Familia\tCierre normal\tabcd"}).ToArray();
  Assert(Previous(rows,session)=="Misma sesión, cierre registrado");
  Assert(Previous(rows,"2026-12-23 10:00:00")=="Otra sesión, cierre registrado");
  var msg=Summary(rows,date);
  Assert(!msg.Contains("privado")&&msg.Contains("Manual probable: 1")&&msg.Contains("Cierres: 1"));
  Assert(Summary(Enumerable.Repeat(rows[1],200).ToArray(),date).Length<4096);
  string tab=session+"\tchrome\tFoco\tabcd\tVentana privada";
  string doc=session+"\tWINWORD\tManual probable\tabcd\tInforme.docx";
  string other="2026-12-24 09:00:00\tlector\tFoco\tabcd\tLibro.pdf";
  var sample=new[]{tab,doc,other};
  Assert(Display(tab)[2]=="Ventana privada" && Display(tab)[3]=="");
  Assert(Display(doc)[3]=="Manual probable");
  Assert(CleanTitle("abc\t\r\ndef")=="abc def");
  Assert(CleanTitle("clave - Buscar con Google")=="Título omitido");
  Assert(Remaining(sample,date).SequenceEqual(new[]{other}));
  string summary=Summary(sample,date);
  Assert(summary.Contains("Programas: 2")&&!summary.Contains("Ventana privada")&&!summary.Contains("Informe.docx"));
  var path=System.IO.Path.GetTempFileName();
  try{
   SaveExport(path,sample);
   Assert(System.IO.File.ReadAllText(path).Contains("Informe.docx"));
   ReplaceLog(path,Remaining(sample,date));
   Assert(System.IO.File.ReadAllLines(path).SequenceEqual(new[]{other}));
  }finally{System.IO.File.Delete(path);}
  using(var form=Package("123",date,sample)){
   var body=form.ReadAsStringAsync().GetAwaiter().GetResult();
   Assert(body.Contains("VistaFamilia-"+date+".txt")&&body.Contains("Informe.docx")&&body.Contains("Ventana privada")&&!body.Contains("Libro.pdf"));
  }
  var ack="{\"ok\":true,\"result\":{\"message_id\":5,\"chat\":{\"id\":123,\"type\":\"private\"},\"document\":{\"file_id\":\"file\"}}}";
  Assert(Confirmed(ack,"123"));
  Assert(!Confirmed(ack,"456")&&!Confirmed(ack.Replace("private","group"),"123"));
  Assert(!Confirmed(ack.Replace("document","missing"),"123")&&!Confirmed("invalid","123"));
  Assert(!Detailed(new[]{"token","123",date})&&Detailed(new[]{"token","123",date,"txt"}));
  Console.WriteLine(msg);
  Console.WriteLine("OK");
 }
 public static void Verify(){TestMain();}
}
class Tests {static void Main(){Vista.Verify();}}
