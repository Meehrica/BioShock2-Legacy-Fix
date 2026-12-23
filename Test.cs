using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Text;
class Test {
 static void Check(bool v,string msg){if(!v)throw new Exception(msg);}
 static void Reject(Action call,string error){try{call();}catch(IOException e){if(e.Message.Contains(error))return;throw;}throw new Exception("Expected rejection "+error);}
 [STAThread] static void Main(){
  Application.EnableVisualStyles();
  string game=@"D:\SteamLibrary\steamapps\common\BioShock 2 Remastered";
  string root=Path.GetFullPath("test-copy-210");
  Directory.CreateDirectory(root);
  string ini=Path.Combine(root,"User.ini"),pc=Path.Combine(root,@"ContentBaked\pc");
  string pack="BioShock2-Legacy-Fix.exe";
  Action<string> info=s=>{};
  File.Copy(Patch.Ini,ini,true);
  string h=Patch.Hash(ini);
  Directory.CreateDirectory(Path.Combine(root,@"Build\Final"));
  File.Copy(Path.Combine(game,Patch.Exe),Path.Combine(root,Patch.Exe),true);
  using(var w=new Window()){
   w.folder.Text=root;w.fix.Checked=true;
   
   w.profile.SelectedIndex=1;
   w.Show();Application.DoEvents();using(var b=new Bitmap(w.Width,w.Height)){w.DrawToBitmap(b,new Rectangle(0,0,w.Width,w.Height));b.Save("preview.png");}
   w.folder.Text=root;
   Check(w.text.Enabled&&w.audio.Enabled&&w.text.Checked&&w.audio.Checked,"clean UI");
  }
  foreach(int[] p in new[]{new[]{2560,1080,75},new[]{3440,1440,75},new[]{3840,1600,75},new[]{5120,1440,98},new[]{1920,1080,0}})Check(Patch.Fov(p[0],p[1])==p[2],"profile");
  foreach(string line in File.ReadAllLines("checks.txt")){
   string[] r=line.Split('|');
   string file=Path.Combine(pc,r[1]);
   Directory.CreateDirectory(Path.GetDirectoryName(file));
   string src=Path.Combine("base",r[1]);
   File.Copy(src,file,true);
   Check(Patch.Hash(file)==r[2],r[1]);
  }
  Console.WriteLine("UI / 101 original hashes OK");
  Action install=()=>Patch.Run(root,ini,false,false,75,"",false,info);
  Action undo=()=>Patch.Run(root,ini,false,false,0,"",true,info);
  Directory.CreateDirectory(Path.Combine(root,Patch.Backup));
  Reject(()=>Patch.Run(root,ini,true,true,75,pack,false,info),"только фикс");
  install();
  Check(File.ReadAllText(ini).Contains("MoveForward | SetForegroundFOV 75"),"forward");
  Reject(install,"уже установлена");
  undo();
  Check(Patch.Hash(ini)==h,"undo ini");
  Directory.Delete(Path.Combine(root,Patch.Backup));
  string target=Path.Combine(pc,"Localizedint.lbf");
  string original=Patch.Hash(target);
  File.AppendAllText(target,"x");
  Reject(()=>Patch.Run(root,ini,true,false,0,pack,false,info),"Отличается");
  File.Copy(Path.Combine("base","Localizedint.lbf"),target,true);
  foreach(int mode in new[]{1,2,3}){
   Patch.Run(root,ini,(mode&1)!=0,(mode&2)!=0,98,pack,false,info);
   Check(File.ReadAllText(ini).Contains("MoveForward | SetForegroundFOV 98"),"profile 98");
   undo();
   Check(Patch.Hash(ini)==h,"ini");
   foreach(string line in File.ReadAllLines("checks.txt")){
    string[] r=line.Split('|');
    Check(Patch.Hash(Path.Combine(pc,r[1]))==r[2],"undo "+r[1]);
   }
   Console.WriteLine("Install + restore "+mode+" OK");
  }
  Patch.Run(root,ini,true,false,0,pack,false,info);
  install();
  undo();
  Check(Patch.Installed(root)&&Patch.Hash(ini)==h,"independent rollback");
  undo();
  File.SetAttributes(target,FileAttributes.ReadOnly);
  try{Patch.Run(root,ini,true,false,75,pack,false,info);throw new Exception("No failure");}catch(UnauthorizedAccessException){}finally{File.SetAttributes(target,FileAttributes.Normal);}
  Check(Patch.Hash(target)==original&&Patch.Hash(ini)==h,"failure restore");
  foreach(string line in File.ReadAllLines("checks.txt")){
   string[] r=line.Split('|');Check(Patch.Hash(Path.Combine(pc,r[1]))==r[2],"failure "+r[1]);
  }
  Console.WriteLine("Rollback SHA256 OK");
 }
}

