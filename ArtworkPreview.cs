using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;

class ArtworkPreview : StarForm {
    readonly CancellationTokenSource cancel=new CancellationTokenSource();
    readonly PictureBox image=new CoverPicture {Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Theme.Surface};
    readonly Label state=new Label {Dock=DockStyle.Fill,ForeColor=Theme.Muted,Padding=new Padding(0,12,0,0)};
    public ArtworkPreview(QuarkDirectoryClient client,QuarkEntry entry,Icon icon,bool ownsClient=false) {
        Icon=icon;Text="拾景 · "+(entry.IsPackage?"壁纸包封面":entry.IsVideo?"视频封面":"图片预览");Size=new Size(1120,750);MinimumSize=new Size(700,500);StartPosition=FormStartPosition.CenterParent;BackColor=Theme.Background;ForeColor=Theme.Text;Font=new Font("Microsoft YaHei UI",10);
        var layout=new TableLayoutPanel {Dock=DockStyle.Fill,Padding=new Padding(24),RowCount=3,ColumnCount=1};layout.RowStyles.Add(new RowStyle(SizeType.Absolute,52));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,48));Controls.Add(layout);
        layout.Controls.Add(new Label {Text=entry.file_name,Font=new Font(Font.FontFamily,15,FontStyle.Bold),Dock=DockStyle.Fill,AutoEllipsis=true},0,0);layout.Controls.Add(image,0,1);layout.Controls.Add(state,0,2);state.Text="正在加载预览图……";
        bool closed=false;
        Shown+=async delegate {
            try {var bitmap=await client.LoadArtworkAsync(entry,cancel.Token);if(closed||IsDisposed){bitmap.Dispose();return;}image.Image=bitmap;state.Text=(entry.IsPackage?"壁纸包封面":entry.IsVideo?"视频封面 · 不播放视频":"图片预览")+"  /  "+bitmap.Width+" × "+bitmap.Height+"  /  预览不下载视频原文件";}
            catch(OperationCanceledException){if(!closed&&!IsDisposed)state.Text="预览加载超时，请关闭后重试。";}
            catch(Exception){if(!closed&&!IsDisposed)state.Text="预览暂不可用。请关闭窗口，刷新目录后重试。";}
            finally {if(ownsClient)client.Dispose();cancel.Dispose();}
        };
        FormClosed+=delegate {closed=true;try{cancel.Cancel();}catch(ObjectDisposedException){}if(image.Image!=null){var old=image.Image;image.Image=null;old.Dispose();}};
    }
}
