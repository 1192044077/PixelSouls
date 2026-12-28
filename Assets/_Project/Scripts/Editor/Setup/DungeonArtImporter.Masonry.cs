using System;
using UnityEngine;

namespace PixelSoul.Editor.Setup
{
    internal sealed partial class DungeonArtImporter
    {
        private void Arcade(int y,Texture2D source)
        {
            // A continuous masonry spandrel above the round-headed openings.
            for(int x=0;x<width;x++)
            {
                int d=Math.Abs((x+48)%288-144);
                int h=d<112 ? 117+(int)Math.Sqrt(112*112-d*d) : 0;
                bool upper=y>200;
                bool blocked=Math.Abs(x-384)<113 || Math.Abs(x-1536)<113;
                if (blocked || upper) h=0;
                int top=upper ? 448 : 320;
                Box(x,y+h,1,top-h,13);
                for(int j=h;j<top;j++)
                {
                    if(j%16==0 || (x+(j/16%2)*20)%40==0) Dot(x,y+j,14);
                    else if(j%16==15 && R(5)>1) Dot(x,y+j,12);
                }
            }
            for(int cx=96;cx<width+96;cx+=288)
            {
                Ring(cx,y+117,112,139,17);
                if(y>200)
                {
                    for(int n=-1;n<=1;n++) Lancet(cx+57*n,y+88,n==0?108:84);
                    Beam(cx-144,y+252,cx-52,y+335,10,14);
                    Beam(cx+144,y+252,cx+52,y+335,10,14);
                    Box(cx-144,y+334,288,15,14);
                    Box(cx-144,y+336,288,2,11);
                }
                for(int sign=-1;sign<=1;sign+=2)
                {
                    int x=cx+sign*109;
                    Box(x-4,y,9,119,14);
                    Box(x-2,y,4,119,11);
                    Box(x-6,y+114,13,6,12);
                    Box(x-7,y+119,15,2,17);
                }
                // Individual hanging chain links with a sagging diagonal run.
                if(y<200 && cx!=384 && cx!=1536 && cx!=672)
                for(int j=0;j<44;j++)
                {
                    int x=cx-109+j*5;
                    int h=y+197-(int)(38*Math.Sin(j*.073));
                    if(j<6 || j>37) continue;
                    Box(x,h,6,3,13); Box(x+1,h+1,3,1,11);
                    if(j%2==0) Box(x+1,h+2,2,1,18);
                }
                for(int j=0;j<12+cx%7;j++)
                {
                    int d=R(205)-102;
                    int h=y+117+(int)Math.Sqrt(112*112-d*d);
                    Ivy(cx+d,h,cx==672 && d<0 ? 4+R(13) : 4+R(44));
                }
            }
            for(int x=-48;x<width+48;x+=288)
            {
                Box(x-32,y,64,123,14);
                for(int i=0;i<6;i++)
                {
                    int z=y+20*i;
                    Box(x-27,z+1,54,19,12);
                    Box(x-24,z+1,46,18,13);
                    Box(x-18,z+1,6,17,12);
                    Box(x+15,z+1,6,18,14);
                    Box(x-26,z+18,48,1,11);
                    for(int k=0;k<12;k++) Box(x-26+R(50),z+R(18),R(5),1,12);
                }
                foreach(int z in new[]{y,y+108})
                {
                    Box(x-34,z,68,13,14); Box(x-33,z+7,66,5,11);
                    Box(x-30,z+3,60,4,12); Box(x-32,z+11,62,1,17);
                }
                // Banners alternate with hanging ironwork to break up the repeating piers.
                if ((x+48)%576==0)
                {
                    Stamp(source,80,92,24,73,x-24,y+109,2);
                    for(int dx=-18;dx<=18;dx++)
                    {
                        int length=79+R(11)-Math.Abs(dx);
                        Box(x+dx,y+251-length,1,length,Math.Abs(dx)==16?1:dx%9==0?5:4);
                    }
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        Beam(x,y+235,x+sign*10,y+216,2,0);
                        Beam(x+sign*10,y+216,x,y+199,2,1);
                    }
                    Box(x,y+192,2,45,0); Box(x-5,y+215,12,2,0);
                }
                else
                    for(int j=0;j<10;j++)
                    {
                        Box(x-4,y+244-9*j,9,12,14);
                        Box(x-2,y+246-9*j,5,8,11);
                        Box(x,y+247-9*j,2,6,13);
                    }
                Box(x-29,y+251,58,3,28);
                Box(x-29,y+253,56,1,0);
                for(int side=-1;side<=1;side+=2) Disc(x+side*29,y+252,3,1);
                for(int n=0;n<3;n++) Ivy(x-38+R(76),y+256,10+R(47));
            }
            for(int x=0;x<width;x+=32)
            {
                Box(x,y,32,17,13); Box(x,y+16,31,2,11);
                if(R(7)==1) Stamp(source,112,160,16,32,x,y+16,1);
                for(int i=0;i<8;i++) Box(x+R(31),y,2+R(6),R(10),14);
                for(int i=0;i<4;i++) Beam(x+i,y,x+i+R(11)-5,y+R(15),1,38);
            }
        }

