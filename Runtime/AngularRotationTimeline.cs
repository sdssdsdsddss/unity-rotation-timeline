using System;
using System.Collections.Generic;
using System.Numerics;

namespace Reusable.RotationPlayback
{
    /// <summary>世界坐标角速度，单位弧度每秒。</summary>
    /// <remarks>World-space angular velocity in radians per second, double precision.</remarks>
    public readonly struct AngularVelocity
    {
        /// <summary>X 分量或中心坐标。</summary>
        public readonly double X;
        /// <summary>Y 分量或中心坐标。</summary>
        public readonly double Y;
        /// <summary>Z 分量。</summary>
        public readonly double Z;
        /// <summary>世界坐标角速度，单位弧度每秒。</summary>
        /// <param name="x">世界 X 分量。</param>
        /// <param name="y">世界 Y 分量。</param>
        /// <param name="z">世界 Z 分量。</param>
        public AngularVelocity(double x, double y, double z)
        {
            if (!Finite(x) || !Finite(y) || !Finite(z)) throw new ArgumentOutOfRangeException(nameof(x));
            X = x; Y = y; Z = z;
        }
        internal double Magnitude
        {
            get
            {
                double m = Math.Max(Math.Abs(X), Math.Max(Math.Abs(Y), Math.Abs(Z)));
                if (m == 0) return 0;
                double x = X / m, y = Y / m, z = Z / m;
                return m * Math.Sqrt(x*x + y*y + z*z);
            }
        }
        internal static AngularVelocity Lerp(AngularVelocity a, AngularVelocity b, double u)
        {
            return new AngularVelocity(a.X*(1-u)+b.X*u, a.Y*(1-u)+b.Y*u, a.Z*(1-u)+b.Z*u);
        }
        internal static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    }

    /// <summary>一个正时长、端点角速度线性变化的区间。</summary>
    /// <remarks>A piecewise-affine angular velocity segment, [Start,End]. Gaps mean zero velocity.</remarks>
    public readonly struct AngularVelocitySegment
    {
        /// <summary>绝对起始秒数。</summary>
        public readonly double Start;
        /// <summary>绝对结束秒数。</summary>
        public readonly double End;
        /// <summary>终点角速度。</summary>
        public readonly AngularVelocity AtStart, AtEnd;
        /// <summary>一个正时长、端点角速度线性变化的区间。</summary>
        /// <param name="start">绝对起始秒数，非负。</param>
        /// <param name="end">绝对结束秒数，大于 start。</param>
        /// <param name="atStart">起点角速度。</param>
        /// <param name="atEnd">终点角速度。</param>
        public AngularVelocitySegment(double start, double end, AngularVelocity atStart, AngularVelocity atEnd)
        {
            if (!AngularVelocity.Finite(start) || !AngularVelocity.Finite(end) || start < 0 || end <= start)
                throw new ArgumentOutOfRangeException(nameof(end));
            Start=start; End=end; AtStart=atStart; AtEnd=atEnd;
        }
    }

    /// <summary>构造时预积分旋转；之后可按绝对时间随机查询。</summary>
    /// <remarks>Integrates fixed, bounded midpoint steps once; samples by absolute timestamp. Orientation deltas are world space (left multiplication), relative to time zero. All state is private after construction, making independent concurrent reads safe.</remarks>
    public sealed class AngularRotationTimeline
    {
        private sealed class SegmentCache
        {
            internal AngularVelocitySegment Segment;
            internal double Step;
            internal Quaternion[] Knots;
            internal Quaternion Last => Knots[Knots.Length-1];
            internal Quaternion Sample(double t)
            {
                if (t <= Segment.Start || Knots.Length == 1) return Knots[0];
                if (t >= Segment.End) return Last;
                double elapsed = t - Segment.Start;
                int index = Math.Min(Knots.Length-2, Math.Max(0, (int)Math.Floor(elapsed / Step)));
                double offset = index * Step;
                double remainder = Math.Max(0, Math.Min(Step, elapsed - offset));
                double midpoint = (offset + remainder*0.5)/(Segment.End-Segment.Start);
                return Compose(Delta(AngularVelocity.Lerp(Segment.AtStart,Segment.AtEnd,midpoint),remainder),Knots[index]);
            }
        }

        private readonly SegmentCache[] caches;
        private readonly Quaternion final;
        /// <summary>允许查询的总时长（秒）。</summary>
        public double Duration { get; }
        /// <summary>预积分采样结点数。</summary>
        public int KnotCount { get; }

