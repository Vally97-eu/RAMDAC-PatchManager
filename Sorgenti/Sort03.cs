using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Text.RegularExpressions;
namespace Ramdac {
public sealed class RowOrder : IComparer {
 readonly ListView grid;
 int column=-1; bool reverse;
 public RowOrder(ListView view){grid=view;grid.ColumnClick+=(s,e)=>Select(e.Column);}
 public static string Clean(string s){return Regex.Replace(s,@" [▲▼]$","");}
 public void Select(int index){
  if(index<0||index>=grid.Columns.Count)return;
  reverse=column==index&&!reverse;column=index;
  foreach(ColumnHeader h in grid.Columns)h.Text=Clean(h.Text)+(h.Index==index?(reverse?" ▼":" ▲"):"");
  grid.ListViewItemSorter=this;grid.Sort();
 }
 public static int Values(string a,string b,bool down){
  string x=(a??"").Trim(),y=(b??"").Trim();
  if(x=="—")x="";if(y=="—")y="";
  if(x==""||y=="")return x==y?0:x==""?1:-1;
  int result;
  DateTime da,db;
  if(PM.Num(x)&&PM.Num(y)&&Regex.IsMatch(x+y,@"^[0-9.]+$"))result=PM.Ver(x).CompareTo(PM.Ver(y));
  else if(x.Contains("/")&&y.Contains("/")&&DateTime.TryParse(x,out da)&&DateTime.TryParse(y,out db))result=da.CompareTo(db);
  else result=StringComparer.CurrentCultureIgnoreCase.Compare(x,y);
  return down?-Math.Sign(result):Math.Sign(result);
 }
 static string Cell(ListViewItem it,int i){return i<it.SubItems.Count?it.SubItems[i].Text:"";}
 public int Compare(object x,object y){
  var a=(ListViewItem)x;var b=(ListViewItem)y;if(column<0)return 0;
  int result=Values(Cell(a,column),Cell(b,column),reverse);
  return result!=0?result:StringComparer.CurrentCultureIgnoreCase.Compare(a.Text,b.Text);
 }
}
public partial class Dashboard {
 static IEnumerable<Control> Inside(Control root){
  foreach(Control c in root.Controls){yield return c;foreach(Control d in Inside(c))yield return d;}
 }
 static void Sortable(ListView view){
  if(view.View!=View.Details)return;
  view.HeaderStyle=ColumnHeaderStyle.Clickable;
  new RowOrder(view);
 }
 static void RefreshSort(ListView view){
  if(view.ListViewItemSorter!=null)view.Sort();
 }
}
}