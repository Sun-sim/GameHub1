import axios from "axios";
import { defineStore } from "pinia";
import { ref } from "vue";
import { HubConnectionBuilder, type HubConnection } from "@microsoft/signalr";
import type { User } from "../types";
export const api = axios.create({ baseURL: "/api", timeout: 15000 });
const hubs = new Set<HubConnection>();
export function hub(name: "team-chat" | "private-chat") {
  const h = new HubConnectionBuilder()
    .withUrl("/hubs/" + name, {
      accessTokenFactory: () => useAuth().user?.token || "",
    })
    .withAutomaticReconnect()
    .build();
  hubs.add(h);
  return h;
}
export async function release(h: HubConnection) {
  hubs.delete(h);
  await h.stop();
}
export const useAuth = defineStore("auth", () => {
  const user = ref<User | null>(null);
  let expiryTimer: ReturnType<typeof setTimeout> | undefined;
  // 客户端按 exp 更新界面，服务端仍负责验证签名及权限。
  function scheduleExpiry(session: User) {
    clearTimeout(expiryTimer);
    const payload = session.token
      .split(".")[1]
      .replace(/-/g, "+")
      .replace(/_/g, "/");
    const expires = Number(JSON.parse(atob(payload)).exp) * 1000;
    if (!Number.isFinite(expires)) throw Error("无效的登录信息");
    expiryTimer = setTimeout(
      () => {
        if (user.value?.token === session.token) {
          clear();
          window.dispatchEvent(new Event("auth-expired"));
        }
      },
      Math.max(0, expires - Date.now()),
    );
  }
  try {
    const saved = JSON.parse(sessionStorage.getItem("session") || "null");
    if (saved?.token && saved.id) {
      scheduleExpiry(saved);
      user.value = saved;
    }
  } catch {
    sessionStorage.removeItem("session");
  }
  function save(u: User) {
    scheduleExpiry(u);
    user.value = u;
    sessionStorage.setItem("session", JSON.stringify(u));
  }
  function clear() {
    clearTimeout(expiryTimer);
    user.value = null;
    sessionStorage.removeItem("session");
    for (const h of hubs) void release(h);
  }
  return { user, save, clear };
});
api.interceptors.request.use((c) => {
  const token = useAuth().user?.token;
  if (token) c.headers.Authorization = "Bearer " + token;
  return c;
});
api.interceptors.response.use(
  (r) => r,
  (e) => {
    if (
      e.response?.status === 401 &&
      useAuth().user &&
      e.config?.headers?.Authorization === "Bearer " + useAuth().user?.token &&
      e.config?.url != "/auth/login"
    ) {
      useAuth().clear();
      window.dispatchEvent(new Event("auth-expired"));
    }
    return Promise.reject(e);
  },
);
export function reason(e: unknown) {
  if (axios.isAxiosError(e)) {
    const d = e.response?.data;
    if (typeof d === "string" && d.length < 250) return d;
    if (d?.errors) return Object.values(d.errors).flat().join(" ");
    const msg: Record<number, string> = {
      400: "请检查输入内容",
      401: "请重新登录",
      403: "当前账号没有此权限",
      404: "内容不存在",
      409: "当前状态不允许此操作",
      500: "服务器处理失败",
    };
    return (
      msg[e.response?.status || 0] ||
      (e.response
        ? `请求失败（HTTP ${e.response.status}），请重试`
        : "未收到接口响应，请检查网络和前端代理地址后重试")
    );
  }
  return e instanceof Error ? e.message : "操作失败，请重试";
}
