# 绝对时间旋转回放 · API 使用手册

用分段角速度生成可随机定位的旋转轨迹，不需要按渲染帧累加。
## 公共接口

### `Runtime/AngularRotationTimeline.cs`

`public readonly struct AngularVelocity`

世界坐标角速度，单位弧度每秒。


`public readonly double X;`

X 分量或中心坐标。


`public readonly double Y;`

Y 分量或中心坐标。


`public readonly double Z;`

Z 分量。


`public AngularVelocity(double x, double y, double z)`

世界坐标角速度，单位弧度每秒。

- `x`：世界 X 分量。
- `y`：世界 Y 分量。
- `z`：世界 Z 分量。

`public readonly struct AngularVelocitySegment`

一个正时长、端点角速度线性变化的区间。


`public readonly double Start;`

绝对起始秒数。


`public readonly double End;`

绝对结束秒数。


`public readonly AngularVelocity AtStart, AtEnd;`

终点角速度。


`public AngularVelocitySegment(double start, double end, AngularVelocity atStart, AngularVelocity atEnd)`

一个正时长、端点角速度线性变化的区间。

- `start`：绝对起始秒数，非负。
- `end`：绝对结束秒数，大于 start。
- `atStart`：起点角速度。
- `atEnd`：终点角速度。

`public sealed class AngularRotationTimeline`

构造时预积分旋转；之后可按绝对时间随机查询。


`public double Duration`

允许查询的总时长（秒）。


`public int KnotCount`

预积分采样结点数。


`public AngularRotationTimeline(IReadOnlyList<AngularVelocitySegment> segments, double duration, double maxStepSeconds=1.0/120, double maxStepRadians=0.06, int maxTotalKnots=200000)`

构造时预积分旋转；之后可按绝对时间随机查询。

- `segments`：按时间正序且不重叠的区间集合。
- `duration`：总时长，秒。
- `maxStepSeconds`：单次积分最大秒数。
- `maxStepRadians`：单次积分最大角度，弧度。
- `maxTotalKnots`：缓存结点预算。

`public Quaternion EvaluateRelative(double time)`

查询相对单位姿态的旋转；不依赖上一帧。

- `time`：绝对秒数，0 至 Duration。
- 返回：System.Numerics.Quaternion，相对于单位姿态。

`public Quaternion Evaluate(double time, Quaternion initial)`

按时间查询相对于初始世界姿态的旋转。

- `time`：绝对秒数，0 至 Duration。
- `initial`：有限且非零的初始四元数。
- 返回：归一化世界旋转四元数。

## 快速集成与预期结果
创建 Cube，挂示例后 Play。2 秒内绕世界 Z 轴转一周，时间到后停止；初始姿态保留。
## 生命周期与限制
详见主 README 的使用契约、参数单位及验证说明。所有示例预期值尚未在 Unity Editor 实机运行。