        private void Lancet(int x,int y,int h)
        {
            Ring(x,y+h,16,24,9);
            Box(x-22,y,44,h,14);
            Disc(x,y+h,15,15);
            Box(x-15,y,31,h,15);
            Box(x-15,y,31,h/2,16);
            for(int i=-10;i<=10;i+=10) Box(x+i,y,2,h+12,12);
            for(int i=0;i<h;i+=26) Box(x-16,y+i,32,3,12);
            Box(x-24,y-2,49,6,11);
            Box(x-22,y+3,44,1,17);
        }

        private void Foundation()
        {
            for(int j=0;j<7;j++)
            for(int x=-32+32*(j%2);x<width;x+=64)
            {
                Box(x+1,j*18,62,17,j>3?13:14);
                if(j>4) Box(x+2,j*18+16,55,1,12);
            }
            for(int x=96;x<width;x+=288)
            {
                Box(x-41,0,82,75,14);
                Disc(x,75,41,14);
                Ring(x,75,36,48,11);
                for(int i=-30;i<=30;i+=10) Box(x+i,24,3,74,13);
                for(int j=0;j<12;j++) Ivy(x-61+R(120),128,R(68));
            }
        }

        // Keep the unwalkable ends visibly open: no sill running across the drop.
        private void BrokenGallery()
        {
            for(int x=0;x<width;x++)
            {
                int d=x<512 ? 512-x : x-1599;
                if(d<=0) continue;
                int top=532+Math.Min(d/2,34)+R(6);
                Box(x,448,1,top-448,14);
                if(d%48<5) Box(x,448,1,top-461,13);
            }
            foreach(int x in new[]{512,1599})
            {
                int side=x==512?-1:1;
                for(int i=0;i<7;i++)
                {
                    int u=x+side*(4+i*5);
                    Box(u,449,4,57-i*6,13);
                    Ivy(u,487-i*5,17+R(50));
                }
                // Chipped vertical face below the accented end cap.
                for(int i=0;i<5;i++) Box(x+(side<0?-2:0),450+12*i,3,10,11);
            }
        }

        private void Rubble(int x,int y)
        {
            for(int j=0;j<12;j++)
            {
                int w=4+R(14),h=2+R(8),u=x+R(44);
                Box(u,y,w,h,14); Box(u+1,y+h-1,w-3,2,12);
                Box(u+2,y+h,w/2,1,11);
            }
        }

        private void Ring(int cx,int cy,int inner,int outer,int count)
        {
            for(int x=-outer;x<=outer;x++)
            for(int y=0;y<=outer;y++)
            {
                int d=(int)Math.Sqrt(x*x+y*y);
                if(d<inner || d>outer) continue;
                double part=Math.Atan2(y,x)*count/Math.PI;
                bool seam=part%1<.055;
                int c=seam || d==outer || d==inner+5 ? 14 :
                    d==inner || d==outer-3 ? 17 : d<inner+5 ? 11 :
                    d>outer-3 ? 13 : (int)part%3==0 ? 11:12;
                if(!seam && R(46)==0) c=13;
                Dot(cx+x,cy+y,c);
            }
        }

        // Clustered dark moss/ivy vine (2px clusters, avoiding high-contrast 1px bright speckles that shimmer).
        private void Ivy(int x,int y,int length)
        {
            for(int j=0;j<length;j++)
            {
                if (j % 3 == 0) x += R(3) - 1;
                Box(x, y - j, 2, 1, 14);
                if (j % 4 != 0) continue;
                int dx = ((j / 4) & 1) == 0 ? 1 : -1;
                Box(x + dx, y - j - 2, 3, 2, 38);
                if ((j % 8) == 0) Box(x + dx, y - j - 1, 2, 1, 37);
            }
        }

