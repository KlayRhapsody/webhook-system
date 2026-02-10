# Webhook System 專案規範與開發指南

> **最後更新**: 2026-02-08T07:21:15.684Z

## 📋 專案概覽

### 目的
本專案是一個基於 .NET 9.0 的 Webhook 系統，用於接收、分發和處理 Webhook 事件。系統採用事件驅動架構，透過訊息佇列實現非同步處理，支援多個訂閱者訂閱不同事件類型並接收通知。

### 技術棧
- **運行時**: .NET 9.0
- **Web 框架**: ASP.NET Core 9.0
- **訊息佇列**: RabbitMQ (透過 MassTransit 8.4.1)
- **資料庫**: PostgreSQL (使用 Npgsql 9.0.4 與 EF Core 9.0.6)
- **容器編排**: .NET Aspire 9.3.1
- **可觀測性**: OpenTelemetry 1.12.0
- **測試框架**: xUnit 2.9.2, Testcontainers 4.6.0, WireMock.Net 1.8.13

### 架構類型
- **微服務架構**: API 服務與處理服務分離
- **事件驅動**: 基於發布/訂閱模式的非同步訊息處理
- **CQRS 輕量化**: 讀寫操作適度分離

### 主要專案清單

| 專案名稱 | 類型 | 職責 |
|---------|------|------|
| **Webhook.Api** | Web API | 提供 HTTP 端點，接收訂閱請求與業務事件（如訂單），並發布訊息到佇列 |
| **Webhook.Process** | 背景服務 | 消費佇列訊息，查詢訂閱清單，觸發 HTTP 請求至訂閱者 URL，記錄交付嘗試 |
| **Webhook.Contracts** | 類別庫 | 定義跨服務共享的訊息契約（`WebhookDispatched`, `WebhookTriggered`） |
| **Webhook.Api.IntegrationTest** | 整合測試 | 使用 Testcontainers 進行 API 的整合測試 |
| **tests/Webhook.Api.Tests** | 單元測試 | Webhook.Api 的單元測試（尚在建置中） |
| **tests/Webhook.Process.Tests** | 單元測試 | Webhook.Process 的單元測試（尚在建置中） |
| **Aspire/Webhook.AppHost** | Aspire 主機 | 編排所有服務、資料庫、訊息佇列的啟動與依賴關係 |
| **Aspire/Webhook.ServiceDefaults** | 共用配置 | 提供 OpenTelemetry、服務發現、韌性等共用配置 |

---

## 📂 目錄結構

### 根目錄結構
```
webhook-system/
├── Webhook.Api/              # API 服務專案
├── Webhook.Process/          # 背景處理服務專案
├── Webhook.Contracts/        # 共享契約定義
├── Webhook.Api.IntegrationTest/  # 整合測試專案
├── tests/                    # 單元測試專案目錄
│   ├── Webhook.Api.Tests/
│   └── Webhook.Process.Tests/
├── Aspire/                   # .NET Aspire 編排專案
│   ├── Webhook.AppHost/
│   └── Webhook.ServiceDefaults/
├── webhook-system.sln        # 解決方案檔案
└── README.md
```

### Webhook.Api 專案結構
```
Webhook.Api/
├── Data/                     # 資料存取層
│   └── WebhooksDbContext.cs  # EF Core DbContext
├── Migrations/               # EF Core 資料庫遷移檔案
├── Models/                   # 領域模型與 DTO
│   ├── Order.cs
│   ├── WebhookSubscription.cs
│   └── WebhookDeliverAttempt.cs
├── Services/                 # 業務邏輯服務
│   └── WebhookDispatcher.cs  # Webhook 分發服務
├── Extensions/               # 擴展方法
│   └── WebApplicationExtensions.cs
├── OpenTelemetry/           # 可觀測性配置
├── Program.cs               # 應用程式啟動入口
├── appsettings.json         # 配置檔案
└── Webhook.Api.csproj       # 專案檔案
```

### Webhook.Process 專案結構
```
Webhook.Process/
├── Data/                     # 資料存取層
│   └── WebhooksDbContext.cs  # 唯讀 DbContext
├── Models/                   # 領域模型
│   ├── WebhookSubscription.cs
│   └── WebhookDeliverAttempt.cs
├── Services/                 # 訊息消費者與服務
│   ├── WebhookDispatchedConsumer.cs   # 處理 WebhookDispatched 訊息
│   ├── WebhookTriggeredConsumer.cs    # 處理 WebhookTriggered 訊息
│   └── WebhookPayload.cs              # 發送給訂閱者的 Payload 格式
├── OpenTelemetry/           # 可觀測性配置
├── Program.cs               # 應用程式啟動入口
└── Webhook.Process.csproj   # 專案檔案
```

