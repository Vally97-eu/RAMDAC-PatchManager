using System;
using System.IO;
using System.Collections.Generic;

namespace Ramdac {
internal sealed class View06 {
 readonly string file;
 bool wide;
 public int Index {get; private set;}
 public static readonly string[] Names={"Automatica","Compatta","Standard"};

 public View06(string path){
  file=path;
  if(path==null||!File.Exists(file))return;
  try{Index=Math.Max(0,Array.IndexOf(Names,File.ReadAllText(file).Trim()));}
  catch(IOException){Index=0;}
  catch(UnauthorizedAccessException){Index=0;}
 }
 public string Set(int index){
  Index=index;
  if(file==null)return "";
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(file));
   PM.Put(file,Names[index]);
   return "";
  }catch(Exception e){return "Vista valida per questa sessione. Preferenza non salvata. "+PM.Err(e);}
 }
 public bool Standard(int width,int height,float dpi){
  double w=width*96.0/dpi,h=height*96.0/dpi;
  if(w>=940&&h>=560)wide=true;
  else if(w<880||h<510)wide=false;
  return Index==0?wide:Index==2;
 }
}

internal sealed class GuideDraft {
 public int Step;
 public bool Scheduled,Details;
 public string Windows="Windows · ricerca da avviare",Apps="Applicazioni · ricerca da avviare";
 public readonly HashSet<Patch> Updates=new HashSet<Patch>();
 public readonly HashSet<App> Applications=new HashSet<App>();
 public DateTime Start,Restart,End;
 public bool Reboot,Backup;
 string reviewed;
 public void Check(string current){reviewed=current;}
 public void Invalidate(){reviewed=null;}
 public bool Take(string current){
  bool valid=reviewed!=null&&reviewed==current;
  Invalidate();
  return valid;
 }
}
}
