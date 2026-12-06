<script setup lang="ts">
import { computed, ref, onMounted, onBeforeUnmount, nextTick } from "vue";
import { useRoute, useRouter } from "vue-router";
import axios from "axios";
import { api, reason, useAuth, hub, release } from "../services/client";
import { time, type Team, type Member, type Chat } from "../types";
const route = useRoute(),
  router = useRouter(),
  auth = useAuth(),
  mine = route.path === "/lobby",
  team = ref<Team>(),
  members = ref<Member[]>([]),
  log = ref<Chat[]>([]),
  box = ref<HTMLElement>(),
  body = ref(""),
  busy = ref(false),
  loading = ref(true),
  error = ref(""),
  notice = ref(""),
  status = ref("离线");
const owner = computed(() => team.value?.creatorId === auth.user?.id),
  joined = computed(() =>
    members.value.some((m) => m.userId === auth.user?.id),
  );
let active = true,
  seq = 0,
  conn: ReturnType<typeof hub> | undefined;
async function load() {
  const n = ++seq;
  error.value = "";
  try {
    const { data: t } = await api.get<Team>(
      "/teams/" + (mine ? "my-team" : route.params.id),
    );
    const r = await api.get<Member[]>("/teams/" + t.id + "/members");
    if (active && seq === n) {
      team.value = t;
      members.value = r.data;
    }
  } catch (e) {
    if (active && seq === n) {
      if (mine && axios.isAxiosError(e) && e.response?.status === 404) {
        team.value = undefined;
        members.value = [];
        log.value = [];
        if (conn) {
          void release(conn);
          conn = undefined;
        }
      } else error.value = reason(e);
    }
  } finally {
    loading.value = false;
  }
}
async function connect() {
  if (conn) await release(conn);
  if (!active || !team.value) return;
  const h = (conn = hub("team-chat"));
  status.value = "连接中";
  h.on("ReceiveMessage", async (m: Chat & { teamId: number }) => {
    if (m.teamId === team.value?.id) {
      log.value.push(m);
      await nextTick();
      box.value?.scrollTo(0, box.value.scrollHeight);
    }
  });
  h.on("TeamChanged", load);
  h.on("TeamRemoved", (id: number) => {
    if (id === team.value?.id) {
      notice.value = "你已离开该队伍";
      void load();
    }
  });
  h.onreconnecting(() => (status.value = "重连中"));
  h.onreconnected(() => {
    status.value = "已连接";
    void load();
  });
  h.onclose(() => {
    if (h === conn) status.value = "离线";
  });
  try {
    await h.start();
    status.value = "已连接";
    await load();
  } catch (e) {
    status.value = "离线";
    error.value = reason(e);
  }
}
onMounted(async () => {
  await load();
  if (active && mine && team.value) await connect();
});
onBeforeUnmount(() => {
  active = false;
  if (conn) void release(conn);
});
async function action(method: string, suffix: string, question = "") {
  if (!auth.user) {
    router.push({ path: "/login", query: { next: route.fullPath } });
    return;
  }
  if (!team.value || busy.value || (question && !window.confirm(question)))
    return;
  busy.value = true;
  error.value = "";
  try {
    await api.request({ method, url: "/teams/" + team.value.id + suffix });
    notice.value = "操作成功";
    if (suffix === "/join") await router.push("/lobby");
    else await load();
  } catch (e) {
    error.value = reason(e);
  } finally {
    busy.value = false;
  }
}
async function send() {
  if (!body.value.trim() || busy.value || !conn) return;
  busy.value = true;
  try {
    await conn.invoke("SendMessage", body.value.trim());
    body.value = "";
  } catch (e) {
    error.value = reason(e);
  } finally {
    busy.value = false;
  }
}
</script>
<template>
  <p v-if="error" role="alert">
    {{ error }} <button @click="load">重试</button>
  </p>
  <p role="status" v-if="notice">{{ notice }}</p>
  <div class="notice" v-if="loading">正在加载队伍…</div>
  <div class="notice" v-else-if="!team && !error">
    <h2>你还没有加入队伍</h2>
    <div class="actions">
      <router-link class="primary" to="/teams">寻找队友</router-link
      ><router-link class="button" to="/teams/new">创建队伍</router-link>
    </div>
  </div>
  <template v-if="team"
    ><section class="panel">
      <span class="tag">{{ team.game }}</span>
      <h1>{{ team.title }}</h1>
      <p>{{ team.description }}</p>
      <small
        >{{ time(team.createdAt) }} · {{ team.memberCount }} /
        {{ team.maxPlayers }} 人 ·
        {{
          team.isClosed
            ? "已关闭"
            : team.memberCount >= team.maxPlayers
              ? "已满员"
              : "招募中"
        }}</small
      >
      <div class="actions">
        <template v-if="mine && owner"
          ><router-link class="button" :to="'/teams/' + team.id + '/edit'"
            >编辑队伍</router-link
          ><button
            :disabled="busy"
            @click="action('patch', team.isClosed ? '/reopen' : '/close')"
          >
            {{ team.isClosed ? "重新开放" : "关闭招募" }}</button
          ><button
            :disabled="busy"
            @click="action('delete', '', '解散队伍并移除所有成员？')"
          >
            解散队伍
          </button></template
        ><button
          v-else-if="mine"
          :disabled="busy"
          @click="action('delete', '/leave', '确定退出队伍？')"
        >
          退出队伍</button
        ><router-link v-else-if="joined" class="primary" to="/lobby"
          >进入大厅</router-link
        ><button
          v-else
          class="primary"
          :disabled="
            busy || team.isClosed || team.memberCount >= team.maxPlayers
          "
          @click="action('post', '/join')"
        >
          加入队伍
        </button>
      </div>
    </section>
    <div class="homegrid">
      <section v-if="mine" class="panel">
        <div class="row">
          <h2>队伍聊天</h2>
          <small>{{ status }}</small>
        </div>
        <button v-if="status === '离线'" @click="connect">重新连接</button>
        <div class="chatlog" ref="box">
          <p v-if="!log.length">本次连接还没有消息</p>
          <div
            v-for="(m, i) in log"
            :key="i"
            :class="['bubble', { own: m.senderId === auth.user?.id }]"
          >
            <small>{{ m.nickname }} · {{ time(m.sentAt) }}</small>
            <p>{{ m.content }}</p>
          </div>
        </div>
        <form class="compose" @submit.prevent="send">
          <input
            v-model="body"
            aria-label="队伍消息"
            placeholder="和队友说点什么…"
            required
            maxlength="500"
          /><button
            class="primary"
            :disabled="busy || !body.trim() || status !== '已连接'"
          >
            发送
          </button>
        </form>
      </section>
      <section class="panel">
        <h2>队伍成员</h2>
        <div class="member" v-for="m in members" :key="m.userId">
          <span
            >{{ m.nickname }}
            <small>{{ m.isOwner ? "队长" : "成员" }}</small></span
          ><template v-if="m.userId !== auth.user?.id"
            ><router-link
              :to="{
                path: '/messages/' + m.userId,
                query: { name: m.nickname },
              }"
              >私聊</router-link
            ><button
              v-if="mine && owner"
              :disabled="busy"
              @click="
                action(
                  'delete',
                  '/members/' + m.userId,
                  '将「' + m.nickname + '」移出队伍？',
                )
              "
            >
              移出
            </button></template
          >
        </div>
      </section>
    </div></template
  >
</template>
