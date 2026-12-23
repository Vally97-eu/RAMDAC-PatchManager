using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace Ramdac {
public static partial class Tests {
 static void GuideTests(){
  var path=Path.Combine(PM.Root,"Vista.txt");
  var mode=new View06(path);
  Assert(mode.Index==0&&!mode.Standard(910,540,96),"U05 fascia iniziale compatta");
  Assert(mode.Standard(940,560,96)&&mode.Standard(910,540,96),"U05 entrata e permanenza in Standard");
  Assert(!mode.Standard(879,540,96)&&!mode.Standard(910,540,96),"U05 rientro e permanenza in Compatta");
  Assert(mode.Standard(1024,628,96)&&!mode.Standard(1024,509,96),"U05 limite verticale");
  Assert(mode.Standard(1410,840,144)&&!mode.Standard(1000,575,120),"U05 unità logiche 150 e 125 per cento");
  Assert(mode.Set(2)==""&&new View06(path).Index==2&&mode.Standard(800,460,96),"U06 Standard manuale e riapertura");
  mode.Set(0);
  Assert(!mode.Standard(910,540,96),"U06 auto ricalcolata in scelta manuale");
  mode.Set(1);
  Assert(!mode.Standard(1024,628,96)&&new View06(path).Index==1,"U06 Compatta prevale");
  File.WriteAllText(path,"piano");
  Assert(new View06(path).Index==0,"U06 valore corrotto");
  var denied=new View06(PM.Root);
  Assert(denied.Set(2)!=""&&denied.Index==2,"U06 scrittura negata simulata con directory");
  var draft=new GuideDraft();
  Assert(!draft.Take("x"),"U08 nessun invio senza verifica");
  draft.Check("22");
  Assert(!draft.Take("23")&&!draft.Take("22"),"U08 orario cambiato invalida la verifica");
  draft.Check("22");
  Assert(draft.Take("22")&&!draft.Take("22"),"U08 conferma utilizzabile una sola volta");
 }
}
}
