Add-Type -AssemblyName System.Drawing
$img=[Drawing.Image]::FromFile("$pwd\Icon.png")
$sizes=16,20,24,28,32,36,40,42,44,48,56,64,96,128,256
$bin=[IO.BinaryWriter]::new([IO.File]::Create("$pwd\cat.ico"))
$bin.Write([uint16]0);$bin.Write([uint16]1);$bin.Write([uint16]$sizes.Count)
$pos=6+16*$sizes.Count
$all=[Collections.Generic.List[byte[]]]::new()
foreach($s in $sizes){
$b=[Drawing.Bitmap]::new($s,$s);$g=[Drawing.Graphics]::FromImage($b);$g.InterpolationMode='HighQualityBicubic';$g.PixelOffsetMode='HighQuality';$g.DrawImage($img,[Drawing.Rectangle]::new(0,0,$s,$s),0,0,$img.Width,$img.Height,[Drawing.GraphicsUnit]::Pixel);$g.Dispose()
$mem=[IO.MemoryStream]::new();$b.Save($mem,[Drawing.Imaging.ImageFormat]::Png);$all.Add($mem.ToArray())
$bin.Write([byte]($s%256));$bin.Write([byte]($s%256));$bin.Write([uint16]0);$bin.Write([uint16]1);$bin.Write([uint16]32);$bin.Write([int]$mem.Length);$bin.Write([int]$pos);$pos+=$mem.Length
$b.Dispose();$mem.Dispose()
}
foreach($a in $all){$bin.Write($a)};$bin.Close();$img.Dispose()