### Webhook.Contracts 專案
```
Webhook.Contracts/
├── WebhookDispatched.cs      # 事件分發訊息契約
├── WebhookTriggered.cs       # Webhook 觸發訊息契約
└── Webhook.Contracts.csproj
```

---

## 💻 編碼標準

### 命名慣例

#### 專案與命名空間
- 專案名稱使用 **PascalCase**，格式為 `<產品>.<層級>`（例如：`Webhook.Api`, `Webhook.Process`）
- 命名空間與專案名稱一致（例如：`namespace Webhook.Api.Services;`）

#### 類別與檔案
- **一個檔案一個類別/記錄**，檔案名稱與類別名稱完全一致
- 類別名稱使用 **PascalCase**（例如：`WebhookDispatcher`, `WebhookSubscription`）
- Record 類型用於不可變資料結構（例如：`public sealed record Order(...)`）
- 內部類別使用 `internal` 或 `internal sealed` 修飾符

#### 變數與參數
- 區域變數使用 **camelCase**（例如：`var order`, `string eventType`）
- 私有欄位使用 **_camelCase**（底線前綴），但本專案大多使用主建構函式，較少出現

#### 資料庫命名
- 資料表名稱使用 **snake_case** 複數形式（例如：`orders`, `subscriptions`, `delivery_attempts`）
- Schema 使用小寫（例如：`webhooks`）

### 檔案組織規則

#### Models 資料夾
- 放置領域實體、DTO、請求/回應物件
- 使用 `record` 定義不可變的資料傳輸物件
- 範例：
```csharp
namespace Webhook.Api.Models;

public sealed record Order(Guid Id, string CustomerName, decimal Amount, DateTime CreatedAt);
public sealed record CreateOrderRequest(string CustomerName, decimal Amount);
```

#### Services 資料夾
- 放置業務邏輯服務與 MassTransit 消費者
- 消費者命名格式：`<MessageType>Consumer`（例如：`WebhookDispatchedConsumer`）
- 服務類別使用 `internal sealed` 修飾符

#### Data 資料夾
- 放置 `DbContext` 與資料存取相關類別
- DbContext 使用 `internal sealed` 並採用主建構函式注入 `DbContextOptions`

#### Extensions 資料夾
- 放置擴展方法，類別名稱格式：`<TargetType>Extensions`
- 範例：`WebApplicationExtensions`

### 程式碼風格

#### Nullable 與 ImplicitUsings
- 所有專案啟用 `<Nullable>enable</Nullable>`
- 所有專案啟用 `<ImplicitUsings>enable</ImplicitUsings>`

#### 依賴注入
- 使用主建構函式注入（C# 12 特性）：
```csharp
internal sealed class WebhookDispatcher(IPublishEndpoint publishEndpoint)
{
    public async Task DispatchAsync(string eventType, object data)
    {
        await publishEndpoint.Publish(new WebhookDispatched(eventType, data));
    }
}
```

#### 非同步方法
- 方法名稱以 `Async` 結尾
- 使用 `async`/`await` 模式
- 避免 `async void`（測試方法例外）

#### Minimal API 風格
- 使用 Minimal API 定義端點，不使用 Controller
- 端點定義在 `Program.cs` 中
- 使用 `WithTags()` 組織端點分組

---

## 🏗️ 架構模式

### 主要設計模式

#### 1. 事件驅動架構（Event-Driven Architecture）
系統核心基於事件驅動，使用 MassTransit + RabbitMQ 實現：

**流程**：
1. **Webhook.Api** 接收業務事件（如建立訂單）
2. 呼叫 `WebhookDispatcher` 發布 `WebhookDispatched` 訊息到 RabbitMQ
3. **Webhook.Process** 的 `WebhookDispatchedConsumer` 消費訊息
4. 查詢符合 `eventType` 的訂閱清單
5. 針對每個訂閱發布 `WebhookTriggered` 訊息
6. `WebhookTriggeredConsumer` 消費訊息，發送 HTTP POST 到訂閱者 URL
7. 記錄交付嘗試結果到資料庫

