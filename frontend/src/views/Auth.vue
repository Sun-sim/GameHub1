<script setup lang="ts">
import { computed, ref } from "vue";
import { useRoute, useRouter } from "vue-router";
import { Gamepad2, Eye, EyeOff } from "lucide-vue-next";
import { api, reason, useAuth } from "../services/client";
import type { User } from "../types";
const route = useRoute(),
  router = useRouter(),
  auth = useAuth(),
  reg = computed(() => route.path === "/register"),
  username = ref(""),
  nickname = ref(""),
  password = ref(""),
  confirm = ref(""),
  show = ref(false),
  busy = ref(false),
  error = ref("");
async function submit() {
  if (busy.value) return;
  error.value = "";
  if (reg.value && password.value !== confirm.value) {
    error.value = "两次输入的密码不同";
    return;
  }
  busy.value = true;
  try {
    if (reg.value)
      await api.post("/auth/register", {
        username: username.value,
        password: password.value,
        nickname: nickname.value,
      });
    const { data } = await api.post<User>("/auth/login", {
      username: username.value,
      password: password.value,
    });
    auth.save(data);
    const next = String(route.query.next || "/");
    await router.replace(
      next.startsWith("/") && !next.startsWith("//") ? next : "/",
    );
  } catch (e) {
    error.value = reason(e);
  } finally {
    busy.value = false;
  }
}
</script>
<template>
  <main class="auth">
    <section class="panel narrow">
      <router-link class="brand" to="/"><Gamepad2 />GameHub</router-link>
      <h1>{{ reg ? "创建玩家账号" : "欢迎回到营地" }}</h1>
      <p v-if="route.query.expired">登录已过期，请重新登录。</p>
      <form @submit.prevent="submit">
        <label
          >用户名<input
            v-model.trim="username"
            required
            :minlength="reg ? 3 : 1"
            maxlength="50"
            autocomplete="username" /></label
        ><label v-if="reg"
          >昵称<input
            v-model.trim="nickname"
            required
            minlength="2"
            maxlength="30"
            autocomplete="nickname" /></label
        ><label
          >密码<span class="password"
            ><input
              v-model="password"
              required
              :minlength="reg ? 8 : 1"
              maxlength="128"
              :type="show ? 'text' : 'password'"
              :autocomplete="
                reg ? 'new-password' : 'current-password'
              " /><button
              type="button"
              :aria-label="show ? '隐藏密码' : '显示密码'"
              @click="show = !show"
            >
              <component :is="show ? EyeOff : Eye" /></button></span></label
        ><label v-if="reg"
          >确认密码<input
            v-model="confirm"
            required
            type="password"
            autocomplete="new-password"
        /></label>
        <p role="alert" v-if="error">{{ error }}</p>
        <button class="primary" :disabled="busy">
          {{
            busy ? "正在处理…" : reg ? "注册并登录" : "登录"
          }}</button><router-link
          :to="{
            path: reg ? '/login' : '/register',
            query: { next: route.query.next },
          }"
          >{{ reg ? "已有账号？去登录" : "没有账号？注册账号" }}</router-link
        >
      </form>
    </section>
  </main>
</template>
