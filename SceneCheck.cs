using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
class SceneCheck{
 static void Fail(Action a){try{a();}catch(IOException){return;}throw new Exception("not blocked");}
 [STAThread] static void Main(string[] args){
  string root=Path.GetFullPath("test-copy-210");
  string file=Path.Combine(root,Patch.Exe);
  if(Patch.Hash(file)!=Scenes.Original)throw new Exception("fixture");
  Application.EnableVisualStyles();
  using(var w=new Window()){
   w.Show();Application.DoEvents();
   using(var img=new Bitmap(w.Width,w.Height)){w.DrawToBitmap(img,new Rectangle(0,0,w.Width,w.Height));img.Save("preview.png");}
  }
  string ini=Path.Combine(root,"User.ini"),h=Patch.Hash(ini);
  Patch.Run(root,ini,false,false,75,"",false,s=>{});
  Scenes.Set(root,false);
  Patch.Game(root);
  if(Patch.Hash(file)!=Scenes.Wide||Patch.Hash(Scenes.CopyPath(root))!=Scenes.Original)throw new Exception("patch");
  Fail(()=>Scenes.Set(root,false));
  File.AppendAllText(file,"x");
  string changed=Patch.Hash(file);
  Fail(()=>Scenes.Set(root,true));
  Fail(()=>Scenes.Set(root,false));
  if(Patch.Hash(file)!=changed)throw new Exception("unknown overwritten");
  using(var f=File.OpenWrite(file))f.SetLength(f.Length-1);
  Scenes.Set(root,true);
  if(Patch.Hash(file)!=Scenes.Original||Patch.Hash(ini)==h)throw new Exception("restore");
  Patch.Run(root,ini,false,false,0,"",true,s=>{});
  if(Patch.Hash(ini)!=h)throw new Exception("ini");
  using(var locked=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read))Fail(()=>Scenes.Set(root,false));
  if(Patch.Hash(file)!=Scenes.Original)throw new Exception("lock");
  Scenes.Set(root,false);
  Scenes.Set(root,true);
  Console.WriteLine("Passed: UI, FOV coexistence, install, duplicate, unknown, lock, SHA-256 restore "+Patch.Hash(file));
 }
}