#### 2. 訊息契約模式（Message Contract Pattern）
- 使用 `Webhook.Contracts` 專案定義跨服務共享的訊息格式
- 訊息使用 `record` 定義，確保不可變性
- 範例：
```csharp
// Webhook.Contracts/WebhookDispatched.cs
public sealed record WebhookDispatched(string EventType, object Data);

// Webhook.Contracts/WebhookTriggered.cs
public sealed record WebhookTriggered(
    Guid SubscriptionId, 
    string EventType, 
    string WebhookUrl, 
    object Data);
```

#### 3. Repository Pattern（輕量化）
- 直接在 Consumer 或端點中注入 `DbContext`，無額外 Repository 層
- 適用於簡單的 CRUD 操作

#### 4. 橫切關注點（Cross-Cutting Concerns）
- 使用 **Aspire ServiceDefaults** 統一配置：
  - OpenTelemetry 分散式追蹤
  - 健康檢查端點
  - 服務發現
  - HTTP 韌性策略

### 分層說明

```
┌─────────────────────────────────────────────────────────────┐
│                       Presentation Layer                     │
│  (Webhook.Api - Minimal API 端點)                            │
└─────────────────────────────────────────────────────────────┘
                             ↓
┌─────────────────────────────────────────────────────────────┐
│                       Application Layer                      │
│  (Services: WebhookDispatcher, Consumers)                    │
└─────────────────────────────────────────────────────────────┘
                             ↓
┌─────────────────────────────────────────────────────────────┐
│                       Domain Layer                           │
│  (Models: Order, WebhookSubscription, Contracts)             │
└─────────────────────────────────────────────────────────────┘
                             ↓
┌─────────────────────────────────────────────────────────────┐
│                    Infrastructure Layer                      │
│  (Data: WebhooksDbContext, MassTransit, PostgreSQL)          │
└─────────────────────────────────────────────────────────────┘
```

### 服務間通訊

#### 非同步通訊（主要模式）
- **MassTransit + RabbitMQ**：用於服務間的事件發布與訂閱
- **配置**：
```csharp
builder.Services.AddMassTransit(busConfig =>
{
    busConfig.SetKebabCaseEndpointNameFormatter(); // 使用 kebab-case 端點名稱
    busConfig.AddConsumer<WebhookDispatchedConsumer>(); // 註冊消費者
    busConfig.UsingRabbitMq((context, config) =>
    {
        config.Host(builder.Configuration.GetConnectionString("rabbitmq"));
        config.ConfigureEndpoints(context); // 自動配置端點
    });
});
```

#### 同步通訊
- **HTTP POST**：Webhook.Process 向訂閱者發送 Webhook
- 使用 `IHttpClientFactory` 管理 HttpClient 生命週期

### 背景處理
- **Webhook.Process** 作為背景服務運行，透過 Aspire 可配置多個副本（`WithReplicas(3)`）
- 使用 MassTransit 的 Consumer 模式，自動從 RabbitMQ 拉取訊息處理

---

## 🔧 技術指南

### 目標框架與關鍵套件版本

| 套件 | 版本 | 用途 |
|------|------|------|
| .NET | 9.0 | 目標框架 |
| ASP.NET Core | 9.0.0 | Web 框架 |
| MassTransit.RabbitMQ | 8.4.1 | 訊息佇列整合 |
| Npgsql.EntityFrameworkCore.PostgreSQL | 9.0.4 | PostgreSQL EF Core Provider |
| Microsoft.EntityFrameworkCore.Tools | 9.0.6 | EF Core 工具（僅 Webhook.Api） |
| Npgsql.OpenTelemetry | 9.0.3 | PostgreSQL 的 OpenTelemetry 追蹤 |
| OpenTelemetry.Instrumentation.* | 1.12.0 | 分散式追蹤 |
| Aspire.AppHost.Sdk | 9.3.1 | Aspire 主機 SDK |
| Testcontainers.PostgreSql | 4.6.0 | 整合測試用容器 |
| xUnit | 2.9.2 | 測試框架 |
| WireMock.Net | 1.8.13 | HTTP Mock 伺服器 |

### 如何新增依賴

#### 1. 新增 NuGet 套件
```bash
# 在特定專案中新增套件
dotnet add Webhook.Api package <PackageName> --version <Version>

# 例如：新增 Serilog
dotnet add Webhook.Api package Serilog.AspNetCore --version 8.0.0
```

