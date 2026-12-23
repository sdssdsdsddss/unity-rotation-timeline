# Absolute-Time Rotation Playback / 绝对时间旋转回放

Seekable rotation timeline from piecewise angular velocity, independent of playback sampling order.

用分段角速度生成可随机定位的旋转轨迹，不需要按渲染帧累加。

**Unity target:** 2022.3 LTS / Unity 6 · **C#** · **MIT**

## Quick start / 快速开始

1. In Unity, open Window → Package Manager → + → Install package from git URL. Paste:

   `https://github.com/sdssdsdsddss/unity-rotation-timeline.git#v0.1.0`

   或下载 Release ZIP 后解压，选择 Add package from disk，选择根目录的 package.json。
2. Select the package → Samples → Import **Quick Start**. 选择包，导入 Quick Start 示例。
3. Attach to a cube: it should rotate one revolution around world Z in two seconds and stop.

创建 Cube，挂示例后 Play。2 秒内绕世界 Z 轴转一周，时间到后停止；初始姿态保留。

完整示例脚本：

```csharp
using UnityEngine;
using Reusable.RotationPlayback;
public class RotationTimelineExample : MonoBehaviour
{
    AngularRotationTimeline timeline;
    System.Numerics.Quaternion initial;
    float elapsed;
    void Start()
    {
        var q = transform.rotation;
        initial = new System.Numerics.Quaternion(q.x,q.y,q.z,q.w);
        var omega = new AngularVelocity(0,0,System.Math.PI);
        timeline = new AngularRotationTimeline(new[]{new AngularVelocitySegment(0,2,omega,omega)},2);
    }
    void Update()
    {
        elapsed += Time.deltaTime;
        var q = timeline.Evaluate(Mathf.Clamp(elapsed,0,2), initial);
        transform.rotation = new Quaternion(q.X,q.Y,q.Z,q.W);
    }
}
```

[API 使用手册（中文）](Documentation~/API.zh-CN.md) · [版本记录](CHANGELOG.md) · [MIT License](LICENSE)

> Validation status: standalone C# core tests passed; Unity Editor, rendering and sample Play mode have not yet been run. 以下为预期效果，不是 Unity 实机验证结果。

Unity 可复用的绝对时间旋转轨迹回放核心。把一系列分段线性角速度预先积分为四元数采样缓存，播放时只根据绝对时间查询，不依赖每帧累积 Time.deltaTime。适用于物理轨迹回放、旋转物体预演、时间轴拖动与录制数据回放。

与普通 Transform 录制回放的区别：输入是角速度区间而非帧快照；任意时间均可 Seek，同一输入和时刻的结果不受采样顺序或播放帧率影响。它不是物理模拟器或跨平台逐位确定性保证。

## 安装
解压后 Unity Package Manager → + → Add package from disk → 选择 package.json。支持 Unity 2022.3 / Unity 6 的 .NET Standard 2.1 API。无外部依赖。

## 示例
    using Reusable.RotationPlayback;
    var segment = new AngularVelocitySegment(0, 2,
        new AngularVelocity(0,0,1), new AngularVelocity(0,0,3));
    var timeline = new AngularRotationTimeline(new[]{segment}, 2);
    var q = timeline.EvaluateRelative(0.5);
    // q 是 System.Numerics.Quaternion，按相同 xyzw 顺序转为 Unity 类型：
    transform.rotation = new UnityEngine.Quaternion(q.X,q.Y,q.Z,q.W);

如需保留初始世界旋转，构建前记录 transform.rotation，传给 Evaluate(time, initial)；输出应用到世界旋转 transform.rotation，而不是 localRotation。角速度单位是弧度/秒（世界坐标）。输入区间必须正序、不重叠、在 Duration 之内。空隙保持上一个旋转，零角速度仅占一个结点。查询时间超出范围会报错，调用者可自行 Clamp。预计算使用有界的中点积分，对单轴线性速度可准确积分（浮点舍入除外），变轴角速度为数值近似；步长更小精度通常更好，但缓存成本提高。maxTotalKnots 保护内存上限。每条轨迹一个实例，多对象可使用 Dictionary 按 ID 管理。运行时采样不创建新缓存。

## 验证
.NET 8 C# 9 独立测试 12 组通过，含解析解、变轴乘法次序、时间轴间隙、乱序 Seek、30/60/144 FPS 采样、预算、无效输入。netstandard2.1 编译零错误。附 Unity EditMode 测试；实际 Unity Editor 未运行。独立运行：dotnet run --project Tests~/Standalone/Standalone.csproj -c Release。

## License

MIT. See [LICENSE](LICENSE).

## Run Unity EditMode tests / Unity 测试

在目标 Unity 工程的 Packages/manifest.json 的根级别加入或扩展 `"testables": ["com.sdasd.rotation-playback"]`，然后打开 Window → General → Test Runner，切换 EditMode 并运行对应测试。需要安装 Unity Test Framework。
