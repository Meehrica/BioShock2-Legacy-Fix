using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using Microsoft.Win32;

public class Patch {
 public static readonly string Ini=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"BioshockHD\Bioshock2\User.ini");
 public const string Pack="BioShock2-Legacy-RU.exe";
 public const string Backup="BioShock2LegacyRU.Backup";
 public const string Exe=@"Build\Final\Bioshock2HD.exe";
 public static string Hash(string path) {
  using(var f=File.OpenRead(path)) using(var h=SHA256.Create())
   return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();
 }
 static void Require(bool ok,string error){if(!ok)throw new IOException(error);}
 public static void Game(string root){
  string exe=Path.Combine(root,Exe);
  Require(File.Exists(exe) && Hash(exe)=="4ed92c550254a0d31822e3edb0d65b838dd5bdf1a23fa20e5003beaf59b384a0","Нужна BioShock 2 Legacy Edition, Steam 27329463. Проверьте папку и версию.");
  Require(Process.GetProcessesByName("Bioshock2HD").Length==0,"Сначала закройте игру.");
 }
 static string[][] Rows(){
  using(var s=new StreamReader(typeof(Patch).Assembly.GetManifestResourceStream("checks")))
   return s.ReadToEnd().Trim().Split('\n').Select(x=>x.Trim().Split('|')).ToArray();
 }
 public static bool Installed(string root){return Directory.Exists(Path.Combine(root,Backup));}
 public static int Fov(int w,int h){
  if(h<=0)return 0;
  double ratio=(double)w/h;
  if(ratio>=3.4 && ratio<=3.7)return 98;
  if(ratio>=2.25 && ratio<=2.5)return 75;
  return 0;
 }
 static readonly Encoding Bytes=Encoding.GetEncoding(28591);
 static string Edited(string ini,int fov){
  Require(fov==75 || fov==98,"Выберите профиль 21:9 или 32:9.");
  var raw=Bytes.GetString(File.ReadAllBytes(ini));
  Require(!raw.Contains("\0") && raw.IndexOf("SetForegroundFOV",StringComparison.OrdinalIgnoreCase)<0,"Неизвестный формат User.ini или уже есть SetForegroundFOV.");
  var section=Regex.Match(raw,@"(?ims)^\[Default\][ \t]*\r*\n.*?(?=^\[|\z)");
  var move=new Regex(@"(?im)^(?!ReplaceableAction=)([A-Za-z0-9_]+)=MoveForward(?=\r*$)");
  Require(section.Success && move.Matches(section.Value).Count==1,"Нужна одна стандартная привязка MoveForward в разделе [Default].");
  string cmd="SetForegroundFOV "+fov;
  string edited=move.Replace(section.Value,"$0 | "+cmd);
  edited=Regex.Replace(edited,@"(?im)^V=(?=\r*$)","V="+cmd);
  return raw.Remove(section.Index,section.Length).Insert(section.Index,edited);
 }
 public static void Run(string root,string ini,bool text,bool audio,int fov,string pack,bool undo,Action<string> info){
  Game(root);
  string pc=Path.Combine(root,@"ContentBaked\pc"),save=Path.Combine(root,Backup);
  string state=Path.Combine(root,"Meehrica-BS2-0.1"),log=Path.Combine(state,"changes.txt");
  string overlay=Path.Combine(root,"Meehrica-BS2-0.1-FOV");
  if(Directory.Exists(overlay)||(!undo&&!text&&!audio&&File.Exists(log)&&!File.Exists(Path.Combine(state,"User.ini")))){
   state=overlay;
   log=Path.Combine(state,"changes.txt");
  }
  if(undo){Restore(root,ini,state,log);return;}
  bool ru=text||audio;
  Require(ru||fov!=0,"Выберите компонент.");
  Require(!Directory.Exists(state),"Эта версия уже установлена. Сначала выполните откат.");
  Require(!ru||!Installed(root),"Русификатор уже установлен. Доступен только фикс.");
  string edited=null;
  if(fov!=0){
   Require(File.Exists(ini),"Один раз запустите игру и закройте её для создания User.ini.");
   edited=Edited(ini,fov);
  }
  var selected=new List<string[]>();
  if(ru){
   Require(!Directory.Exists(Path.Combine(root,"Install_Rus"))&&!Directory.Exists(Path.Combine(root,"SibSpchUninst")),"Удалите старые русификаторы и проверьте целостность игры в Steam.");
   info("Проверка пакета перевода…");
   Require(File.Exists(pack)&&Hash(pack)=="91aae415ebbba20e4978817c1b90925171b084b15a377ae3c44cf6bc2190189b","Укажите исходный BioShock2-Legacy-RU.exe от 14.12.2026.");
   foreach(var r in Rows()){
    string dst=Path.Combine(pc,r[1]);
    info("Проверка · "+Path.GetFileName(dst));
    Require(File.Exists(dst)&&Hash(dst)==r[2],"Отличается "+r[1]+". Удалите прежний перевод и проверьте файлы в Steam.");
    if((text&&(r[0]=="cache"||r[0]=="text"))||(audio&&r[0]=="audio"))selected.Add(r);
   }
  }
  string stage=Path.Combine(root,".bs2-stage-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(stage);
  var actions=new List<string[]>();
  try{
   if(ru)using(var zip=ZipFile.OpenRead(pack)){
    foreach(var r in selected){
     string tmp=Path.Combine(stage,r[1]);
     if(r[0]!="cache"){
      Directory.CreateDirectory(Path.GetDirectoryName(tmp));
      zip.GetEntry(r[1]).ExtractToFile(tmp);
      Require(Hash(tmp)==r[3],"Ошибка проверки "+r[1]);
     }
     actions.Add(new[]{r[1],r[2],r[3]});
    }
   }
   if(edited!=null){
    string tmp=Path.Combine(stage,"User.ini");
    File.WriteAllBytes(tmp,Bytes.GetBytes(edited));
    Require(Edited(ini,fov)==edited,"User.ini изменился. Повторите.");
    actions.Add(new[]{"User.ini",Hash(ini),Hash(tmp)});
   }
   Game(root);
   Directory.CreateDirectory(state);
   var done=new List<string[]>();
   var copies=new List<string>();
   try{
    foreach(var a in actions){
     bool cfg=a[0]=="User.ini";
     string dst=cfg?ini:Path.Combine(pc,a[0]),old=Path.Combine(cfg?state:save,a[0]);
     Directory.CreateDirectory(Path.GetDirectoryName(old));
     Require(Hash(dst)==a[1],"Файл изменился. Повторите.");
     File.Copy(dst,old);
     copies.Add(old);
     Require(Hash(old)==a[1],"Ошибка резервной копии.");
    }
    File.WriteAllLines(log,actions.Select(a=>String.Join("|",a)));
    foreach(var a in actions){
     string dst=a[0]=="User.ini"?ini:Path.Combine(pc,a[0]);
     Require(Hash(dst)==a[1],"Исходный файл изменился.");
     done.Add(a);
     if(a[2]=="-")File.Delete(dst);
     else File.Copy(Path.Combine(stage,a[0]),dst,true);
     Require(a[2]=="-"?!File.Exists(dst):Hash(dst)==a[2],"Ошибка записи "+a[0]);
    }
   }catch{
    foreach(var a in done.AsEnumerable().Reverse()){
     bool cfg=a[0]=="User.ini";
     string dst=cfg?ini:Path.Combine(pc,a[0]);
     if(File.Exists(dst)&&Hash(dst)==a[1])continue;
     File.Copy(Path.Combine(cfg?state:save,a[0]),dst,true);
     Require(Hash(dst)==a[1],"Ошибка отката. Резервные копии сохранены.");
    }
    foreach(string old in copies) {
     File.SetAttributes(old,FileAttributes.Normal);
     File.Delete(old);
    }
    File.Delete(log);
    foreach(var dir in copies.Select(x=>Path.GetDirectoryName(x)).Concat(new[]{state}).Distinct().OrderByDescending(x=>x.Length))
     if(Directory.Exists(dir)&&!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir);
    if(ru&&Directory.Exists(save)&&!Directory.EnumerateFileSystemEntries(save).Any())Directory.Delete(save);
    throw;
   }
  }finally{try{Directory.Delete(stage,true);}catch{}}
 }
 static void Restore(string root,string ini,string state,string log){
  Require(File.Exists(log),"Здесь нет установки этой версии.");
  var rows=Rows();
  var actions=File.ReadAllLines(log).Select(x=>x.Split('|')).ToList();
  var files=new List<string[]>();
  foreach(var a in actions){
   bool cfg=a[0]=="User.ini";
   Require(a.Length==3 && (cfg||rows.Any(r=>r[0]!="check"&&r[1]==a[0]&&r[2]==a[1]&&r[3]==a[2])),"Неверная запись отката.");
   string dst=cfg?ini:Path.Combine(root,@"ContentBaked\pc",a[0]);
   string old=Path.Combine(cfg?state:Path.Combine(root,Backup),a[0]);
   Require(File.Exists(old)&&Hash(old)==a[1],"Ошибка копии "+a[0]);
   string now=File.Exists(dst)?Hash(dst):"-";
   Require(now==a[2]||now==a[1],"После установки изменён "+a[0]+". Сохраните изменения и верните установленную версию перед откатом.");
   files.Add(new[]{dst,old,a[1]});
  }
  foreach(var f in files){
   File.Copy(f[1],f[0],true);
   Require(Hash(f[0])==f[2],"Ошибка восстановления.");
  }
  foreach(var f in files)File.Delete(f[1]);
  File.Delete(log);
  foreach(var dir in files.Select(f=>Path.GetDirectoryName(f[1])).Distinct().OrderByDescending(x=>x.Length))
   if(Directory.Exists(dir)&&!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir);
  string backup=Path.Combine(root,Backup);
  if(files.Any(f=>f[0]!=ini)&&Directory.Exists(backup)&&!Directory.EnumerateFileSystemEntries(backup).Any())Directory.Delete(backup);
  if(Directory.Exists(state)&&!Directory.EnumerateFileSystemEntries(state).Any())Directory.Delete(state);
 }
}

