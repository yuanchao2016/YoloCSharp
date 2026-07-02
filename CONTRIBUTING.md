# 贡献指南

首先，感谢你考虑为 YoloSharp 做出贡献！🎉

## 如何贡献

### 报告 Bug

如果你发现了 bug，请[创建一个 Issue](https://github.com/yuanchao2016/YoloSharp/issues/new) 并包含以下信息：

- **简洁的标题**
- **详细的描述**：问题是什么？预期行为是什么？
- **重现步骤**：详细的步骤说明
- **环境信息**：
  - 操作系统和版本
  - .NET 版本
  - GPU 型号（如果使用 CUDA）
  - YOLO 模型信息
- **截图或日志**（如果适用）

### 提出新功能

如果你有新功能的想法：

1. 先查看 [Issues](https://github.com/yuanchao2016/YoloSharp/issues) 确认是否已有相关讨论
2. 创建一个 Issue 描述你的想法
3. 等待维护者反馈后再开始开发

### 提交代码

1. **Fork 仓库**
   ```bash
   # 点击 GitHub 页面右上角的 Fork 按钮
   ```

2. **克隆你的 Fork**
   ```bash
   git clone https://github.com/YOUR_USERNAME/YoloSharp.git
   cd YoloSharp
   ```

3. **创建特性分支**
   ```bash
   git checkout -b feature/your-feature-name
   # 或者修复 bug
   git checkout -b fix/bug-description
   ```

4. **进行更改**
   - 遵循现有代码风格
   - 为新功能添加注释
   - 如果修改核心逻辑，考虑添加单元测试

5. **测试你的更改**
   ```bash
   dotnet build
   dotnet test
   # 手动测试 WPF 应用
   ```

6. **提交更改**
   ```bash
   git add .
   git commit -m "feat: add awesome feature"
   # 或
   git commit -m "fix: resolve issue with video playback"
   ```

   提交信息格式建议：
   - `feat:` 新功能
   - `fix:` Bug 修复
   - `docs:` 文档更新
   - `style:` 代码格式调整（不影响功能）
   - `refactor:` 重构
   - `perf:` 性能优化
   - `test:` 测试相关
   - `chore:` 构建/工具配置

7. **推送到你的 Fork**
   ```bash
   git push origin feature/your-feature-name
   ```

8. **创建 Pull Request**
   - 访问你的 Fork 页面
   - 点击 "Compare & pull request"
   - 填写 PR 描述：
	 - 做了什么改动？
	 - 为什么需要这个改动？
	 - 如何测试？
	 - 相关 Issue 编号（如果有）
   - 提交 PR

### 代码风格

- 使用 C# 标准命名约定
- 私有字段使用 `_camelCase`
- 公共属性使用 `PascalCase`
- 方法名使用 `PascalCase`
- 适当添加注释，尤其是复杂逻辑
- 保持代码简洁易读

### Pull Request 审查流程

1. 维护者会审查你的代码
2. 可能会请求修改
3. 根据反馈进行调整并推送更新
4. 一旦通过审查，PR 将被合并

## 开发环境设置

### 前置要求

- Visual Studio 2026 或更高版本（推荐）
- .NET 10 SDK
- Git

### 构建项目

```bash
# 克隆仓库
git clone https://github.com/yuanchao2016/YoloSharp.git
cd YoloSharp/src

# 恢复依赖
dotnet restore

# 构建
dotnet build

# 运行测试
dotnet test

# 运行应用
dotnet run --project YoloObjectDetection/YoloObjectDetection.csproj
```

### 调试

1. 打开 `YoloSharp.slnx` 在 Visual Studio 中
2. 设置 `YoloObjectDetection` 为启动项目
3. 按 F5 开始调试

## 项目结构说明

```
YoloSharp/
├── src/
│   ├── YoloSharp/                 # 核心推理库
│   │   ├── Predictor/             # YOLO 预测器
│   │   ├── Services/              # 推理服务（NMS, 解码等）
│   │   ├── Metadata/              # 模型元数据
│   │   └── Data/                  # 数据结构
│   ├── YoloObjectDetection/       # WPF 前端应用
│   │   ├── MainWindow.xaml.cs     # 主逻辑
│   │   ├── ByteTrackTracker.cs    # 跟踪器
│   │   └── ...
│   └── YoloSharp.Tests/           # 单元测试
```

## 需要帮助吗？

如果你在贡献过程中遇到问题：

1. 查看现有的 [Issues](https://github.com/yuanchao2016/YoloSharp/issues)
2. 在 Issue 中提问
3. 查阅 [README.md](README.md)

## 行为准则

- 尊重所有贡献者
- 建设性的反馈
- 保持友好和包容

---

再次感谢你的贡献！💙