#### 2. 新增專案參考
```bash
# 在專案中參考另一個專案
dotnet add Webhook.Process reference Webhook.Contracts/Webhook.Contracts.csproj
```

#### 3. 更新 Aspire AppHost 專案參考
當新增專案時，需在 `Webhook.AppHost.csproj` 中加入專案參考：
```xml
<ItemGroup>
  <ProjectReference Include="..\..\YourNewProject\YourNewProject.csproj" />
</ItemGroup>
```

並在 `AppHost.cs` 中註冊：
```csharp
builder.AddProject<Projects.YourNewProject>("your-new-project")
    .WithReference(database)
    .WithReference(queue);
```

### 連線字串管理
- 使用 **ConnectionStrings** 設定區段
- 在 Aspire 環境中，由 AppHost 自動注入：
```csharp
// Webhook.AppHost/AppHost.cs
var database = builder.AddPostgres("postgres").AddDatabase("webhooks");
var queue = builder.AddRabbitMQ("rabbitmq");

builder.AddProject<Projects.Webhook_Api>("webhook-api")
    .WithReference(database)  // 自動注入 ConnectionStrings:webhooks
    .WithReference(queue);    // 自動注入 ConnectionStrings:rabbitmq
```

---

## 🧪 測試標準

### 測試專案組織

#### 1. 單元測試（tests/ 目錄）
- **Webhook.Api.Tests**: API 服務的單元測試
- **Webhook.Process.Tests**: 處理服務的單元測試
- 測試檔案命名：`<TargetClass>Tests.cs`（例如：`WebhookDispatcherTests.cs`）

#### 2. 整合測試
- **Webhook.Api.IntegrationTest**: API 的整合測試
- 使用 `Microsoft.AspNetCore.Mvc.Testing` 的 `WebApplicationFactory<Program>`
- 使用 **Testcontainers** 啟動真實的 PostgreSQL 容器

### 整合測試範例

```csharp
// Webhook.Api.IntegrationTest/Infrastructure/WebhookAppFactory.cs
public sealed class WebhookAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgresContainer = new PostgreSqlBuilder()
        .WithImage("postgres:17.2")
        .WithDatabase("webhooks")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Database", _postgresContainer.GetConnectionString());
    }

    public async Task InitializeAsync()
    {
        await _postgresContainer.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        await _postgresContainer.StopAsync();
    }
}
```

### 測試命名慣例
- 測試方法命名：`<MethodName>_<Scenario>_<ExpectedResult>`
- 範例：`DispatchAsync_ValidEvent_PublishesMessage`

### 如何執行測試

```bash
# 執行所有測試
dotnet test

# 執行特定專案的測試
dotnet test tests/Webhook.Api.Tests

# 執行整合測試
dotnet test Webhook.Api.IntegrationTest

# 執行測試並產生覆蓋率報告
dotnet test --collect:"XPlat Code Coverage"
```

### 測試相關套件
- **xUnit**: 測試框架
- **Microsoft.AspNetCore.Mvc.Testing**: ASP.NET Core 測試工具
- **Testcontainers.PostgreSql**: 容器化資料庫測試
- **WireMock.Net**: HTTP Mock 伺服器（用於模擬外部 Webhook 端點）
- **coverlet.collector**: 程式碼覆蓋率收集器

---

## 🚀 建置與部署

### 本地開發

#### 1. 環境需求
- **.NET 9.0 SDK**
- **Docker Desktop**（用於執行 PostgreSQL 與 RabbitMQ 容器）
- **IDE**: Visual Studio 2022 / Rider / VS Code

#### 2. 使用 .NET Aspire 啟動所有服務
```bash
# 在專案根目錄執行
cd Aspire/Webhook.AppHost
dotnet run
```

**Aspire 會自動：**
- 啟動 PostgreSQL 容器（帶 pgAdmin）
- 啟動 RabbitMQ 容器（帶管理介面）
- 啟動 Webhook.Api
- 啟動 Webhook.Process（3 個副本）
- 套用資料庫遷移（開發環境）
- 開啟 Aspire Dashboard（可觀測性儀表板）

#### 3. 手動啟動（不使用 Aspire）

