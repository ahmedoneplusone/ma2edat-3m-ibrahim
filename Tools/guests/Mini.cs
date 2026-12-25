using System; using System.Collections.Generic; using System.IO;
namespace UnityEngine {
 public struct Vector2 { public float x,y; public Vector2(float a,float b){x=a;y=b;} public static Vector2 zero=>new Vector2(0,0);
  public static Vector2 operator+(Vector2 a,Vector2 b)=>new Vector2(a.x+b.x,a.y+b.y); public static Vector2 operator-(Vector2 a,Vector2 b)=>new Vector2(a.x-b.x,a.y-b.y);
  public static Vector2 operator*(Vector2 a,float f)=>new Vector2(a.x*f,a.y*f); public static Vector2 operator/(Vector2 a,float f)=>new Vector2(a.x/f,a.y/f);
  public static Vector2 Lerp(Vector2 a,Vector2 b,float t){t=Mathf.Clamp01(t);return a+(b-a)*t;} public float magnitude=>MathF.Sqrt(x*x+y*y); public float sqrMagnitude=>x*x+y*y;
  public Vector2 normalized{get{float m=magnitude;return m>1e-5f?this/m:zero;}} public static float Dot(Vector2 a,Vector2 b)=>a.x*b.x+a.y*b.y; }
 public struct Color32 { public byte r,g,b,a; public Color32(byte R,byte G,byte B,byte A){r=R;g=G;b=B;a=A;}
  public static Color32 Lerp(Color32 a,Color32 b,float t){t=Mathf.Clamp01(t);return new Color32((byte)(a.r+(b.r-a.r)*t),(byte)(a.g+(b.g-a.g)*t),(byte)(a.b+(b.b-a.b)*t),(byte)(a.a+(b.a-a.a)*t));} }
 public struct RectInt { public int x,y,width,height; public RectInt(int a,int b,int c,int d){x=a;y=b;width=c;height=d;} public int xMin=>x; public int yMin=>y; public int xMax=>x+width; public int yMax=>y+height; }
 public struct Rect { public Rect(float a,float b,float c,float d){} }
 public static class Mathf { public static int NextPowerOfTwo(int v){int p=1;while(p<v)p<<=1;return p;} public const float PI=MathF.PI, Epsilon=1e-45f; public const float Infinity=float.PositiveInfinity; public const float Rad2Deg=180f/PI, Deg2Rad=PI/180f;
  public static float Sin(float a)=>MathF.Sin(a); public static float Cos(float a)=>MathF.Cos(a); public static float Sqrt(float a)=>MathF.Sqrt(a); public static float Abs(float a)=>MathF.Abs(a); public static int Abs(int a)=>Math.Abs(a);
  public static float Min(float a,float b)=>MathF.Min(a,b); public static float Max(float a,float b)=>MathF.Max(a,b); public static float Max(params float[] v){float m=v[0];foreach(var x in v)m=MathF.Max(m,x);return m;} public static float Min(params float[] v){float m=v[0];foreach(var x in v)m=MathF.Min(m,x);return m;}
  public static int Min(int a,int b)=>Math.Min(a,b); public static int Max(int a,int b)=>Math.Max(a,b); public static float Clamp(float v,float a,float b)=>v<a?a:v>b?b:v; public static int Clamp(int v,int a,int b)=>v<a?a:v>b?b:v; public static float Clamp01(float v)=>Clamp(v,0,1);
  public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t); public static int RoundToInt(float a)=>(int)MathF.Round(a); public static int FloorToInt(float a)=>(int)MathF.Floor(a); public static int CeilToInt(float a)=>(int)MathF.Ceiling(a); public static float Floor(float a)=>MathF.Floor(a); public static float Ceil(float a)=>MathF.Ceiling(a);public static float Round(float a)=>MathF.Round(a);
  public static float Sign(float a)=>a>=0?1:-1; public static float Repeat(float t,float l)=>Clamp(t-MathF.Floor(t/l)*l,0,l); public static bool Approximately(float a,float b)=>MathF.Abs(a-b)<1e-5f; public static float Pow(float a,float b)=>MathF.Pow(a,b); public static float Exp(float a)=>MathF.Exp(a); public static float Atan2(float a,float b)=>MathF.Atan2(a,b);
  public static float SmoothStep(float a,float b,float t){t=Clamp01(t);t=t*t*(3-2*t);return a+(b-a)*t;} public static float InverseLerp(float a,float b,float v)=>Clamp01((v-a)/(b-a)); }
 public static class Random { static System.Random r=new System.Random(1); public static void InitState(int s){r=new System.Random(s);} public static float value=>(float)r.NextDouble(); public static int Range(int a,int b)=>b<=a?a:r.Next(a,b); public static float Range(float a,float b)=>a+(b-a)*value; }
 public static class PlayerPrefs { static Dictionary<string,int> d=new Dictionary<string,int>(); public static int GetInt(string k,int v=0)=>d.TryGetValue(k,out var x)?x:v; public static void SetInt(string k,int v)=>d[k]=v; public static void Save(){} public static void DeleteAll()=>d.Clear(); }
 public enum TextureFormat{RGBA32} public enum FilterMode{Bilinear} public enum TextureWrapMode{Clamp}
 public enum RenderTextureFormat{ARGB32} public enum RenderTextureReadWrite{sRGB}
 public static class Application { public static bool isPlaying=true; }
 public class Object { public static void DestroyImmediate(Object o){} public string name; public static void Destroy(Object o){} }
 public class Texture2D:Object { public int width,height; public Color32[] px; public FilterMode filterMode; public TextureWrapMode wrapMode; public Texture2D(int w,int h,TextureFormat f,bool m){width=w;height=h;px=new Color32[w*h];}
  public void SetPixels32(Color32[] p){px=(Color32[])p.Clone();} public Color32[] GetPixels32()=>(Color32[])px.Clone(); public void Apply(bool a,bool b){} public void ReadPixels(Rect r,int a,int b){Array.Copy(RenderTexture.active.src.px,px,px.Length);} }
 public class RenderTexture:Object { public Texture2D src; public static RenderTexture active; public static RenderTexture GetTemporary(int w,int h,int d,RenderTextureFormat f,RenderTextureReadWrite r)=>new RenderTexture(); public static void ReleaseTemporary(RenderTexture r){} }
 public static class Graphics { public static void Blit(Texture2D t,RenderTexture r){r.src=t;} }
 public class Sprite:Object { public Texture2D texture; }
 public static class Resources { public static T Load<T>(string p) where T:class=>null; }
 public static class Debug { public static void Log(object o){} public static void LogWarning(object o){Console.WriteLine(o);} public static void LogException(Exception e){Console.WriteLine(e);} }
}
namespace Maeda {
 using UnityEngine;
 public class Game { public static Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
  // raw RGBA written by the caller: int w, int h, pixels top row first
  public static Sprite Load(string p){ if(cache.TryGetValue(p,out var s))return s; string f="raw/"+p.Replace('/','_')+".rgba"; if(!File.Exists(f))return cache[p]=null; var b=File.ReadAllBytes(f); int w=BitConverter.ToInt32(b,0),h=BitConverter.ToInt32(b,4); var t=new Texture2D(w,h,TextureFormat.RGBA32,false); for(int y=0;y<h;y++)for(int x=0;x<w;x++){int i=8+(y*w+x)*4;t.px[(h-1-y)*w+x]=new Color32(b[i],b[i+1],b[i+2],b[i+3]);} return cache[p]=new Sprite{texture=t}; } }
 public static class CloudSave { public enum Rule{Latest,Max} public static void Touch(){} public static void Track(string k,Rule r){} }
 public static class Save { public static int TotalStars=0,Coins=0,Unlocked=56; }
}
