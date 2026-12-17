using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

static class Resources {
    static Bitmap Art(string src,string token){
        string key=token+".src=\"data:image/png;base64,";
        int first=src.IndexOf(key,StringComparison.Ordinal);
        if(first<0)throw new InvalidDataException("Missing art: "+token);
        first+=key.Length;
        int last=src.IndexOf('"',first);
        using(var data=new MemoryStream(Convert.FromBase64String(src.Substring(first,last-first))))
        using(var img=Image.FromStream(data))return new Bitmap(img);
    }
    static void Main(){
        string src=File.ReadAllText("obj/KingSchmick.html");
        using(var city=Art(src,"cityAsset"))
        using(var banner=new Bitmap(1068,280)){
            using(var g=Graphics.FromImage(banner)){
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                int h=city.Width*280/1068;
                g.DrawImage(city,new Rectangle(0,0,1068,280),0,(city.Height-h)/3,city.Width,h,GraphicsUnit.Pixel);
            }
            banner.Save("obj/Banner.png",ImageFormat.Png);
        }
        using(var hero=Art(src,"heroAsset"))
        using(var output=new BinaryWriter(File.Create("obj/Game.ico"))){
            int[] sizes={16,32,48,64,128,256};
            output.Write((ushort)0);output.Write((ushort)1);output.Write((ushort)sizes.Length);
            int offset=6+16*sizes.Length;
            using(var images=new MemoryStream()){
                foreach(int size in sizes){
                    using(var icon=new Bitmap(size,size))
                    using(var buffer=new MemoryStream()){
                        using(var g=Graphics.FromImage(icon)){
                            g.Clear(Color.FromArgb(19,20,40));
                            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                            double scale=(double)size/Math.Max(hero.Width,hero.Height);
                            int w=(int)(hero.Width*scale),h=(int)(hero.Height*scale);
                            g.DrawImage(hero,(size-w)/2,(size-h)/2,w,h);
                        }
                        icon.Save(buffer,ImageFormat.Png);
                        output.Write((byte)size);output.Write((byte)size);output.Write((ushort)0);
                        output.Write((ushort)1);output.Write((ushort)32);output.Write((int)buffer.Length);output.Write(offset);
                        offset+=(int)buffer.Length;buffer.WriteTo(images);
                    }
                }
                output.Write(images.ToArray());
            }
        }
    }
}
