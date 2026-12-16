using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Diagnostics;
using Microsoft.Win32;
using System.Collections.Generic;

public class Window : Form {
 public TextBox folder=new TextBox();
 public CheckBox text=new CheckBox(), audio=new CheckBox(), fix=new CheckBox();
 public ComboBox profile=new ComboBox();
 Label status=new Label(), mode=new Label();
 Button apply=new Button(), restore=new Button();
 bool busy;
 Color gold=Color.FromArgb(239,197,122);
 T Place<T>(T c,string s,int x,int y,int w,int h) where T:Control {
  c.SetBounds(x,y,w,h);c.Text=s;Controls.Add(c);return c;
 }
 Button ButtonAt(Button b,string title,int x,int y,int w) {
  Place(b,title,x,y,w,38);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderColor=gold;b.ForeColor=gold;return b;
 }
 static string FindGame(){
  var dirs=new List<string>();
  string steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath","") as string;
  if(!String.IsNullOrEmpty(steam)){
   dirs.Add(steam);
   try{foreach(string line in File.ReadLines(Path.Combine(steam,@"steamapps\libraryfolders.vdf"))){
    var a=line.Split('"');
    if(a.Length>3&&a[1]=="path")dirs.Add(a[3].Replace(@"\\",@"\"));
   }}catch(IOException){}
  }
  foreach(var d in dirs){
   string p=Path.Combine(d,@"steamapps\common\BioShock 2 Remastered");
   if(File.Exists(Path.Combine(p,Patch.Exe)))return p;
  }
  return "";
 }
 void UpdateMode(){
  string path=folder.Text.Trim().Trim('"');
  bool ru=Patch.Installed(path);
  text.Enabled=audio.Enabled=!ru;
  text.Checked=audio.Checked=!ru;
  mode.Text=ru?"Русификатор найден. Доступны только исправления.":"Для перевода потребуется локальный пакет BioShock2-Legacy-RU.exe.";
  restore.Enabled=File.Exists(Path.Combine(path,@"Meehrica-BS2-0.1-FOV\changes.txt"))||File.Exists(Path.Combine(path,@"Meehrica-BS2-0.1\changes.txt"));
 }
 public Window(){
  Text="BioShock 2: Legacy Edition • Meehrica";
  Font=new Font("Segoe UI",10);ClientSize=new Size(710,598);
  BackColor=Color.FromArgb(9,35,41);ForeColor=Color.FromArgb(230,239,231);
  FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  var title=Place(new Label(),"BIOSHOCK  2",26,15,365,48);
  title.Font=new Font("Georgia",24,FontStyle.Bold);title.ForeColor=gold;
  Place(new Label(),"LEGACY EDITION     /     0.2.0  BETA",420,30,270,30).ForeColor=gold;
  Place(new Label(),"Папка игры в Steam",30,79,620,25);
  Place(folder,FindGame(),30,109,532,32);
  ButtonAt(new Button(),"Обзор…",573,103,107).Click+=delegate{
   using(var d=new FolderBrowserDialog{ShowNewFolderButton=false,SelectedPath=folder.Text})
    if(d.ShowDialog()==DialogResult.OK)folder.Text=d.SelectedPath;
  };
  Place(mode,"",30,150,650,32).ForeColor=gold;
  Place(text,"Русский текст и шрифт",30,188,300,32);
  Place(audio,"Озвучка и ролики",349,188,305,32);
  Place(fix,"Фикс разрешения • стрелка цели",30,231,300,35).Checked=true;
  Place(profile,"",349,234,331,33).DropDownStyle=ComboBoxStyle.DropDownList;
  profile.Items.AddRange(new[]{"Выберите формат экрана","21:9   ·   2560×1080 / 3440×1440 / 3840×1600","32:9   ·   5120×1440 / 3840×1080"});
  var bounds=Screen.PrimaryScreen.Bounds;
  int f=Patch.Fov(bounds.Width,bounds.Height);
  profile.SelectedIndex=f==75?1:f==98?2:0;
  fix.CheckedChanged+=delegate{profile.Enabled=fix.Checked;};
  Place(new Label(),"Тестовый режим. Угол обзора применяется при движении вперёд с клавиатуры.\nЕсли V свободна, её можно нажать для повторной проверки.",30,281,650,55);
  Place(new Label(),"КАТСЦЕНЫ НА ДВИЖКЕ   /   отдельный фикс",30,338,640,26).ForeColor=gold;
  Place(new Label(),"Можно применить поверх 0.1.0. Меняет EXE игры.",30,369,650,26);
  ButtonAt(new Button(),"Убрать боковые полосы",30,399,305).Click+=delegate{ChangeScenes(false);};
  ButtonAt(new Button(),"Вернуть полосы",349,399,331).Click+=delegate{ChangeScenes(true);};
  Place(status,"Закройте игру перед установкой.",30,446,650,45).ForeColor=gold;
  ButtonAt(restore,"Откат перевода / FOV",30,499,218).Click+=delegate{Start(true);};
  ButtonAt(apply,"Установить",462,499,218).Click+=delegate{Start(false);};
  apply.BackColor=gold;apply.ForeColor=BackColor;
  var author=Place(new LinkLabel(),"Meehrica",30,559,92,27);
  author.LinkColor=gold;author.LinkClicked+=delegate{Process.Start(new ProcessStartInfo("https://steamcommunity.com/id/meehrica/"){UseShellExecute=true});};
  Place(new Label(),"Текст — ZoG Forum Team     /     Озвучка — Siberian Studio",125,559,560,27);
  folder.TextChanged+=delegate{UpdateMode();};
  UpdateMode();
  FormClosing+=delegate(object s,FormClosingEventArgs e){e.Cancel=busy;};
 }
 async void ChangeScenes(bool undo){
  string root=folder.Text.Trim().Trim('"');
  if(!Path.IsPathRooted(root)){status.Text="Выберите папку игры.";return;}
  if(!undo&&MessageBox.Show(this,"Изменить EXE игры? Оригинал будет сохранён. Цифровая подпись изменённого файла потеряет силу. Если игра не запустится, нажмите «Вернуть полосы».","Тестовый фикс катсцен",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
  busy=true;Enabled=false;
  try{
   status.Text="Проверка EXE…";
   await Task.Run(()=>Scenes.Set(root,undo));
   status.Text=undo?"Оригинальный EXE восстановлен.":"Фикс сцен установлен. Запустите игру через Steam.";
  }catch(Exception e){status.Text="Проверьте состояние игры.";MessageBox.Show(this,e.Message,Text);}
  finally{Enabled=true;busy=false;}
 }
 async void Start(bool undo){
  string root=folder.Text.Trim().Trim('"');
  if(!Path.IsPathRooted(root)){status.Text="Укажите полный путь к игре.";return;}
  bool t=text.Checked,a=audio.Checked;
  int f=profile.SelectedIndex==1?75:profile.SelectedIndex==2?98:0;
  if(!undo&&fix.Checked&&f==0){status.Text="Выберите профиль монитора или снимите галочку фикса.";return;}
  if(!fix.Checked)f=0;
  string pack=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Patch.Pack);
  if(!undo&&(t||a)&&!File.Exists(pack)){
   using(var d=new OpenFileDialog{Title="Выберите прежний пакет русификатора",Filter="Пакет перевода|*.exe",FileName=Patch.Pack}){
    if(d.ShowDialog()!=DialogResult.OK)return;pack=d.FileName;
   }
  }
  if(undo&&MessageBox.Show("Отменить изменения этой версии установщика?","Откат",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
  busy=true;Enabled=false;
  try{
   status.Text="Проверка файлов…";
   await Task.Run(()=>Patch.Run(root,Patch.Ini,t,a,f,pack,undo,s=>BeginInvoke(new Action(()=>status.Text=s))));
   status.Text=undo?"Оригиналы восстановлены.":"Готово. Запустите игру и проверьте стрелку при движении.";
  }catch(Exception e){status.Text="Операция остановлена.";MessageBox.Show(this,e.Message,Text);}
  finally{Enabled=true;busy=false;UpdateMode();}
 }
 [STAThread] public static void Main(){Application.EnableVisualStyles();Application.Run(new Window());}
}
