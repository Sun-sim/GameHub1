<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from "vue";
import {
  ArrowUpRight,
  Flag,
  Plus,
  UserRound,
  MessageCircle,
  BookOpen,
  Signpost,
} from "lucide-vue-next";
import { api, reason } from "../services/client";
import { bridgeLights, campArt, campLantern, islandViewBox } from "../campArt";
import { time, type Team, type Post, type Page } from "../types";
import "./camp-home.css";

import { useRouter } from "vue-router";
import BridgeCrossing from "../components/BridgeCrossing.vue";
import CampOpening from "../components/CampOpening.vue";
const opening = ref(false);
const lantern = ref<SVGCircleElement>();
const islandArt = ref<SVGSVGElement>();
const island = ref<HTMLElement>();
const night = ref<HTMLElement>();
const bridgeOrigin = ref<DOMRect>();
const crossing = ref(false);
const router = useRouter();
let campAssets: Promise<unknown> | undefined;
let activeHome = true;

function prepareCamp() {
  return (campAssets ??= Promise.allSettled([
    import("./Camp.vue"),
    ...[campArt.distance, campArt.tavern].map((src) => {
      const image = new Image();
      image.src = src;
      return image.decode();
    }),
  ]));
}
function traceMap(event: PointerEvent) {
  if (
    event.pointerType !== "mouse" ||
    !island.value ||
    matchMedia("(prefers-reduced-motion: reduce)").matches
  )
    return;
  const area = island.value.getBoundingClientRect();
  const x = (event.clientX - area.left) / area.width - 0.5;
  const y = (event.clientY - area.top) / area.height - 0.5;
  island.value.style.setProperty("--pointer-x", x * 10 + "px");
  island.value.style.setProperty("--pointer-y", y * 7 + "px");
  night.value?.style.setProperty("--sky-x", x * 3 + "px");
  night.value?.style.setProperty("--sky-y", y * 2 + "px");
}
function resetMap() {
  island.value?.style.removeProperty("--pointer-x");
  island.value?.style.removeProperty("--pointer-y");
  night.value?.style.removeProperty("--sky-x");
  night.value?.style.removeProperty("--sky-y");
}
async function enterCamp() {
  if (crossing.value) return;
  crossing.value = true;
  await prepareCamp();
  if (!activeHome) return;
  if (!island.value || matchMedia("(prefers-reduced-motion: reduce)").matches) {
    await arriveAtCamp();
    return;
  }
  bridgeOrigin.value = islandArt.value?.getBoundingClientRect();
  if (!bridgeOrigin.value) await arriveAtCamp();
}
async function arriveAtCamp() {
  try {
    await router.push("/camp");
  } finally {
    bridgeOrigin.value = undefined;
    crossing.value = false;
  }
}
onBeforeUnmount(() => {
  activeHome = false;
});
const teams = ref<Team[]>([]),
  posts = ref<Post[]>([]);
const teamsBusy = ref(true),
  postsBusy = ref(true);
const teamError = ref(""),
  postError = ref("");
const selected = ref<number>(),
  preview = ref<number>();
