using System;
using System.Numerics;
using Reusable.RotationPlayback;
class Program
{
 static int n;
 static void Check(bool ok,string m){if(!ok)throw new Exception(m);}
 static void Run(string name,Action test){test(); n++; Console.WriteLine("PASS "+name);}
 static AngularVelocity W(double x,double y,double z)=>new AngularVelocity(x,y,z);
 static AngularVelocitySegment S(double a,double b,AngularVelocity x,AngularVelocity y)=>new AngularVelocitySegment(a,b,x,y);
 static bool Close(Quaternion a,Quaternion b,float eps=2e-5f)=>Math.Abs(Quaternion.Dot(a,b))>=1-eps;
 static void Main(){
  var z=W(0,0,Math.PI); var x=W(Math.PI,0,0); var zero=W(0,0,0);
  Run("constant axis analytic",()=>{var t=new AngularRotationTimeline(new[]{S(0,1,z,z)},1);Check(Close(t.EvaluateRelative(.5),Quaternion.CreateFromAxisAngle(Vector3.UnitZ,(float)(Math.PI/2))),"mid");Check(Close(t.EvaluateRelative(1),Quaternion.CreateFromAxisAngle(Vector3.UnitZ,(float)Math.PI)),"end");});
  Run("affine speed analytic",()=>{var t=new AngularRotationTimeline(new[]{S(0,1,zero,W(0,0,2*Math.PI))},1);Check(Close(t.EvaluateRelative(.5),Quaternion.CreateFromAxisAngle(Vector3.UnitZ,(float)(Math.PI/4))),"middle");Check(Close(t.EvaluateRelative(1),Quaternion.CreateFromAxisAngle(Vector3.UnitZ,(float)Math.PI)),"end");});
  Run("world-axis order",()=>{var t=new AngularRotationTimeline(new[]{S(0,.5,z,z),S(.5,1,x,x)},1);var q=Quaternion.Multiply(Quaternion.CreateFromAxisAngle(Vector3.UnitX,(float)(Math.PI/2)),Quaternion.CreateFromAxisAngle(Vector3.UnitZ,(float)(Math.PI/2)));Check(Close(t.EvaluateRelative(1),q),"order");});
  Run("gap freezes",()=>{var t=new AngularRotationTimeline(new[]{S(.25,.5,z,z),S(.75,1,z,z)},1);Check(t.EvaluateRelative(.1)==Quaternion.Identity,"before");Check(t.EvaluateRelative(.5)==t.EvaluateRelative(.7),"gap");});
  Run("seek order bit equality",()=>{var t=new AngularRotationTimeline(new[]{S(0,1,z,x)},1);var q=t.EvaluateRelative(.37);for(int i=100;i>=0;i--)t.EvaluateRelative(i/100d);Check(q==t.EvaluateRelative(.37),"mutated by seeks");});
  Run("same timeline at 30/60/144 FPS",()=>{var t=new AngularRotationTimeline(new[]{S(0,1,z,x)},1);var end=t.EvaluateRelative(1);foreach(int fps in new[]{30,60,144}){for(int j=0;j<fps;j++) t.EvaluateRelative(j/(double)fps);Check(t.EvaluateRelative(1)==end,"fps");}});
  Run("no motion cache",()=>{var t=new AngularRotationTimeline(new[]{S(0,100,zero,zero)},100);Check(t.KnotCount==1&&t.EvaluateRelative(99)==Quaternion.Identity,"static");});
  Run("empty timeline",()=>{var t=new AngularRotationTimeline(new AngularVelocitySegment[0],10);Check(t.EvaluateRelative(10)==Quaternion.Identity,"empty");});
  Run("initial rotation anchor",()=>{var t=new AngularRotationTimeline(new[]{S(0,1,z,z)},1);var anchor=Quaternion.CreateFromAxisAngle(Vector3.UnitY,.2f);Check(Close(t.Evaluate(1,anchor),Quaternion.Multiply(t.EvaluateRelative(1),anchor)),"anchor");});
  Run("reject overlaps",()=>{try{new AngularRotationTimeline(new[]{S(0,.8,z,z),S(.5,1,z,z)},1);throw new Exception("accepted overlap");}catch(ArgumentException){}});
  Run("knot budget",()=>{try{new AngularRotationTimeline(new[]{S(0,1,z,z)},1,maxTotalKnots:1);throw new Exception("accepted budget");}catch(ArgumentException){}});
  Run("reject invalid time",()=>{var t=new AngularRotationTimeline(new AngularVelocitySegment[0],1);try{t.EvaluateRelative(1.01);throw new Exception("accepted");}catch(ArgumentOutOfRangeException){}});
  Console.WriteLine("TOTAL "+n+" PASS");
 }
}
