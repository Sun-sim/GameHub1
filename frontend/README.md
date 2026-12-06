# GameHub 玩家营地

GameHub 的独立 Vue 3 + TypeScript 前端。首页的招募与社区帖子取自本机 ASP.NET Core 服务。浮空营地插画由项目原创，存放在 `public/camp.svg`。

## 本地启动

1. 用能构建 .NET 10 项目的 Visual Studio 打开仓库根目录的 `GameHub.slnx`。选择 GameHub 启动项目和 **http** 配置，按 Ctrl+F5。默认地址为 `http://localhost:5169`，开发文档位于 `/scalar/v1`。如果 Visual Studio 2022 无法加载项目，可以在仓库根目录运行 `dotnet run --project GameHub/GameHub.csproj --launch-profile http`。
2. 后端需要可访问的 SQL Server、有效的服务端 JWT 配置和已应用的项目迁移。请核对自己的开发数据库连接。签名密钥和数据库连接串只放在服务端。
3. 在 `frontend` 目录运行下列命令。验证环境为 Node.js 24 和 npm 11。

```powershell
npm.cmd ci
npm.cmd run dev
```

打开 Vite 输出的本机地址，默认是 http://localhost:5173 。后端监听其他端口时，将 `.env.example` 复制为 `.env.local`，设置 `BACKEND_URL` 后重启 Vite。该变量由开发代理读取。

```powershell
npm run typecheck
npm run build
```

生产构建输出在 `dist/`。上线时，静态宿主需为前端路由回退到 index.html，并优先把 `/api`、`/hubs` 转发给 ASP.NET Core。Hub 路由要支持 WebSocket 升级。使用 HTTPS。Vite 开发代理只用于开发。

Visual Studio 选择 **https** 启动配置时，在 `.env.local` 中填写 `BACKEND_URL=https://localhost:7159` 并重启 Vite。开发脚本使用 Node.js 24 的系统证书支持，Windows 应已信任当前 ASP.NET Core 开发证书。如果改用 **http** 配置，请相应改回 `http://localhost:5169`。

## 项目结构

| 位置 | 职责 |
| --- | --- |
| src/App.vue、src/router.ts | 应用导航、响应式布局、页面标题和认证守卫 |
| src/views | 首页、身份认证、个人中心、招募、队伍表单、大厅、私聊、社区与帖子 |
| src/types.ts | HTTP 和 SignalR 数据类型、UTC 时间显示 |
| src/services/client.ts | Axios、JWT 会话、错误提示、Hub 连接的创建与释放 |
| src/stores/inbox.ts | 私聊会话、未读数、按 ID 合并的消息与重连刷新 |
| src/style.css、public/camp.svg | Tailwind 入口、视觉规范和原创插画 |

## 页面与后端契约

以下 HTTP 路径都以 `/api` 开头。列表分页返回 items、page、pageSize、totalCount 和 totalPages。

| 页面或操作 | HTTP 方法与路径 |
| --- | --- |
| 注册和登录 | POST /auth/register、POST /auth/login |
| 个人信息 | 使用 login 返回的 id、username、nickname、createdAt |
| 首页和招募列表 | GET /teams，参数 game、keyword、page、pageSize，按服务端创建时间倒序 |
| 队伍详情和成员 | GET /teams/{id}、GET /teams/{id}/members |
| 我的队伍 | GET /teams/my-team，未加入时返回 404 |
| 创建、编辑、解散 | POST /teams、PUT /teams/{id}、DELETE /teams/{id} |
| 加入、退出、踢人 | POST /teams/{id}/join、DELETE /teams/{id}/leave、DELETE /teams/{id}/members/{userId} |
| 关闭、重新招募 | PATCH /teams/{id}/close、PATCH /teams/{id}/reopen |
| 私聊列表和分页历史 | GET /private-chat/conversations、GET /private-chat/conversations/{id}/messages?page=1&pageSize=20 |
| 上报已读 | PATCH /private-chat/conversations/{id}/read?lastReadMessageId=… |
| 社区信息流、帖子详情 | GET /posts（keyword、page、pageSize）、GET /posts/{id} |
| 发布、编辑、删除 | POST /posts、PUT /posts/{id}、DELETE /posts/{id} |
| 评论 | GET 或 POST /posts/{id}/comments、DELETE /posts/{id}/comments/{commentId} |
| 点赞状态、点赞、取消 | GET、PUT、DELETE /posts/{id}/like |

| Hub | 客户端调用 | 服务端事件 |
| --- | --- | --- |
| /hubs/team-chat | SendMessage(message) | ReceiveMessage、TeamChanged、TeamRemoved |
| /hubs/private-chat | SendPrivateMessage(receiverId, message) | ReceivePrivateMessage、MessagesRead |

队伍大厅只显示当前连接收到的消息。私聊从服务端分页读取历史，按消息 ID 去重。打开新聊天对象后可以直接发出第一条消息。会话列表从服务端更新，读取位置依据当前可见、已获得焦点的聊天窗口上报。

## 会话与权限

Pinia 管理当前登录状态。sessionStorage 在本标签页刷新后恢复 JWT 和基本资料，同源脚本能够读取其中的数据，因此必须防范 XSS。页面通过 Vue 文本绑定展示帖子和消息。登录过期或退出时清理会话和连接。队长、作者、成员资格及操作权限始终由后端验证。

## 联调记录

- 完成依赖安装、Vue TypeScript 类型检查、Vite 生产构建以及 ASP.NET Core 编译。
- 通过本机开发代理验证首页、真实招募列表、社区列表和未登录时的认证响应。浏览器打开招募、社区、注册及受保护的大厅路由，并检查 390px 与 1440px 宽度。
- 在独立 LocalDB 测试库运行项目迁移，使用两个测试用户验证注册、登录、组队、成员变化、退出、解散、帖子和评论增删、编辑及点赞切换。
- 通过真实 SignalR 客户端验证队聊、私聊、私聊历史、已读回执和被踢出队通知。
- 尚需双浏览器人工检查长历史的滚动位置、多标签同时阅读、网络中断恢复、手机软键盘和生产反向代理部署。集成测试产生的测试库名称以 GameHubWebTest 开头，使用开发者 Windows 账户的 LocalDB，业务数据库未写入测试数据。
