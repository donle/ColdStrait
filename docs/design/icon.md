# 桌面图标 · 潮门

<table>
<tr>
<td width="208" align="center"><img src="../../Assets/Art/Drydock/ColdStrait.png" width="174" alt="青色海浪、船艏与城垛组成的堡垒徽记"></td>
<td>

**先看航道，再看岸防。** 城垛和舰艏共用一条中轴，浪峰朝两侧分开。青色对应己方，琥珀灯对应战术地图上值得争夺的目标。缩到任务栏大小时，靠亮色塔身、深海底和一盏灯辨认。

</td>
</tr>
</table>

[透明 PNG 原图](../../Assets/Art/Drydock/ColdStrait.png) · [导入参数](../../Assets/Art/Drydock/ColdStrait.png.meta) · [桌面图标设置](../../ProjectSettings/ProjectSettings.asset)

图像由内置 imagegen 生成。透明边缘保留在原文件中。Unity 导入上限为 1024 像素。Standalone 的八档尺寸共用同一资源，macOS 由 Unity 写入应用包，Windows 由 Unity 写入程序图标资源。替换时保留同名 `.meta`，以维持项目引用。

## 验收

- 在浅色和深色背景下观察 32 与 128 像素的图标，确认四角透明且中央轮廓完整。
- macOS 打开 `ColdStrait.app/Contents/Info.plist`，检查 `CFBundleIconFile` 指向 `Contents/Resources` 中的图标。
- Windows 展开完整压缩包，在资源管理器中观察 `ColdStrait.exe`。系统可能缓存同路径的旧图标，可用一个新的解压目录核对。
- 图标更换后重新构建。直接改签名后的应用包会改变包内文件。

<details>
<summary>展开查看图标生成提示词原文</summary>

```text
Use case: logo-brand
Asset type: a single square desktop application game icon, on true transparency. New original artwork for Cold Strait, a coastal real time strategy game.
Create a powerful, immediately legible embossed insignia. A handsome ivory and cold silver armored coastal fortress command tower with exactly three solid broad battlements, viewed dead-on, its base is the angular armored bow of a ship cutting through a single turquoise channel, parting two bold layered sea-green wave chevrons. The channel reads as a pale central spear of negative space. A small vibrant amber beacon on top, glowing slit on the tower, small orange navigation accents. One single strong, cohesive silhouette with a disciplined military look. The entire scene is contained WITHIN a chunky deep petrol midnight-blue rounded square app tile, with a narrow dark forged steel bevel and a fine warm brass inset trim. Large central subject filling 80 percent of the tile. Fine edge highlights from the upper left, purposeful shadows fall down-right, subtle enamel and satin metal microtexture, rich and tactile like a precision cast premium strategy insignia. Broad planes and graphic beveled relief, few details, unmistakable when shrunk to 32 pixels. Frontal, upright, exact balanced symmetrical centered composition. One app tile fills 91 percent of canvas width and height. Outside the rounded square MUST be fully transparent including corners. No external shadow, no table or mockup, no background behind the tile, no letters, numerals, text, insignia from real armies, flags, stars, logos, decorative flourishes or watermark. No collections of icons. Square 1:1 image.
```

</details>
