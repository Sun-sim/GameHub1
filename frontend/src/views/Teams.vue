<script setup lang="ts">
import { onMounted, ref } from "vue";
import { Users, ChevronRight, Search, Radio, Compass } from "lucide-vue-next";
import { useRouter } from "vue-router";
import { api, reason, useAuth } from "../services/client";
import { time, type Page, type Team } from "../types";
const props = defineProps<{ compact?: boolean }>(),
  teams = ref<Team[]>([]),
  game = ref(""),
  keyword = ref(""),
  page = ref(1),
  pages = ref(0),
  loading = ref(true),
  error = ref("");
let seq = 0;
async function load(n = 1) {
  const s = ++seq;
  loading.value = true;
  error.value = "";
  try {
    const { data } = await api.get<Page<Team>>("/teams", {
      params: {
        page: n,
        pageSize: props.compact ? 4 : 10,
        game: game.value || undefined,
        keyword: keyword.value || undefined,
      },
    });
    if (seq === s) {
      teams.value = data.items;
      pages.value = data.totalPages;
      page.value = n;
    }
  } catch (e) {
    if (seq === s) error.value = reason(e);
  } finally {
    if (seq === s) loading.value = false;
  }
}
const router = useRouter(),
  auth = useAuth(),
  joining = ref(false),
  joinError = ref("");
async function join(t: Team) {
  if (!auth.user) {
    await router.push({ path: "/login", query: { next: "/teams/" + t.id } });
    return;
  }
  if (joining.value) return;
  joining.value = true;
  joinError.value = "";
  try {
    await api.post("/teams/" + t.id + "/join");
    await router.push("/lobby");
  } catch (e) {
    joinError.value = reason(e);
  } finally {
    joining.value = false;
  }
}
onMounted(() => load());
</script>
<template>
  <section>
    <div class="section-title">
      <h2><Radio />{{ compact ? "最新队伍招募" : "队伍招募" }}</h2>
      <router-link :to="compact ? '/teams' : '/teams/new'"
        >{{ compact ? "查看全部" : "创建队伍" }}<ChevronRight
      /></router-link>
    </div>
    <form v-if="!compact" class="filters" @submit.prevent="load()">
      <label>游戏名称<input v-model.trim="game" placeholder="所有游戏" /></label
      ><label
        >关键词<input
          v-model.trim="keyword"
          placeholder="搜索招募信息" /></label
      ><button class="primary"><Search />搜索</button>
    </form>
    <div v-if="loading" class="notice" role="status">正在获取招募…</div>
    <div v-else-if="error" class="notice" role="alert">
      {{ error }} <button @click="load(page)">重试</button>
    </div>
    <div v-else-if="!teams.length" class="notice">
      <Compass /><strong>暂无符合条件的招募</strong
      ><router-link to="/teams/new">发布队伍招募</router-link>
    </div>
    <p v-if="joinError" role="alert">{{ joinError }}</p>
    <article
      class="recruit"
      v-for="t in loading || error ? [] : teams"
      :key="t.id"
    >
      <div class="row">
        <span class="tag">{{ t.game }}</span><small>{{
          time(t.createdAt)
        }}</small>
      </div>
      <h3>
        <router-link :to="'/teams/' + t.id">{{ t.title }}</router-link>
      </h3>
      <p>{{ t.description }}</p>
      <small v-if="!compact">队长 ID · {{ t.creatorId }}</small>
      <div class="row">
        <span
          ><Users /> {{ t.memberCount }} / {{ t.maxPlayers }} 人 ·
          {{
            t.isClosed
              ? "已关闭"
              : t.memberCount >= t.maxPlayers
                ? "已满员"
                : "招募中"
          }}</span
        ><router-link :to="'/teams/' + t.id"
          >队伍详情 <ChevronRight /></router-link
        ><button
          v-if="!compact && auth.user?.id !== t.creatorId"
          :disabled="joining || t.isClosed || t.memberCount >= t.maxPlayers"
          @click="join(t)"
        >
          加入队伍
        </button>
      </div>
    </article>
    <div v-if="!compact && pages > 1" class="actions">
      <button :disabled="page === 1 || loading" @click="load(page - 1)">
        上一页</button
      >{{ page }} / {{ pages
      }}<button :disabled="page >= pages || loading" @click="load(page + 1)">
        下一页
      </button>
    </div>
  </section>
</template>
