<script setup lang="ts">
import { ref, onMounted } from "vue";
import { MessagesSquare, Heart, MessageCircle } from "lucide-vue-next";
import { api, reason, useAuth } from "../services/client";
import { time, type Post, type Page } from "../types";
const props = defineProps<{ compact?: boolean }>(),
  posts = ref<Post[]>([]),
  likes = ref<number[]>([]),
  keyword = ref(""),
  page = ref(1),
  pages = ref(0),
  loading = ref(true),
  error = ref("");
async function load(n = 1) {
  if (n < 1) return;
  loading.value = true;
  error.value = "";
  try {
    const { data } = await api.get<Page<Post>>("/posts", {
      params: {
        page: n,
        pageSize: props.compact ? 3 : 10,
        keyword: keyword.value,
      },
    });
    posts.value = data.items;
    page.value = n;
    pages.value = data.totalPages;
    likes.value = useAuth().user
      ? await Promise.all(
          data.items.map(async (p) =>
            (await api.get<{ isLiked: boolean }>("/posts/" + p.id + "/like"))
              .data.isLiked
              ? p.id
              : 0,
          ),
        )
      : [];
  } catch (e) {
    error.value = reason(e);
  } finally {
    loading.value = false;
  }
}
onMounted(() => load());
</script>
<template>
  <section>
    <div class="section-title">
      <h2><MessagesSquare />{{ compact ? "最新社区帖子" : "游戏社区" }}</h2>
      <router-link :to="compact ? '/community' : '/community/new'">{{
        compact ? "浏览社区" : "发布帖子"
      }}</router-link>
    </div>
    <form v-if="!compact" class="filters" @submit.prevent="load()">
      <label
        >关键词<input v-model.trim="keyword" placeholder="搜索帖子" /></label
      ><button class="primary" :disabled="loading">搜索</button>
    </form>
    <div v-if="loading" class="notice">正在读取帖子…</div>
    <div v-else-if="error" class="notice" role="alert">
      {{ error }}<button @click="load(page)">重试</button>
    </div>
    <div v-else-if="!posts.length" class="notice">
      <strong>{{ keyword ? "没有匹配的帖子" : "还没有帖子" }}</strong
      ><router-link to="/community/new">发布帖子</router-link>
    </div>
    <article v-else v-for="p in posts" :key="p.id" class="recruit">
      <small>{{ p.authorNickname }} · {{ time(p.createdAt) }}</small>
      <h3>
        <router-link :to="'/community/' + p.id">{{ p.title }}</router-link>
      </h3>
      <p class="excerpt">{{ p.content }}</p>
      <div class="row">
        <span
          ><Heart :fill="likes.includes(p.id) ? 'currentColor' : 'none'" />
          {{ p.likeCount }}　<MessageCircle /> {{ p.commentCount }}</span
        ><router-link :to="'/community/' + p.id">查看讨论</router-link>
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
