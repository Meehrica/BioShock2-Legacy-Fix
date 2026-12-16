using System;
using System.IO;
using System.Diagnostics;

public static class Scenes {
 public const string Original="4ed92c550254a0d31822e3edb0d65b838dd5bdf1a23fa20e5003beaf59b384a0";
 public const string Wide="940d715762067554b4ad755f40ff8310fc0186551310816f246fe0dcb17d166b";
 const int FlagOffset=0x50e680;
 public static string CopyPath(string root){return Path.Combine(root,"Meehrica-BS2-Scenes.original");}
 static void Closed(){
  if(Process.GetProcessesByName("Bioshock2HD").Length!=0)throw new IOException("Закройте BioShock 2.");
 }
 public static void Set(string root,bool restore){
  Closed();
  string exe=Path.Combine(root,Patch.Exe),backup=CopyPath(root);
  string current=Patch.Hash(exe);
  if(current==Wide&&!restore)throw new IOException("Фикс сцен уже установлен.");
  if(current!=(restore?Wide:Original))throw new IOException("Версия EXE отличается. Поддерживается оригинальная Steam-сборка 27329463.");
  if(restore||File.Exists(backup)){
   if(!File.Exists(backup)||Patch.Hash(backup)!=Original)throw new IOException("Проверьте резервную копию. Вернуть оригинал также можно через Steam.");
  }
  string temp=exe+"."+Guid.NewGuid().ToString("N");
  string rollback=temp+".previous";
  try{
   File.Copy(restore?backup:exe,temp);
   if(!restore){
    // Only the scene flag. Leave the separate pause and video paths intact.
    using(var file=File.Open(temp,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
     file.Position=FlagOffset;
     if(file.ReadByte()!=1)throw new IOException("Неизвестный формат EXE.");
     file.Position=FlagOffset;
     file.WriteByte(0);
    }
    if(!File.Exists(backup))File.Copy(exe,backup);
    if(Patch.Hash(backup)!=Original)throw new IOException("Ошибка резервной копии.");
   }
   string expected=restore?Original:Wide;
   if(Patch.Hash(temp)!=expected||Patch.Hash(exe)!=current)throw new IOException("Файлы изменились во время проверки.");
   Closed();
   File.Replace(temp,exe,rollback);
   try{
    if(Patch.Hash(exe)!=expected)throw new IOException("Ошибка проверки EXE.");
   }catch{File.Replace(rollback,exe,null);throw;}
   File.Delete(rollback);
   if(restore)File.Delete(backup);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
}
