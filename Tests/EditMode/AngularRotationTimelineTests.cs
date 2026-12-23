using System;
using System.Numerics;
using NUnit.Framework;
using Reusable.RotationPlayback;
namespace Reusable.RotationPlayback.Tests
{
    public class AngularRotationTimelineTests
    {
        [Test] public void SeekOrderDoesNotChangeOrientation()
        {
            var t=new AngularRotationTimeline(new[]{new AngularVelocitySegment(0,1,new AngularVelocity(0,0,1),new AngularVelocity(1,0,0))},1);
            var first=t.EvaluateRelative(.37);
            t.EvaluateRelative(.9); t.EvaluateRelative(.01);
            Assert.That(t.EvaluateRelative(.37),Is.EqualTo(first));
        }
        [Test] public void ConstantAxisMatchesAnalytic()
        {
            var w=new AngularVelocity(0,0,Math.PI);
            var t=new AngularRotationTimeline(new[]{new AngularVelocitySegment(0,1,w,w)},1);
            var expected=Quaternion.CreateFromAxisAngle(Vector3.UnitZ,(float)(Math.PI/2));
            Assert.That(Math.Abs(Quaternion.Dot(t.EvaluateRelative(.5),expected)),Is.GreaterThan(.99998));
        }
    }
}
