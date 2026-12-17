using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

public static partial class QingyuArt
{
    static void FishingGear(Transform root)
    {
        var dock=new Surface();
        var crates=new[]{0x20635c,0x304f6a,0x9f6a36,0x6c3b32,0x728079};
        void Crate(Vector3 p,int k){
            int c=crates[k%crates.Length];
            dock.finish=Enamel;
            dock.Block(p+V(0,.023f,0),V(.653f,.045f,.481f),c);
            foreach(int s in new[]{-1,1}){
                dock.Block(p+V(.305f*s,.142f,0),V(.044f,.246f,.441f),c);
                for(int j=0;j<4;j++)
                    dock.Block(p+V(0,.055f+.062f*j,.214f*s),V(.628f,.045f,.03f),c);
                for(int j=-3;j<4;j++)
                    dock.Block(p+V(j*.092f,.142f,.236f*s),V(.017f,.237f,.031f),c);
            }
            dock.finish=Rubber;
            dock.Block(p+V(0,.194f,.256f),V(.172f,.05f,.018f),0x272621);
        }
        foreach(var p in new[]{V(4.33f,.55f,-2.961f),V(8.622f,.55f,-2.93f),
            V(-8.791f,.55f,-2.88f),V(-11.87f,.55f,-2.49f),V(-4.87f,.55f,-2.857f),
            V(22.08f,.55f,-2.455f),V(1.885f,.55f,-9.26f),V(-1.891f,.55f,-14.6f)}) {
            int n=dice.Next(2,5);
            for(int j=0;j<n;j++)Crate(p+V(0,.264f*j,0),dice.Next(5));
            Hull(root,p+V(0,.132f*n,0),V(.666f,.264f*n,.469f));
        }
        // Steel fish cages, marker buoys and a worn sorting bench.
        dock.finish=Timber;
        dock.Block(V(11.46f,1.391f,-2.52f),V(2.32f,.113f,.821f),0xa9a59e);
        Hull(root,V(11.46f,.985f,-2.52f),V(2.327f,.87f,.821f));
        foreach(int s in new[]{-1,1})foreach(int t in new[]{-1,1})
            dock.Block(V(11.46f+s*1.023f,.967f,-2.52f+.32f*t),V(.106f,.841f,.109f),0xb39f7b);
        Crate(V(10.793f,1.447f,-2.5f),2);
        dock.finish=Steel;
        for(int a=0;a<3;a++){
            var at=V(15+a*.884f,.55f,-2.244f);
            Hull(root,at+V(0,.259f,0),V(.713f,.519f,.721f));
            for(int i=0;i<18;i++) {
                Vector3 P(int j,int y)=>at+Quaternion.Euler(0,20*j+y*7,0)*V(.375f-.014f*y,y*.092f,0);
                for(int j=0;j<6;j++){
                    dock.Tube(P(i,j),P(i+1,j),.007f,0x798078,4);
                    if(j==5)continue;
                    dock.Tube(P(i,j),P(i,j+1),.005f,0x557360,4);
                }
            }
        }
        dock.Put(G("PottingBench",root),paint);
        for(int row=0;row<4;row++) {
            var m=new Surface(Rubber);
            Vector3 line=V(-112+3*row,0,87+row*12.71f);
            for(int j=0;j<14;j++){
                var p=line+V(j*3.72f,.016f,-j*.56f);
                m.finish=Rubber;
                m.Cone(p-V(0,.179f,0),.19f,.106f,.226f,j%4==0?0xad411d:0x312e28,10);
                m.Cone(p,.196f,.226f,.073f,j%4==0?0xc45020:0x434445,10);
                m.finish=Canvas;
                if(j>0)m.Cord(p,p+V(-3.72f,0,.56f),.024f,.052f,0x635444,4,4);
                if(j!=0&&j!=13)continue;
                m.finish=Timber;
                m.Cone(p,1.92f,.033f,.024f,0xaf9b5b);
                m.finish=Canvas;
                m.Block(p+V(.224f,1.775f,0),V(.421f,.278f,.042f),0xa7311d,9,8);
            }
            m.Put(G("Kelp_"+row,root),paint);
        }
    }
}