const active = computed(() => preview.value ?? selected.value);
const detail = computed(() => teams.value.find((t) => t.id === selected.value));
// 坐标对应插画坐标系，只用作三个营位的展示锚点。
const sites = [
  { x: 26, y: 45 },
  { x: 70, y: 26 },
  { x: 65, y: 66 },
];
function choose(id: number) {
  selected.value = id;
  preview.value = undefined;
}
function endPreview(id: number) {
  if (preview.value === id) preview.value = undefined;
}
async function loadTeams() {
  teamsBusy.value = true;
  teamError.value = "";
  try {
    const { data } = await api.get<Page<Team>>("/teams", {
      params: { page: 1, pageSize: 3 },
    });
    teams.value = data.items.filter((t) => !t.isClosed).slice(0, 3);
  } catch (e) {
    teamError.value = reason(e);
  } finally {
    teamsBusy.value = false;
  }
}
async function loadPosts() {
  postsBusy.value = true;
  postError.value = "";
  try {
    posts.value = (
      await api.get<Page<Post>>("/posts", { params: { page: 1, pageSize: 3 } })
    ).data.items;
  } catch (e) {
    postError.value = reason(e);
  } finally {
    postsBusy.value = false;
  }
}
onMounted(() => {
  void loadTeams();
  void loadPosts();
  void prepareCamp();
});
</script>
<template>
  <div class="camp-home" :class="{ 'opening-active': opening }">
    <section ref="night" class="night" aria-labelledby="camp-title">
      <svg
        class="sky"
        viewBox="0 0 640 260"
        preserveAspectRatio="none"
        aria-hidden="true"
      >
        <image :href="campArt.distance" width="640" height="260" preserveAspectRatio="xMinYMid slice" />
      </svg>
      <div class="clearing">
        <div class="invitation">
          <h1 id="camp-title">夜间组队营地</h1>
          <p>挑一面队旗，遇见今晚的队友。</p>
          <router-link class="make-team" to="/teams/new"
            ><Plus />创建队伍</router-link
          >
        </div>
        <div
          ref="island"
          class="islands"
          @pointermove="traceMap"
          @pointerleave="resetMap"
        >
          <svg
            ref="islandArt"
            :viewBox="islandViewBox"
            aria-hidden="true"
          >
            <image :href="campArt.islands" width="1774" height="887" />
            <g class="tent-lantern" :transform="'translate(' + campLantern.x + ' ' + campLantern.y + ')'">
              <path d="M0 4v32m0-29h7" stroke="#78624e" stroke-width="4" />
              <circle ref="lantern" cx="0" cy="0" r="6" fill="#ffda90" />
            </g>
            <g class="home-bridge-lights" aria-hidden="true">
              <circle v-for="light in bridgeLights" :key="light.x" :cx="light.x" :cy="light.y" r="7" />
            </g>
          </svg>
          <button
            v-for="(t, i) in teams"
            :key="t.id"
            class="camp-flag"
            :style="{
              left: sites[i].x + '%',
              top: sites[i].y + '%',
            }"
            :class="{ lit: active === t.id }"
            :aria-label="'选择队伍：' + t.title"
            aria-controls="camp-detail"
            :aria-expanded="selected === t.id"
            @pointerenter="preview = t.id"
            @pointerleave="endPreview(t.id)"
            @focus="preview = t.id"
            @blur="endPreview(t.id)"
            @keydown.enter.prevent="choose(t.id)"
            @click="choose(t.id)"
          >
            <svg
              viewBox="0 0 42 50"
              aria-hidden="true"
              shape-rendering="crispEdges"
            >
              <path d="M11 4h3v43h-3z" fill="#d6bd91" />
              <path class="cloth" d="M14 6h23l-5 6 5 5H14z" />
              <path d="M5 40h5v7H5z" class="lamp" />
            </svg>
          </button>
          <button
            type="button"
            class="camp-entry"
            :aria-busy="crossing"
            @click="enterCamp"
          >
            <Signpost /> 进入营地
          </button>
        </div>
      </div>
      <div class="sign">
        <div class="sign-heading">
          <h2><Flag />营地招募板</h2>
          <router-link to="/teams">查看全部 <ArrowUpRight /></router-link>
        </div>
        <p v-if="teamsBusy" role="status">正在查看营地…</p>
        <p v-else-if="teamError" role="alert">
          {{ teamError }} <button @click="loadTeams">重试</button>
        </p>
        <div v-else-if="!teams.length" class="vacant">
          <p>今晚的营地还没有挂旗。</p>
          <router-link to="/teams/new"
            >创建第一支队伍 <ArrowUpRight
          /></router-link>
        </div>
        <div v-else class="roster">
          <button
            v-for="t in teams"
            :key="t.id"
            class="squad"
            :class="{ highlight: active === t.id }"
            aria-controls="camp-detail"
            :aria-expanded="selected === t.id"
            @pointerenter="preview = t.id"
            @pointerleave="endPreview(t.id)"
            @focus="preview = t.id"
            @blur="endPreview(t.id)"
            @keydown.enter.prevent="choose(t.id)"
            @click="choose(t.id)"
          >
            <strong>{{ t.title }}</strong><em>{{
              t.maxPlayers > t.memberCount
                ? "缺 " + (t.maxPlayers - t.memberCount) + " 人"
                : "已满员"
            }}</em>
            <small>{{ t.game }}　{{ time(t.createdAt) }}</small>
            <span class="capacity"
              ><span v-if="t.maxPlayers <= 8" class="seats" aria-hidden="true"
                ><UserRound
                  v-for="n in t.maxPlayers"
                  :key="n"
                  :class="{ filled: n <= t.memberCount }" /></span
              >{{ t.memberCount }}/{{ t.maxPlayers }} 人</span
            >
          </button>
        </div>
        <div id="camp-detail" aria-live="polite">
          <div v-if="detail" :key="detail.id" class="description">
            <strong>{{ detail.title }}</strong>
            <p>{{ detail.description || "队长暂未填写招募说明。" }}</p>
            <div>
              <small
                >队伍人数 {{ detail.memberCount }}/{{
                  detail.maxPlayers
                }}</small
              ><router-link :to="'/teams/' + detail.id"
                >查看队伍详情 <ArrowUpRight
              /></router-link>
            </div>
          </div>
          <p v-else-if="teams.length" class="pick-hint">
            选择队旗或招募行，查看队伍介绍。
          </p>
        </div>
      </div>
    </section>
    <CampOpening :lantern="lantern" @active="opening = $event" />
    <BridgeCrossing
      v-if="bridgeOrigin"
      :origin="bridgeOrigin"
      @reached="arriveAtCamp"
    />
    <section class="journal" aria-labelledby="journal-title">
      <div class="journal-head">
        <h2 id="journal-title"><BookOpen />最新社区帖子</h2>
        <router-link to="/community">浏览社区 <ArrowUpRight /></router-link>
      </div>
      <p v-if="postsBusy">正在翻阅帖子…</p>
      <p v-else-if="postError" role="alert">
        {{ postError }} <button @click="loadPosts">重试</button>
      </p>
      <p v-else-if="!posts.length">
        还没有帖子。<router-link to="/community/new">发布第一篇</router-link>
      </p>
      <div v-else class="contents" :class="{ multiple: posts.length > 1 }">
        <article
          v-for="(post, i) in posts"
          :key="post.id"
          :class="{ lead: i === 0 }"
        >
          <h3>
            <router-link :to="'/community/' + post.id">{{
              post.title
            }}</router-link>
          </h3>
          <p v-if="i === 0">{{ post.content }}</p>
          <div class="byline">
            {{ post.authorNickname }}
            <time :datetime="post.createdAt">{{
              time(post.createdAt)
            }}</time><span><MessageCircle /> {{ post.commentCount }} 评论</span>
          </div>
        </article>
      </div>
    </section>
  </div>
</template>
