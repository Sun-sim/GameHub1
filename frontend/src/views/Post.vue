<script setup lang="ts">
import { ref, onMounted } from "vue";
import { useRoute, useRouter } from "vue-router";
import { api, reason, useAuth } from "../services/client";
import { time, type Post, type Reply, type Page } from "../types";
const auth = useAuth(),
  route = useRoute(),
  router = useRouter(),
  id = route.params.id,
  path = "/posts/" + id,
  edit = route.name === "编辑帖子",
  create = route.name === "发布帖子",
  form = edit || create;
const post = ref<Post>(),
  comments = ref<Reply[]>([]),
  page = ref(1),
  pages = ref(0),
  liked = ref(false),
  title = ref(""),
  content = ref(""),
  reply = ref(""),
  busy = ref(false),
  ready = ref(create),
  error = ref(""),
  notice = ref("");
async function load(n = 1) {
  if (create) return;
  ready.value = false;
  error.value = "";
  try {
    const p = (await api.get<Post>(path)).data;
    post.value = p;
    if (edit) {
      if (p.authorId !== auth.user?.id) throw Error("只有作者可以编辑帖子");
      title.value = p.title;
      content.value = p.content;
    } else {
      const r = (
        await api.get<Page<Reply>>(path + "/comments", {
          params: { page: n, pageSize: 20 },
        })
      ).data;
      comments.value = r.items;
      page.value = n;
      pages.value = r.totalPages;
      if (n > 1 && !r.items.length) {
        await load(n - 1);
        return;
      }
      if (auth.user)
        liked.value = (
          await api.get<{ isLiked: boolean }>(path + "/like")
        ).data.isLiked;
    }
    ready.value = true;
  } catch (e) {
    error.value = reason(e);
  }
}
async function act(task: () => Promise<void>) {
  if (busy.value) return;
  if (!auth.user) {
    await router.push({ path: "/login", query: { next: route.fullPath } });
    return;
  }
  busy.value = true;
  error.value = "";
  notice.value = "";
  try {
    await task();
  } catch (e) {
    error.value = reason(e);
  } finally {
    busy.value = false;
  }
}
function save() {
  return act(async () => {
    const data = { title: title.value, content: content.value };
    const r = edit
      ? await api.put<Post>(path, data)
      : await api.post<Post>("/posts", data);
    await router.replace("/community/" + r.data.id);
  });
}
function like() {
  return act(async () => {
    if (liked.value) await api.delete(path + "/like");
    else await api.put(path + "/like");
    await load(page.value);
  });
}
function comment() {
  return act(async () => {
    await api.post(path + "/comments", { content: reply.value });
    reply.value = "";
    notice.value = "评论已发布";
    await load(1);
  });
}
function remove(cid?: number) {
  if (!window.confirm(cid ? "删除这条评论？" : "删除这个帖子及其评论？"))
    return;
  return act(async () => {
    await api.delete(cid ? path + "/comments/" + cid : path);
    if (cid) {
      notice.value = "评论已删除";
      await load(page.value);
    } else await router.replace("/community");
  });
}
onMounted(() => load());
</script>
<template>
  <router-link to="/community">返回游戏社区</router-link>
  <p role="alert" v-if="error">
    {{ error }} <button v-if="!ready" @click="load(page)">重试</button>
  </p>
  <p v-if="notice" role="status">{{ notice }}</p>
  <p v-if="!ready && !error">正在加载…</p>
  <section v-if="form && ready" class="panel narrow">
    <h1>{{ route.name }}</h1>
    <form @submit.prevent="save">
      <label
        >帖子标题<input v-model.trim="title" required maxlength="100" /></label
      ><label
        >正文<textarea
          v-model.trim="content"
          rows="9"
          required
          maxlength="5000"
        ></textarea></label
      ><small>{{ content.length }} / 5000</small
      ><button class="primary" :disabled="busy || !content || !title">
        {{ edit ? "保存修改" : "发布帖子" }}
      </button>
    </form>
  </section>
  <template v-if="post && !form"
    ><article class="panel">
      <h1>{{ post.title }}</h1>
      <p>
        {{ post.authorNickname }} · {{ time(post.createdAt) }}
        <small v-if="post.updatedAt">编辑于 {{ time(post.updatedAt) }}</small>
      </p>
      <p class="prose">{{ post.content }}</p>
      <div class="actions">
        <button :disabled="busy || !ready" :aria-pressed="liked" @click="like">
          {{ liked ? "取消点赞" : "点赞" }} · {{ post.likeCount }}</button
        ><template v-if="auth.user?.id === post.authorId"
          ><router-link class="button" :to="route.path + '/edit'"
            >编辑帖子</router-link
          ><button :disabled="busy" @click="remove()">
            删除帖子
          </button></template
        ><router-link
          v-else
          :to="{
            path: '/messages/' + post.authorId,
            query: { name: post.authorNickname },
          }"
          >私聊作者</router-link
        >
      </div>
    </article>
    <section class="panel discussion">
      <h2>评论 ({{ post.commentCount }})</h2>
      <form @submit.prevent="comment">
        <label
          >发表评论<textarea
            v-model.trim="reply"
            rows="2"
            maxlength="500"
            required
          ></textarea></label
        ><button :disabled="busy || !reply" class="primary">发布评论</button>
      </form>
      <p v-if="ready && !comments.length">还没有评论</p>
      <div v-for="c in comments" :key="c.id" class="reply">
        <strong>{{ c.nickname }}</strong> <small>{{ time(c.createdAt) }}</small>
        <p class="prose">{{ c.content }}</p>
        <button
          v-if="auth.user?.id === c.userId"
          :disabled="busy"
          @click="remove(c.id)"
        >
          删除评论</button
        ><router-link
          v-else
          :to="{ path: '/messages/' + c.userId, query: { name: c.nickname } }"
          >私聊</router-link
        >
      </div>
      <div v-if="pages > 1" class="actions">
        <button
          :disabled="busy || !ready || page === 1"
          @click="load(page - 1)"
        >
          上一页</button
        >{{ page }} / {{ pages
        }}<button
          :disabled="busy || !ready || page >= pages"
          @click="load(page + 1)"
        >
          下一页
        </button>
      </div>
    </section></template
  >
</template>
