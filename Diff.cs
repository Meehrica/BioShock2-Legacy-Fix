using System;
using System.IO;
class Diff {
 static int Key(byte[] a,int i){unchecked{return (int)((BitConverter.ToUInt32(a,i)*2654435761u ^ BitConverter.ToUInt32(a,i+4)*2246822519u)>>8);}}
 static int[] table=new int[1<<24];
 static void Main(string[] args){
 foreach(string row in File.ReadAllLines("checks.txt")){
 var r=row.Split('|');if((args.Length>2&&r[1]!=args[2])||r[3]=="-")continue;
 string p=r[1],outpath="delta/"+p;
 Directory.CreateDirectory(Path.GetDirectoryName(outpath));
 var a=File.ReadAllBytes(Path.Combine(args[0],p));var b=File.ReadAllBytes(Path.Combine(args[1],p));
 Array.Clear(table,0,table.Length);
 for(int i=0;i+8<=a.Length;i+=16)table[Key(a,i)]=i+1;
 using(var w=new BinaryWriter(File.Create(outpath))){
 int s=0;
 for(int i=0;i+8<=b.Length;i++){
 int j=table[Key(b,i)]-1;if(j<0||BitConverter.ToInt64(a,j)!=BitConverter.ToInt64(b,i))continue;
 int l=8;while(i+l<b.Length&&j+l<a.Length&&a[j+l]==b[i+l])l++;
 if(l<20)continue;
 while(i>s&&j>0&&a[j-1]==b[i-1]){i--;j--;l++;}
 if(i>s){w.Write(i-s);w.Write(b,s,i-s);}
 w.Write(-l);w.Write(j);s=i+l;i=s-1;
 }
 if(s<b.Length){w.Write(b.Length-s);w.Write(b,s,b.Length-s);}
 }
 Console.WriteLine(p+" "+new FileInfo(outpath).Length);
 }
 }
}
