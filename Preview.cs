using System; using System.Drawing; using System.IO;
public static class Preview {
 public static Bitmap Placeholder() { Bitmap b=new Bitmap(512,512);using(Graphics g=Graphics.FromImage(b)){g.Clear(Color.FromArgb(16,28,40));using(var pen=new Pen(Color.FromArgb(58,119,143),3)){g.DrawEllipse(pen,105,105,302,302);g.DrawLine(pen,256,80,256,432);g.DrawLine(pen,80,256,432,256);}using(var font=new Font("Segoe UI",22,FontStyle.Bold))using(var brush=new SolidBrush(Color.FromArgb(119,218,240))){g.DrawString("ORIGINAL",font,brush,172,205);g.DrawString("GAME SIGNAL",font,brush,142,260);}}return b;}
 public static Bitmap Load(string path,int offset) {
 if(offset<0 || new FileInfo(path).Length>1048576) throw new Exception("Unsupported preview size"); byte[] b=File.ReadAllBytes(path); if(b.Length<offset+131072) throw new Exception("Unsupported texture package");
 Bitmap img=new Bitmap(512,512); int p=offset;
 for(int y=0;y<512;y+=4) for(int x=0;x<512;x+=4){int a=b[p]|b[p+1]<<8,c=b[p+2]|b[p+3]<<8; Color[] q=new Color[4]; q[0]=C(a);q[1]=C(c);q[2]=Mix(q[0],q[1],a>c?2:1,a>c?3:2);q[3]=a>c?Mix(q[1],q[0],2,3):Color.Black; uint bits=BitConverter.ToUInt32(b,p+4);p+=8;for(int j=0;j<16;j++)img.SetPixel(x+j%4,y+j/4,q[(int)((bits>>(2*j))&3)]); } return img;
 } static Color C(int v){return Color.FromArgb(((v>>11)&31)*255/31,((v>>5)&63)*255/63,(v&31)*255/31);} static Color Mix(Color a,Color b,int n,int d){return Color.FromArgb((a.R*n+b.R*(d-n))/d,(a.G*n+b.G*(d-n))/d,(a.B*n+b.B*(d-n))/d);}
}