        /// <summary>构造时预积分旋转；之后可按绝对时间随机查询。</summary>
        /// <param name="segments">按时间正序且不重叠的区间集合。</param>
        /// <param name="duration">总时长，秒。</param>
        /// <param name="maxStepSeconds">单次积分最大秒数。</param>
        /// <param name="maxStepRadians">单次积分最大角度，弧度。</param>
        /// <param name="maxTotalKnots">缓存结点预算。</param>
        public AngularRotationTimeline(IReadOnlyList<AngularVelocitySegment> segments, double duration,
            double maxStepSeconds=1.0/120, double maxStepRadians=0.06, int maxTotalKnots=200000)
        {
            if (segments == null) throw new ArgumentNullException(nameof(segments));
            if (!AngularVelocity.Finite(duration) || duration < 0) throw new ArgumentOutOfRangeException(nameof(duration));
            if (!AngularVelocity.Finite(maxStepSeconds) || maxStepSeconds <= 0 ||
                !AngularVelocity.Finite(maxStepRadians) || maxStepRadians <= 0 || maxTotalKnots < 1)
                throw new ArgumentOutOfRangeException(nameof(maxTotalKnots));
            if (segments.Count > maxTotalKnots) throw new ArgumentException("Segment count exceeds knot budget.");
            Duration=duration; caches=new SegmentCache[segments.Count];
            Quaternion accumulated=Quaternion.Identity;
            double previousEnd=0;
            int used=0;
            for(int i=0;i<segments.Count;i++)
            {
                var s=segments[i];
                if(s.Start<previousEnd || s.End>duration || s.End<=s.Start)
                    throw new ArgumentException("Segments must be ordered, non-overlapping, and inside Duration.");
                double span=s.End-s.Start;
                double maxRate=Math.Max(s.AtStart.Magnitude,s.AtEnd.Magnitude);
                double count=maxRate==0 ? 0 : Math.Max(1,Math.Ceiling(Math.Max(span/maxStepSeconds,maxRate*span/maxStepRadians)));
                if(!AngularVelocity.Finite(count)||count>maxTotalKnots-used-1)
                    throw new ArgumentException("Rotation timeline knot budget exceeded.");
                int steps=(int)count;
                var cache=new SegmentCache{Segment=s,Step=steps==0?span:span/steps,Knots=new Quaternion[steps+1]};
                cache.Knots[0]=accumulated;
                for(int k=0;k<steps;k++)
                {
                    double u=(k+0.5)/steps;
                    cache.Knots[k+1]=Compose(Delta(AngularVelocity.Lerp(s.AtStart,s.AtEnd,u),cache.Step),cache.Knots[k]);
                }
                caches[i]=cache; accumulated=cache.Last; previousEnd=s.End; used+=steps+1;
            }
            final=accumulated; KnotCount=used;
        }

        /// <summary>查询相对单位姿态的旋转；不依赖上一帧。</summary>
        /// <param name="time">绝对秒数，0 至 Duration。</param>
        /// <returns>System.Numerics.Quaternion，相对于单位姿态。</returns>
        /// <remarks>Returns orientation relative to identity at t=0. No mutable clock or frame delta.</remarks>
        public Quaternion EvaluateRelative(double time)
        {
            if (!AngularVelocity.Finite(time)||time<0||time>Duration) throw new ArgumentOutOfRangeException(nameof(time));
            int lo=0,hi=caches.Length;
            while(lo<hi)
            {
                int m=lo+(hi-lo)/2;
                if(time<caches[m].Segment.End) hi=m; else lo=m+1;
            }
            if(lo==caches.Length) return final;
            if(time<caches[lo].Segment.Start) return lo==0?Quaternion.Identity:caches[lo-1].Last;
            return caches[lo].Sample(time);
        }

        /// <summary>按时间查询相对于初始世界姿态的旋转。</summary>
        /// <param name="time">绝对秒数，0 至 Duration。</param>
        /// <param name="initial">有限且非零的初始四元数。</param>
        /// <returns>归一化世界旋转四元数。</returns>
        /// <remarks>Apply relative world rotation to a normalized initial world rotation.</remarks>
        public Quaternion Evaluate(double time, Quaternion initial)
        {
            float len=initial.LengthSquared();
            if(float.IsNaN(len)||float.IsInfinity(len)||len<=0) throw new ArgumentException("Invalid initial rotation",nameof(initial));
            return Compose(EvaluateRelative(time),Quaternion.Normalize(initial));
        }

        private static Quaternion Compose(Quaternion delta, Quaternion initial) => Quaternion.Normalize(Quaternion.Multiply(delta,initial));
        private static Quaternion Delta(AngularVelocity omega,double seconds)
        {
            double magnitude=omega.Magnitude;
            if(magnitude==0 || seconds==0) return Quaternion.Identity;
            double half=magnitude*seconds*0.5;
            if(!AngularVelocity.Finite(half)) throw new ArithmeticException("Angular step is not representable.");
            double sh=Math.Sin(half);
            var q=new Quaternion((float)(omega.X/magnitude*sh),(float)(omega.Y/magnitude*sh),
                (float)(omega.Z/magnitude*sh),(float)Math.Cos(half));
            return Quaternion.Normalize(q);
        }
    }
}
