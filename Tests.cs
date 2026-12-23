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
  Console.WriteLine(msg);
  Console.WriteLine("OK");
 }
 public static void Verify(){TestMain();}
}
class Tests {static void Main(){Vista.Verify();}}
