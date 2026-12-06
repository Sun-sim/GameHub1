import { createRouter, createWebHistory } from "vue-router";
import { useAuth } from "./services/client";
const views = import.meta.glob("./views/*.vue");
const page = (path: string, name: string, view: string, auth = false) => ({
  path,
  name,
  component: views["./views/" + view + ".vue"],
  meta: { auth },
});
export const router = createRouter({
  history: createWebHistory(),
  routes: [
    page("/", "首页", "Home"),
    page("/camp", "浮岛营地", "Camp"),
    page("/teams", "寻找队友", "Teams"),
    page("/teams/new", "创建队伍", "TeamForm", true),
    page("/teams/:id/edit", "编辑队伍", "TeamForm", true),
    page("/teams/:id", "队伍详情", "Lobby"),
    page("/lobby", "我的队伍", "Lobby", true),
    page("/community", "游戏社区", "Community"),
    page("/community/new", "发布帖子", "Post", true),
    page("/community/:id/edit", "编辑帖子", "Post", true),
    page("/community/:id", "帖子详情", "Post"),
    page("/messages/:peer?", "私人消息", "Messages", true),
    page("/profile", "个人信息", "Profile", true),
    page("/login", "登录", "Auth"),
    page("/register", "注册", "Auth"),
    { path: "/:pathMatch(.*)*", redirect: "/" },
  ],
});
router.beforeEach((to) => {
  document.title = String(to.name) + " · GameHub";
  if (to.meta.auth && !useAuth().user)
    return { path: "/login", query: { next: to.fullPath } };
});
window.addEventListener("auth-expired", () =>
  router.replace({
    path: "/login",
    query: { next: router.currentRoute.value.fullPath, expired: "1" },
  }),
);
