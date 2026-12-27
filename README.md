<img width="1920" height="1080" alt="image" src="https://github.com/user-attachments/assets/d5c54a06-cc97-4792-840b-5322f2a9efc9" />、
# MyFlipClock

一个绿色便携的 Windows 桌面翻页时钟：单文件 exe，无第三方依赖，兼容注册系统屏保

## 文件清单

| 文件 | 说明 |
|---|---|
| `FlipClock.exe` | 主程序 |
| `FlipClock.scr` | 屏保副本（与 exe 同一份程序，扩展名不同） |
| `FlipClock.ini` | 配置。在 `%LOCALAPPDATA%\FlipClock\FlipClock.ini` |
| `src\*.cs` | 源码（C# 5 / WPF） |
| `build.cmd` / `build.ps1` | 构建脚本 |
| `selftest\` | `--selftest` 生成的预览图与检查报告 |

## 数据位置 / 升级 / 静默安装

- 发布版的数据都在 `%LOCALAPPDATA%\FlipClock\`：
  - `FlipClock.ini`：设置与收藏色；
  - `backups\FlipClock-yyyyMMdd-HHmmss.ini`：自动备份（迁移前 1 份 + 每天 1 份，最多保留最近 10 份）

  ```
  FlipClock-Setup-1.0.4.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART
  ```

## 许可证

本项目采用 GNU General Public License v3.0（GPLv3）发布，详见 [LICENSE](LICENSE)。
