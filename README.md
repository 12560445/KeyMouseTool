# 键鼠工具 (KeyMouseTool)

一款轻量级的 Windows 桌面键鼠自动化与自定义脚本工具，纯粹为测试我的 RP2040 Zero 开发板编写，纯中文脚本、支持开发板键鼠模拟与软件键鼠模拟。

## 📥 下载地址
* **最新版下载**：[点击前往 Releases 页面下载最新版本](https://github.com/12560445/KeyMouseTool/releases)
  * **v1.1.0 精简版（推荐）**：单文件纯 C# 重写，体积约 600KB，绿色免安装；如需使用「找变形图」功能，解压缩配套的OpenCV插件包至同级 `plugins` 目录即可。
  * **v1.0.0 OpenCV版**：内置完整 OpenCV 依赖包（`KeyMouseTool_v1.0.0.zip`）。

### 🖼️ 界面预览
<img width="1130" height="639" alt="运行图" src="https://github.com/user-attachments/assets/a1464af1-bbac-44b6-9013-97a063cab3de" />
<img width="1125" height="636" alt="编辑图" src="https://github.com/user-attachments/assets/a88d7832-0cdf-4191-889b-cad460f3f6df" />
<img width="1126" height="631" alt="模板图" src="https://github.com/user-attachments/assets/417df229-cd62-4bf8-9fe6-fc3d660df514" />
<img width="1128" height="635" alt="截屏图" src="https://github.com/user-attachments/assets/085158b3-a9a6-4312-8fd6-28157c179e05" />
<img width="607" height="499" alt="image" src="https://github.com/user-attachments/assets/03d23075-ac09-466e-a775-dfb33007e0f6" />

### ✨ 核心功能
* 内置中文脚本编辑器，支持语法高亮等。
* 支持 RP2040 Zero 开发板键鼠模拟（刷入固件后会枚举出 1 个编程串口、1 个交互串口、1 个键盘、1 个鼠标、1 个手柄）与软件键鼠模拟。
* 找图与找色使用 OpenCV，内置图像编辑截图工具，支持灰度/二值化图像匹配。
* 运行快捷键和截图快捷键可以相同，由当前显示的窗口自动判断动作。
* 软件不需要安装，不写任何配置文件，**不保留任何设置**，每次进入都需要重新设置，不喜勿喷，个人喜好。

### 💻 运行环境
* **已测试系统**：Windows 7 (64位) / Windows 10 (64位)
* **运行依赖**：Windows 7 需安装 **.NET Framework 4.7.2** 或更高版本。

### ⚠️ 安全与防误报说明
* 本工具由个人独立开发，未购买商业代码签名证书，部分杀毒软件（如 Windows Defender、360 等）可能会出现误报拦截。
* 下载后请核对 Release 页面提供的 **SHA256 校验码**。

* **问题反馈与交流**：有任何问题请联系 `12560445@qq.com`

如果这个工具帮你节省了时间，欢迎请作者喝杯咖啡，感谢你的支持！
<div align="center">
  <img src="./wechat_qr.png" width="200" alt="微信赞赏码" />
  <p><b>微信扫码赞赏</b></p>
</div>