**啟動依賴服務：**
```bash
# PostgreSQL
docker run --name postgres -e POSTGRES_PASSWORD=postgres -p 5432:5432 -d postgres:17.2

# RabbitMQ
docker run --name rabbitmq -p 5672:5672 -p 15672:15672 -d rabbitmq:3-management
```

**配置連線字串：**
```json
// appsettings.Development.json
{
  "ConnectionStrings": {
    "webhooks": "Host=localhost;Database=webhooks;Username=postgres;Password=postgres",
    "rabbitmq": "amqp://guest:guest@localhost:5672"
  }
}
```

**套用遷移：**
```bash
cd Webhook.Api
dotnet ef database update
```

**啟動服務：**
```bash
# 終端機 1
cd Webhook.Api
dotnet run

# 終端機 2
cd Webhook.Process
dotnet run
```

### 建置指令

```bash
# 還原依賴
dotnet restore

# 建置整個解決方案
dotnet build

# 建置特定專案（Release 模式）
dotnet build Webhook.Api/Webhook.Api.csproj -c Release

# 發布專案（用於部署）
dotnet publish Webhook.Api/Webhook.Api.csproj -c Release -o ./publish
```

### 資料庫遷移

```bash
# 新增遷移（在 Webhook.Api 目錄）
cd Webhook.Api
dotnet ef migrations add <MigrationName>

# 套用遷移
dotnet ef database update

# 回滾遷移
dotnet ef database update <PreviousMigrationName>

# 產生 SQL 腳本（用於生產環境）
dotnet ef migrations script -o migration.sql
```

### CI/CD 設定

**⚠️ 目前狀態**：專案尚未建立 CI/CD 管道。

**建議**：
1. 在 `.github/workflows/` 建立 GitHub Actions 工作流
2. 建議的工作流：
   - **build.yml**: 建置與測試
   - **test.yml**: 執行所有測試（包含整合測試）
   - **deploy.yml**: 部署到目標環境

**範例工作流結構**：
```yaml
# .github/workflows/build.yml
name: Build and Test

on:
  push:
    branches: [ main, develop ]
  pull_request:
    branches: [ main ]

jobs:
  build:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: 9.0.x
      - name: Restore dependencies
        run: dotnet restore
      - name: Build
        run: dotnet build --no-restore
      - name: Test
        run: dotnet test --no-build --verbosity normal
```

### 部署考量
- **容器化**：建議使用 Docker 容器部署
- **資料庫遷移**：建議在部署管道中產生 SQL 腳本，手動或自動執行
- **環境變數**：透過環境變數覆寫 `appsettings.json` 的連線字串
- **可觀測性**：確保 OpenTelemetry 配置指向生產環境的監控後端（如 Jaeger, Grafana）

---

## ✅ 最佳實踐

### Do's（應該做的事）

#### 1. 使用 Record 定義不可變資料
```csharp
// ✅ 推薦
public sealed record Order(Guid Id, string CustomerName, decimal Amount, DateTime CreatedAt);

// ❌ 避免
public class Order
{
    public Guid Id { get; set; }
    public string CustomerName { get; set; }
    // ...
}
```

#### 2. 使用主建構函式注入依賴
```csharp
// ✅ 推薦
internal sealed class WebhookDispatcher(IPublishEndpoint publishEndpoint)
{
    // 直接使用 publishEndpoint
}

// ❌ 避免
internal sealed class WebhookDispatcher
{
    private readonly IPublishEndpoint _publishEndpoint;
    
    public WebhookDispatcher(IPublishEndpoint publishEndpoint)
    {
        _publishEndpoint = publishEndpoint;
    }
}
```

#### 3. 使用 OpenTelemetry 追蹤關鍵操作
```csharp
using Activity? activity = DiagnosticConfig.Source.StartActivity($"{eventType} dispatch webhook");
activity?.AddTag("event.type", eventType);
// ... 執行操作
```

#### 4. 使用 Minimal API 保持端點簡潔
```csharp
app.MapPost("/orders", async (
    CreateOrderRequest request,
    WebhooksDbContext dbContext,
    WebhookDispatcher webhookDispatcher) =>
{
    // 邏輯實作
    return Results.Ok(order);
})
.WithTags("Orders");
```

#### 5. 在 Consumer 中妥善處理例外
```csharp
try
{
    // HTTP 請求邏輯
}
catch (Exception e)
{
    // 記錄失敗的交付嘗試
    var attempt = new WebhookDeliverAttempt { Success = false };
    await dbContext.SaveChangesAsync();
}
```