        private void Stone(int variant)
        {
            Begin(64,64);
            Box(0,0,64,64,14);
            for(int j=0;j<4;j++)
            {
                int y=j*16;
                for(int x=j%2==0?-16:0;x<64;x+=32)
                {
                    int c=j==3?11:j==2?12:13;
                    Box(x+1,y+1,30,14,c);
                    Box(x+2,y+14,28,1,j==3?18:j==2?11:12);
                    Box(x+1,y+3,1,10,j==3?17:12);
                    Box(x+27,y+2,4,4,j>=2?13:14);
                    for(int n=0;n<10;n++) Box(x+3+R(23),y+3+R(10),1+R(4),1,j>1?12:14);
                    if(R(3)==0) Beam(x+9,y+13,x+15,y+8,1,14);
                }
            }
            Box(0,61,64,3,18); Box(0,63,64,1,21);
            int joint=9+variant*13;
            Box(joint,59,2,5,12);
            for(int i=0;i<19;i++) Box(R(64),57+R(6),R(5),1,17);
            if(variant==1)
            {
                for(int i=0;i<2;i++)
                {
                    int mx = 10 + i * 26 + R(6);
                    Box(mx, 56, 8, 4, 38);
                    Box(mx + 1, 58, 5, 2, 37);
                    Box(mx + 2, 52, 4, 4, 38);
                }
            }
        }

        private void Bridge(int w)
        {
            Begin(w,64);
            for(int side=0;side<=1;side++)
            {
                int a=side==0?12:w-17, b=side==0?49:w-54;
                Beam(a,17,b,53,6,14); Beam(a+1,20,b,54,3,7);
                Box(a,13,7,44,14); Box(a+1,14,4,40,2);
                Box(a+2,14,2,40,7); Box(a-1,19,9,4,12);
            }
            for(int j=0;j<w;j++)
            {
                int v=42-(int)(13*Math.Sin(j*Math.PI/w));
                Box(j,v,1,2,7);
                if(j%6==0) Dot(j,v+1,1);
            }
            Box(0,47,w,17,14); Box(2,49,w-4,6,7);
            for(int x=0;x<w;x+=18)
            {
                Box(x,56,17,8,2); Box(x,62,17,2,0); Box(x+1,63,14,1,24);
                Box(x+2,59,R(13),1,1); Box(x+2,57,2,2,7);
                Box(x+2,51,R(13),1,2);
            }
            foreach(int x in new[]{1,w-10})
            {
                Box(x,46,9,18,11); Box(x+1,48,7,14,18); Box(x+2,49,5,9,12);
                Box(x,62,9,2,21); Box(x+3,52,2,2,0);
            }
        }

        private void Stair()
        {
            Begin(160,224);
            Box(12,0,136,122,14); Disc(80,122,68,14);
            Ring(80,122,51,68,13);
            for(int i=0;i<10;i++)
            {
                Box(30+3*i,i*7,100-i*6,6,13);
                Box(30+3*i,i*7+5,100-i*6,1,i<6?17:11);
                Box(30+3*i,i*7+3,12,2,38);
            }
            for(int x=44;x<=116;x+=12) Box(x,70,3,74,13);
            for(int s=-1;s<=1;s+=2)
            {
                int x=80+s*60;
                for(int j=0;j<7;j++)
                {
                    Box(x-8,17*j,17,16,11); Box(x-8,17*j+15,16,1,17);
                    Box(x-4,17*j,9,15,12);
                }
                Box(x-12,114,24,9,11); Box(x-12,121,24,2,18);
                Beam(80,163,80+s*12,145,2,37); Beam(80+s*12,145,80,127,2,37);
                Ivy(x,153,46);
            }
            Beam(80,158,80,135,2,19);
            Box(75,145,12,2,19);
            Disc(80,146,3,20);
        }

        private void Flame(int phase)
        {
            Begin(36,60);
            Box(15,0,6,25,14); Box(17,2,2,20,2);
            for(int i=0;i<10;i++) Box(13-i,13+i,10+2*i,1,11);
            Box(4,21,28,2,0);
            for(int i=0;i<5;i++) Box(9+4*i,18,2,3,2);
            for(int j=0;j<3;j++)
            {
                int h=28-j*7, r=9-j*3;
                for(int i=0;i<h;i++)
                {
                    int dx=(int)(Math.Sin(i*.29+phase*1.57f)*i*.23f);
                    int w=1+r*(h-i)/h;
                    Box(18+dx-w,23+i,2*w,1,j==0?2:j==1?0:20);
                }
            }
            Dot(10+phase*4,53+phase,0); Box(23-phase*2,44+phase,2,2,21);
        }
    }
}
