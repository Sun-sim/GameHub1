<script setup lang="ts">
import { useAuth } from "../services/client";
import { time } from "../types";
import { useRouter } from "vue-router";
const auth = useAuth(),
  router = useRouter();
function logout() {
  auth.clear();
  router.replace("/");
}
</script>
<template>
  <section v-if="auth.user" class="panel narrow">
    <span class="avatar">{{ auth.user.nickname[0] }}</span>
    <h1>{{ auth.user.nickname }}</h1>
    <dl>
      <dt>用户 ID</dt>
      <dd>{{ auth.user.id }}</dd>
      <dt>用户名</dt>
      <dd>{{ auth.user.username }}</dd>
      <dt>注册时间</dt>
      <dd>{{ time(auth.user.createdAt) }}</dd>
    </dl>
    <div class="actions">
      <router-link class="button" to="/lobby">我的队伍</router-link
      ><router-link class="button" to="/messages">私人消息</router-link
      ><button @click="logout">退出登录</button>
    </div>
  </section>
</template>
