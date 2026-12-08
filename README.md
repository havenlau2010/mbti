# 心镜 · MindPrism（MBTI 荣格八维性格测试与双人合盘 MVP）

面向国内市场设计的 MBTI 性格测试与双人合盘全栈 Web MVP，采用 **ASP.NET Core 10 Web API + EF Core SQLite + Vue 3 (TypeScript) + Vite + Tailwind CSS** 构建，支持后期无缝扩展微信小程序端。

## 核心功能亮点

1. **双轨题库与心理测量算分引擎**
   - **极速精准版（28 题）**：3 分钟快速定型四字母 + `-A/-T` 亚型。
   - **专业荣格八维版（72 题）**：五维光谱 + `Ni/Ne/Si/Se/Ti/Te/Fi/Fe` 八维认知功能独立测量，支持临界摇摆（44%–56%）与非典型高分功能识别。
2. **零成本组合式动态报告引擎（`IReportGenerator`）**
   - 由 **16 型主档案 + `-A/-T` 亚型修正 + 临界摇摆维度解析 + 荣格八维功能栈 + 职业/亲密关系指南**积木拼装而成，毫秒级响应且二期可零重构切换为大模型 AI 生成。
   - **防白嫖接口设计**：未付费状态下，后端仅返回免费基础画像与章节导语，绝不下发付费正文。
3. **社交裂变、双人合盘与 16 型人格图鉴**
   - 内置 **3:4 小红书/朋友圈专属分享海报**（个人海报 + **双人合盘专属海报**，含本地二维码与短码，支持高清 PNG 导出）。
   - 支持 **链接邀请合盘** 与 **8 位短码秒合盘**，动态计算契合度、关系原型及付费版《沟通翻译器与急救降温话术》。
   - 提供 **16 型人格图鉴百科**（`/types` 与 `/types/:typeCode`），支持按 NT/NF/SJ/SP 阵营筛选、关键词搜索与荣格四维功能栈科普。
4. **免登录买断闭环与运营数据看板**
   - 通过 `X-Visitor-Token` 实现零门槛开测与下单；沙盒支付成功后生成 **6 位找回口令**，支持跨设备凭「订单号 + 口令」找回已购报告。
   - **运营数据看板**（`/admin`）：展示总测评数、今日新增、合盘完成数、累计营收、个人/合盘转化率、16 型实测分布及最近订单流水（默认演示密钥：`mindprism-admin-2026`，可在 `appsettings.json` 的 `Admin:AccessKey` 修改）。
5. **V1.5 增长飞轮：依恋测评、AI 参谋与权益通行证**
   - **依恋类型测评**（`/attachment`）：焦虑/回避双维算分与五种爱的语言，生成与 MBTI 类型交叉解读的深度报告，并支持人格星图海报导出。
   - **AI 聊天参谋**（`/strategist`）：结合人格画像与对话场景给出弦外之音、温柔/边界/俏皮三种回应话术及行动建议；未配置 AI Key 时自动降级为本地规则参谋。
   - **口令账户与统一权益**：绑定口令后跨设备找回全部记录；依恋深度报告、参谋次数包与 30 天全通卡共用权益校验与卡密核销逻辑。
   - **每日人格卡片**：按人格类型与日期确定性生成，在首页与个人中心展示。

---

## 本地启动指南

### 1. 启动后端（.NET 10 Web API）

```bash
cd backend
dotnet test
dotnet run --project src/Mbti.Api/Mbti.Api.csproj
```

- 默认监听：`http://localhost:5088`
- 数据库：首次启动会自动在程序输出目录创建 `mbti.db`（SQLite）并自动写入 `quick_28` 与 `pro_72` 两套题库。

### 2. 启动前端（Vue 3 + Vite）

```bash
cd frontend
npm install
npm run dev
```

- 默认访问：`http://localhost:5173`（Vite 已配置将 `/api` 代理至 `http://localhost:5088`）。

---

## 商业化与后续扩展说明

- **冷启动破冰定价**：位于 `backend/src/Mbti.Api/appsettings.json` 的 `Pricing` 节点（个人深度报告 `1290` 分 = ¥12.9，双人合盘报告 `690` 分 = ¥6.9，个人+2张合盘券组合包 `1690` 分 = ¥16.9；V1.5 新增依恋深度报告 `990` 分 = ¥9.9、参谋 20 次包 `690` 分 = ¥6.9、30 天全通卡 `2490` 分 = ¥24.9，配置同步写入 `docker-compose.yml`）。
- **接入蓝兔支付（个人直连微信官方特约商户）**：已在 `Mbti.Infrastructure.Payments.LantuPayGateway` 实现 Native 扫码 / `jump_h5` 下单与 MD5 异步回调验签（`/api/orders/notify/lantu`）；上线时将 `Payment:Provider` 设为 `Lantu`、`Payment:EnableSandbox` 设为 `false`，并注入 `Payment:Lantu:MchId` / `MerchantKey` / `NotifyUrl` 即可。
- **接入企业微信支付 V3**：将 `Payment:Provider` 设为 `WeChatV3` 并配置 `Payment:WeChatV3` 参数即可。
- **卡密发卡、渠道归因与防客诉工单**：支持 `/admin` 批量制码并在收银台兑换核销；支持 `?ch=xhs_01` URL 渠道归因与五步转化漏斗；页脚内置合规免责声明、可配置 ICP 备案号（`Site:IcpNumber`）与站内售后工单。
- **AI 定制洞察信与 3 次场景追问**：个人报告与双人合盘均已接入 `OpenAiCompatibleInsightService`，配置 `Ai:BaseUrl` / `Ai:ApiKey` / `Ai:Model`（支持 DeepSeek / 阿里云百炼）即可启用大模型实时生成；未配置 Key 时自动降级为本地心理学规则参谋，保证零报错运行。
- **后期接入微信小程序**：后端 `Mbti.Api` 可直接复用，新增小程序端登录接口将 `OpenId` 映射为当前的 `VisitorToken` 即可无缝打通数据。