#### 6. 使用 AsNoTracking 進行唯讀查詢
```csharp
List<WebhookSubscription> subscriptions = await dbContext.Subscriptions
    .AsNoTracking() // ✅ 提升效能
    .Where(s => s.EventType == message.EventType)
    .ToListAsync();
```

### Don'ts（不應該做的事）

#### 1. ❌ 不要在 API 專案中執行長時間運行的任務
```csharp
// ❌ 避免
app.MapPost("/orders", async (...) =>
{
    // 建立訂單
    await dbContext.SaveChangesAsync();
    
    // ❌ 不要在這裡同步發送 Webhook
    foreach (var subscription in subscriptions)
    {
        await httpClient.PostAsync(subscription.Url, ...);
    }
});

// ✅ 正確做法：發布訊息讓背景服務處理
await webhookDispatcher.DispatchAsync("order.created", order);
```

#### 2. ❌ 不要在 Webhook.Process 中建立新的業務實體
- Webhook.Process 的職責是處理已發生的事件，不應建立新的 Order 或其他業務資料

#### 3. ❌ 不要直接在程式碼中寫死連線字串
```csharp
// ❌ 避免
options.UseNpgsql("Host=localhost;Database=webhooks;...");

// ✅ 正確做法
options.UseNpgsql(builder.Configuration.GetConnectionString("webhooks"));
```

#### 4. ❌ 不要在產生環境套用自動遷移
```csharp
// ❌ 避免在產生環境
await db.Database.MigrateAsync();

// ✅ 正確做法：僅在開發環境
if (app.Environment.IsDevelopment())
{
    await app.ApplyMigrations();
}
```

#### 5. ❌ 不要忽略 Webhook 交付失敗
- 目前系統記錄交付嘗試，但未實作重試機制（待改進）

---

## 📝 常見任務

### 1. 新增 API 端點

**步驟**：
1. 在 `Webhook.Api/Models/` 定義請求與回應模型：
```csharp
// Models/Product.cs
public sealed record Product(Guid Id, string Name, decimal Price);
public sealed record CreateProductRequest(string Name, decimal Price);
```

2. 在 `Program.cs` 中定義端點：
```csharp
app.MapPost("/products", async (
    CreateProductRequest request,
    WebhooksDbContext dbContext) =>
{
    var product = new Product(Guid.NewGuid(), request.Name, request.Price);
    dbContext.Products.Add(product);
    await dbContext.SaveChangesAsync();
    return Results.Ok(product);
})
.WithTags("Products");
```

3. 更新 `WebhooksDbContext`：
```csharp
public DbSet<Product> Products { get; set; }

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Product>(builder =>
    {
        builder.ToTable("products");
        builder.HasKey(p => p.Id);
    });
}
```

4. 建立資料庫遷移：
```bash
cd Webhook.Api
dotnet ef migrations add AddProductsTable
dotnet ef database update
```

### 2. 新增 MassTransit Consumer

**步驟**：
1. 在 `Webhook.Contracts/` 定義訊息契約：
```csharp
// Webhook.Contracts/ProductCreated.cs
namespace Webhook.Contracts;

public sealed record ProductCreated(Guid ProductId, string Name, decimal Price);
```

2. 在 `Webhook.Process/Services/` 建立 Consumer：
```csharp
// Services/ProductCreatedConsumer.cs
using MassTransit;
using Webhook.Contracts;

namespace Webhook.Process.Services;

internal sealed class ProductCreatedConsumer : IConsumer<ProductCreated>
{
    public async Task Consume(ConsumeContext<ProductCreated> context)
    {
        // 處理訊息邏輯
        ProductCreated message = context.Message;
        Console.WriteLine($"Product created: {message.Name}");
    }
}
```

3. 在 `Program.cs` 註冊 Consumer：
```csharp
builder.Services.AddMassTransit(busConfig =>
{
    busConfig.SetKebabCaseEndpointNameFormatter();
    busConfig.AddConsumer<WebhookDispatchedConsumer>();
    busConfig.AddConsumer<WebhookTriggeredConsumer>();
    busConfig.AddConsumer<ProductCreatedConsumer>(); // ✅ 新增這行
    
    busConfig.UsingRabbitMq((context, config) =>
    {
        config.Host(builder.Configuration.GetConnectionString("rabbitmq"));
        config.ConfigureEndpoints(context);
    });
});
```

