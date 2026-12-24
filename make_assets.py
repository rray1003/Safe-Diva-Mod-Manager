"""Optional resource generator. Run from repository root with Python 3 and Pillow."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
assets = Path("dmm/DivaModManager/Assets")
ink, mint, white = "#112237", "#5CE7C6", "#F4FAFF"
def label(draw, xy, text, size, color):
    font = ImageFont.truetype(str(assets/"AnekLatin-SemiBold.ttf"),size)
    x,y=xy
    a,b,c,d=draw.textbbox((0,0),text,font=font)
    draw.text((x-(a+c)/2,y-(b+d)/2),text,font=font,fill=color)
def emblem():
    im=Image.new("RGBA",(512,512))
    g=ImageDraw.Draw(im)
    g.rounded_rectangle((8,8,504,504),115,ink)
    g.polygon([(256,53),(427,111),(408,294),(366,368),(256,456),(146,368),(104,294),(85,111)],mint)
    g.line([(152,238),(228,314),(360,174)],ink,42,joint="curve")
    return im
badge=emblem()
badge.save(assets/"safe.ico",sizes=[(n,n) for n in (16,20,24,32,40,48,64,128,256)])
for filename,caption in [("preview","MOD LIBRARY"),("preview_enomoto","MOD LIBRARY"),("noimage","NO PREVIEW")]:
    im=Image.new("RGB",(960,540),ink)
    g=ImageDraw.Draw(im)
    for r in range(300,800,46):
        g.ellipse((480-r,260-r,480+r,260+r),outline="#19324A",width=2)
    im.paste(badge.resize((210,210)),(375,74))
    label(g,(480,342),"Safe Diva Mod Manager",70,white)
    label(g,(480,418),caption,26,mint)
    im.save(assets/(filename+".png"))
for name,text in {"GameBanana":"GB","DMA_BLACK":"DMA","mmplus":"M+","dml":"DL","github-mark-white":"GH","gift-solid":"+","caution":"!","fontawesome/discord":"DC","fontawesome/circle-info":"i","fontawesome/times-circle":"×","fontawesome/search":"?"}.items():
    im=Image.new("RGBA",(192,192))
    g=ImageDraw.Draw(im)
    g.rounded_rectangle((4,4,188,188),48,("#FFCC58" if text=="!" else mint))
    if text=="?":
        g.ellipse((38,38,122,122),outline=ink,width=14)
        g.line((112,112,155,155),ink,16)
    else:
        label(g,(96,96),text,150 if len(text)==1 else 157//len(text),ink)
    im.resize((96,96)).save(assets/(name+".png"))
Image.new("RGBA",(1,1)).save(assets/"dummy.png")
frames=[]
for i in range(12):
    im=Image.new("RGB",(128,128),ink)
    ImageDraw.Draw(im).arc((18,18,110,110),30*i,30*i+255,mint,10)
    frames.append(im)
frames[0].save(assets/"load.gif",save_all=True,append_images=frames[1:],duration=80,loop=0)
