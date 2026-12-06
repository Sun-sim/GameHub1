<script setup lang="ts">
import { watch, ref } from "vue";
import { useRouter, useRoute } from "vue-router";
import {
  Gamepad2,
  House,
  Compass,
  Flag,
  MessagesSquare,
  Mail,
  UserRound,
  LogOut,
  Menu,
  PanelLeftClose,
} from "lucide-vue-next";
import { useAuth } from "./services/client";
import { useInbox } from "./stores/inbox";
const auth = useAuth(),
  inbox = useInbox(),
  route = useRoute(),
  router = useRouter(),
  open = ref(false);
const nav = [
  { path: "/", label: "首页", icon: House },
  { path: "/teams", label: "寻找队友", icon: Compass },
  { path: "/lobby", label: "我的队伍", icon: Flag },
  { path: "/community", label: "游戏社区", icon: MessagesSquare },
  { path: "/messages", label: "私人消息", icon: Mail },
  { path: "/profile", label: "个人信息", icon: UserRound },
];
watch(
  () => auth.user?.token,
  () => {
    if (auth.user) void inbox.start();
    else inbox.clear();
  },
  { immediate: true, flush: "sync" },
);
watch(
  () => route.fullPath,
  () => {
    open.value = false;
  },
);
function logout() {
  auth.clear();
  router.push("/");
}
</script>
<template>
  <router-view
    v-if="['/login', '/register', '/camp'].includes(route.path)"
    :key="route.path"
  />
  <div v-else class="shell">
    <aside :class="{ open }">
      <router-link class="brand" to="/"><Gamepad2 />GameHub</router-link>
      <nav aria-label="主导航">
        <router-link
          v-for="n in nav"
          :key="n.path"
          :to="n.path"
          :class="{
            'router-link-active':
              n.path !== '/' && route.path.startsWith(n.path + '/'),
          }"
          ><component :is="n.icon" />{{ n.label
          }}<b v-if="n.path === '/messages' && inbox.unread">{{
            inbox.unread
          }}</b></router-link
        >
      </nav>
      <div class="sidefoot"><Gamepad2 /> 玩家社区</div>
    </aside>
    <button
      v-if="open"
      class="scrim"
      aria-label="关闭导航"
      @click="open = false"
    ></button>
    <div class="workspace">
      <header>
        <button
          class="mobile"
          aria-label="切换导航"
          :aria-expanded="open"
          @click="open = !open"
        >
          <component :is="open ? PanelLeftClose : Menu" /></button
        ><strong v-if="route.path !== '/'">{{ route.name }}</strong>
        <div class="header-right">
          <router-link to="/messages" aria-label="私人消息"
            ><Mail /><b v-if="inbox.unread">{{ inbox.unread }}</b></router-link
          ><router-link :to="auth.user ? '/profile' : '/login'"
            ><span class="avatar">{{ auth.user?.nickname[0] || "G" }}</span
            >{{ auth.user?.nickname || "登录" }}</router-link
          ><button v-if="auth.user" aria-label="退出登录" @click="logout">
            <LogOut />
          </button>
        </div>
      </header>
      <main><router-view :key="route.fullPath" /></main>
    </div>
  </div>
</template>
