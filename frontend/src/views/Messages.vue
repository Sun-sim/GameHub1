<script setup lang="ts">
import {
  computed,
  nextTick,
  ref,
  watch,
  onMounted,
  onBeforeUnmount,
} from "vue";
import { useRoute } from "vue-router";
import { useInbox } from "../stores/inbox";
import { useAuth, api, reason } from "../services/client";
import { time, type Message, type Page } from "../types";
const inbox = useInbox(),
  auth = useAuth(),
  route = useRoute(),
  peer = Number(route.params.peer),
  self = auth.user?.id,
  chat = computed(() => inbox.list.find((c) => c.otherUserId === peer)),
  rows = computed(() =>
    inbox.messages.filter((m) => m.senderId === peer || m.receiverId === peer),
  );
const box = ref<HTMLElement>(),
  page = ref(0),
  pages = ref(0),
  loading = ref(false),
  busy = ref(false),
  body = ref(""),
  error = ref("");
let active = true,
  version = 0,
  reading = false;
async function history(n: number) {
  const id = chat.value?.id;
  if (!id) return;
  const v = ++version,
    el = box.value,
    height = el?.scrollHeight || 0;
  loading.value = true;
  try {
    const { data } = await api.get<Page<Message>>(
      "/private-chat/conversations/" + id + "/messages",
      { params: { page: n, pageSize: 20 } },
    );
    if (!active || v !== version || auth.user?.id !== self) return;
    inbox.merge(data.items);
    page.value = n;
    pages.value = data.totalPages;
    await nextTick();
    if (el) el.scrollTop = n === 1 ? el.scrollHeight : el.scrollHeight - height;
  } catch (e) {
    if (active) error.value = reason(e);
  } finally {
    if (v === version) {
      loading.value = false;
      void readVisible();
    }
  }
}
watch(
  () => [chat.value?.id, inbox.revision],
  () => history(1),
  { immediate: true },
);
// 只上报当前窗口中实际可见的收到的消息。
async function readVisible() {
  if (
    !active ||
    reading ||
    loading.value ||
    document.visibilityState !== "visible" ||
    !document.hasFocus() ||
    !box.value ||
    !chat.value
  )
    return;
  const bounds = box.value.getBoundingClientRect(),
    nodes = Array.from(
      box.value.querySelectorAll<HTMLElement>("[data-unread]"),
    );
  const last = nodes
    .filter((n) => {
      const r = n.getBoundingClientRect();
      return (
        r.bottom > Math.max(0, bounds.top) &&
        r.top < Math.min(innerHeight, bounds.bottom)
      );
    })
    .pop();
  if (!last) return;
  const id = Number(last.dataset.unread),
    c = chat.value.id;
  reading = true;
  try {
    await api.patch("/private-chat/conversations/" + c + "/read", null, {
      params: { lastReadMessageId: id },
    });
    if (active && self === auth.user?.id) {
      for (const m of rows.value)
        if (m.receiverId === self && m.id <= id) m.isRead = true;
      await inbox.refresh();
    }
  } catch (e) {
    if (active) error.value = reason(e);
  } finally {
    reading = false;
  }
}
function scroll() {
  if (
    box.value &&
    box.value.scrollTop < 2 &&
    !loading.value &&
    page.value > 0 &&
    page.value < pages.value
  )
    void history(page.value + 1);
  else void readVisible();
}
watch(
  () => rows.value.at(-1)?.id,
  async () => {
    const el = box.value;
    if (!el || loading.value) return;
    const near = el.scrollHeight - el.scrollTop - el.clientHeight < 100;
    await nextTick();
    if (near) el.scrollTop = el.scrollHeight;
    void readVisible();
  },
);
onMounted(() => {
  window.addEventListener("focus", readVisible);
  document.addEventListener("visibilitychange", readVisible);
});
onBeforeUnmount(() => {
  active = false;
  window.removeEventListener("focus", readVisible);
  document.removeEventListener("visibilitychange", readVisible);
});
async function send() {
  if (!body.value.trim() || busy.value) return;
  busy.value = true;
  error.value = "";
  try {
    await inbox.send(peer, body.value.trim());
    body.value = "";
    await nextTick();
    if (box.value) box.value.scrollTop = box.value.scrollHeight;
  } catch (e) {
    error.value = reason(e);
  } finally {
    busy.value = false;
  }
}
</script>
<template>
  <div class="section-title">
    <h1>私人消息</h1>
    <small
      >{{ inbox.status }}
      <button v-if="inbox.status === '离线'" @click="inbox.start">
        重新连接
      </button></small
    >
  </div>
  <p v-if="inbox.error || error" role="alert">
    {{ error || inbox.error }}
    <button
      @click="
        inbox.refresh();
        history(1);
      "
    >
      重试
    </button>
  </p>
  <div class="inbox">
    <section class="panel">
      <h2>会话</h2>
      <p v-if="!inbox.list.length">
        {{
          inbox.status === "连接中"
            ? "正在载入…"
            : "暂无会话，可从队伍成员列表发起私聊。"
        }}
      </p>
      <router-link
        v-for="c in inbox.list"
        :key="c.id"
        class="conversation"
        :to="'/messages/' + c.otherUserId"
        ><strong
          >{{ c.otherNickname }}
          <b v-if="c.unreadCount">{{ c.unreadCount }}</b></strong
        ><small>{{ time(c.lastMessageAt) }}</small>
        <p>{{ c.lastMessage }}</p></router-link
      >
    </section>
    <section class="panel" v-if="peer > 0 && peer !== self">
      <h2>{{ chat?.otherNickname || route.query.name || "玩家 " + peer }}</h2>
      <div class="chatlog" ref="box" @scroll="scroll">
        <button
          v-if="page < pages"
          :disabled="loading"
          @click="history(page + 1)"
        >
          载入更早消息
        </button>
        <p v-if="loading">正在读取聊天记录…</p>
        <p v-else-if="!rows.length">发送第一条消息，开始聊天。</p>
        <div
          v-for="m in rows"
          :key="m.id"
          :data-unread="!m.isRead && m.receiverId === self ? m.id : undefined"
          :class="['bubble', { own: m.senderId === self }]"
        >
          <small>{{ m.nickname }} · {{ time(m.sentAt) }}</small>
          <p>{{ m.content }}</p>
          <small v-if="m.senderId === self">{{
            m.isRead ? "已读" : "未读"
          }}</small>
        </div>
      </div>
      <form class="compose" @submit.prevent="send">
        <input
          v-model="body"
          maxlength="500"
          aria-label="私人消息"
          placeholder="输入消息…"
          required
        /><button
          class="primary"
          :disabled="busy || !body.trim() || inbox.status !== '已连接'"
        >
          发送
        </button>
      </form>
    </section>
    <div v-else class="notice">选择一个会话查看消息</div>
  </div>
</template>
