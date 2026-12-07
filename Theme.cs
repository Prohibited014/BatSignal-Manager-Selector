using System.Runtime.InteropServices;
sealed partial class Manager {
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 void DarkTitle(Form f){int v=1;try{DwmSetWindowAttribute(f.Handle,20,ref v,4);}catch{}}
 void Theme(Control c){if(c is TextBox or ComboBox){c.BackColor=panel;c.ForeColor=ink;if(c is ComboBox cb)cb.FlatStyle=FlatStyle.Flat;}foreach(Control child in c.Controls)Theme(child);}
}
sealed partial class Manager {
 sealed class SignalMenuColors:ProfessionalColorTable {
  static readonly Color Dark=Color.FromArgb(16,28,40), Hover=Color.FromArgb(35,64,82), Edge=Color.FromArgb(73,121,142);
  public override Color ToolStripDropDownBackground=>Dark;
  public override Color ImageMarginGradientBegin=>Dark;
  public override Color ImageMarginGradientMiddle=>Dark;
  public override Color ImageMarginGradientEnd=>Dark;
  public override Color MenuItemSelected=>Hover;
  public override Color MenuItemBorder=>Edge;
  public override Color MenuBorder=>Edge;
 }
 sealed class SignalMenuRenderer:ToolStripProfessionalRenderer {public SignalMenuRenderer():base(new SignalMenuColors()){RoundedEdges=false;}}
 Bitmap MenuIcon(string label){var b=new Bitmap(20,20);using var g=Graphics.FromImage(b);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using var p=new Pen(label=="Remove"?Color.LightCoral:cyan,1.8f);p.StartCap=p.EndCap=System.Drawing.Drawing2D.LineCap.Round;switch(label){case "Rename":g.DrawLines(p,new Point[]{new(4,15),new(5,11),new(14,2),new(18,6),new(9,15),new(4,15)});break;case "Set category":case "Clear category":g.DrawLines(p,new Point[]{new(2,16),new(2,4),new(8,4),new(10,7),new(18,7),new(18,16),new(2,16)});g.DrawLine(p,7,11,13,11);if(label=="Set category")g.DrawLine(p,10,8,10,14);break;case "Enable":g.DrawEllipse(p,2,2,16,16);g.DrawLines(p,new Point[]{new(5,10),new(9,14),new(15,6)});break;case "Disable":g.DrawEllipse(p,2,2,16,16);g.DrawLine(p,5,5,15,15);break;default:g.DrawRectangle(p,5,6,10,12);g.DrawLine(p,3,5,17,5);g.DrawLine(p,8,2,12,2);g.DrawLine(p,8,9,8,15);g.DrawLine(p,12,9,12,15);break;}return b;}
 bool Notice(string title,string message,bool confirm=false){using var w=new Form{Text=title,Size=new Size(520,230),MinimumSize=new Size(400,180),BackColor=bg,ForeColor=ink,StartPosition=FormStartPosition.CenterParent,Icon=Icon};var text=new TextBox{Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=bg,ForeColor=ink,Dock=DockStyle.Fill,Text=message,ScrollBars=ScrollBars.Vertical};var bar=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=48,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(6)};var yes=Button(confirm?"Recover / Enable":"OK",()=>{w.DialogResult=DialogResult.Yes;w.Close();});bar.Controls.Add(yes);if(confirm){var no=Button("Cancel",()=>{w.DialogResult=DialogResult.No;w.Close();});bar.Controls.Add(no);w.CancelButton=no;}w.Controls.Add(text);w.Controls.Add(bar);w.Shown+=(_,_)=>DarkTitle(w);return w.ShowDialog(this)==DialogResult.Yes;}
}