### 3. 擴充 Webhook.Contracts

當需要新增新的訊息類型時：

```csharp
// Webhook.Contracts/OrderCancelled.cs
namespace Webhook.Contracts;

public sealed record OrderCancelled(Guid OrderId, string Reason, DateTime CancelledAt);
```

建置 `Webhook.Contracts` 專案後，參考它的專案會自動取得新契約。

### 4. 建立整合測試

**步驟**：
1. 在 `Webhook.Api.IntegrationTest/` 建立測試類別：
```csharp
// Tests/OrderEndpointsTests.cs
public class OrderEndpointsTests : IClassFixture<WebhookAppFactory>
{
    private readonly HttpClient _client;

    public OrderEndpointsTests(WebhookAppFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateOrder_ValidRequest_ReturnsOk()
    {
        // Arrange
        var request = new { CustomerName = "John Doe", Amount = 100.50m };

        // Act
        var response = await _client.PostAsJsonAsync("/orders", request);

        // Assert
        response.EnsureSuccessStatusCode();
        var order = await response.Content.ReadFromJsonAsync<Order>();
        Assert.NotNull(order);
        Assert.Equal("John Doe", order.CustomerName);
    }
}
```

2. 執行測試：
```bash
dotnet test Webhook.Api.IntegrationTest
```

### 5. 新增 OpenTelemetry 追蹤

在關鍵操作中新增追蹤：

```csharp
// 1. 定義 ActivitySource（通常在 OpenTelemetry/DiagnosticConfig.cs）
public static class DiagnosticConfig
{
    public const string ServiceName = "Webhook.Api";
    public static ActivitySource Source = new(ServiceName);
}

// 2. 在服務中使用
public async Task ProcessOrder(Order order)
{
    using Activity? activity = DiagnosticConfig.Source.StartActivity("Process Order");
    activity?.AddTag("order.id", order.Id);
    activity?.AddTag("order.amount", order.Amount);
    
    // 執行業務邏輯
}

// 3. 註冊 ActivitySource
builder.Services.AddOpenTelemetry()
    .WithTracing(trace =>
    {
        trace.AddSource(DiagnosticConfig.Source.Name);
    });
```

### 6. 新增 Aspire 服務

在 `Aspire/Webhook.AppHost/AppHost.cs` 中新增服務：

```csharp
var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("webhooks");

var queue = builder.AddRabbitMQ("rabbitmq")
    .WithDataVolume()
    .WithManagementPlugin();

// ✅ 新增 Redis
var cache = builder.AddRedis("redis")
    .WithDataVolume();

builder.AddProject<Projects.Webhook_Api>("webhook-api")
    .WithReference(database)
    .WithReference(queue)
    .WithReference(cache); // ✅ 參考 Redis
```

---

## 🔍 疑難排解

### 常見問題

#### 1. MassTransit 找不到 Consumer
**錯誤**：訊息發布後未被消費

**解決方案**：
- 確認 Consumer 已在 `AddMassTransit` 中註冊
- 檢查 RabbitMQ 管理介面（http://localhost:15672）確認 Queue 是否建立
- 確認 Consumer 的命名空間正確

#### 2. 資料庫遷移失敗
**錯誤**：`Unable to create migration` 或 `Database connection failed`

**解決方案**：
```bash
# 確認 PostgreSQL 運行中
docker ps | grep postgres

# 確認連線字串正確
cat appsettings.Development.json

# 清除並重建
dotnet ef database drop --force
dotnet ef database update
```

#### 3. Aspire 啟動失敗
**錯誤**：`Container failed to start`

**解決方案**：
- 確認 Docker Desktop 運行中
- 檢查 Port 未被佔用（5432, 5672, 15672）
- 清除舊容器：
```bash
docker rm -f $(docker ps -aq)
```

---

## 📚 延伸資源

- [.NET Aspire 官方文件](https://learn.microsoft.com/dotnet/aspire/)
- [MassTransit 文件](https://masstransit.io/)
- [Entity Framework Core 文件](https://learn.microsoft.com/ef/core/)
- [OpenTelemetry .NET](https://opentelemetry.io/docs/languages/net/)
- [Testcontainers for .NET](https://dotnet.testcontainers.org/)

---

**此文件反映了倉庫在 2026-02-08 的實際狀態。請在專案演進時持續更新此文件。**
