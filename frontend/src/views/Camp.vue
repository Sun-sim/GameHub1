<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from "vue";
import {
  ArrowLeft,
  ArrowUpRight,
  Crosshair,
  Flag,
  Mail,
  Wine,
  X,
} from "lucide-vue-next";
import { campArt } from "../campArt";
import CampCenterArt from "../components/CampCenterArt.vue";
import { useCampTeams } from "../composables/useCampTeams";

type Point = { x: number; y: number };
const zero = { x: 0, y: 0 };
const map = ref<HTMLElement>();
const camera = ref<Point>({ ...zero });
const scale = ref(1);
const dragging = ref(false);
const selection = ref<number>();
const focused = ref<number>();
const hovered = ref<number>();
const { islands, added, loading, failed, refresh } = useCampTeams();
const motion = matchMedia("(prefers-reduced-motion: reduce)");
let frame = 0;
let ignoreClickUntil = 0;
let gesture:
  | {
      id: number;
      start: Point;
      initial: Point;
      sample: Point;
      velocity: Point;
      time: number;
    }
  | undefined;

const bounds = computed(() =>
  islands.value.reduce(
    (area, island) => ({
      left: Math.min(area.left, island.x - 130),
      right: Math.max(area.right, island.x + 130),
      top: Math.min(area.top, island.y - 100),
      bottom: Math.max(area.bottom, island.y + 100),
    }),
    { left: -600, right: 380, top: -320, bottom: 330 },
  ),
);
const visibleId = computed(
  () => focused.value ?? hovered.value ?? selection.value,
);
const preview = computed(() =>
  islands.value.find(({ team }) => team.id === visibleId.value),
);
const landmarks = [
  {
    name: "巨树酒馆",
    to: "/community",
    icon: Wine,
    x: 0,
    y: 0,
    className: "tavern",
  },
  {
    name: "招募告示板",
    to: "/teams",
    icon: Flag,
    x: -252,
    y: 44,
    className: "camp-board-link",
  },
  {
    name: "信使小屋",
    to: "/messages",
    icon: Mail,
    x: 233,
    y: 43,
    className: "messenger",
  },
];

const clamp = (value: number, min: number, max: number) =>
  Math.min(max, Math.max(min, value));
function setCamera(point: Point) {
  camera.value = {
    x: clamp(point.x, bounds.value.left, bounds.value.right),
    y: clamp(point.y, bounds.value.top, bounds.value.bottom),
  };
}
function slideTo(point: Point, duration: number) {
  cancelAnimationFrame(frame);
  if (motion.matches) {
    setCamera(point);
    return;
  }
  const start = camera.value;
  const target = {
    x: clamp(point.x, bounds.value.left, bounds.value.right),
    y: clamp(point.y, bounds.value.top, bounds.value.bottom),
  };
  const begin = performance.now();
  const tick = (time: number) => {
    const ratio = clamp((time - begin) / duration, 0, 1);
    const easing = 1 - (1 - ratio) ** 3;
    setCamera({
      x: start.x + (target.x - start.x) * easing,
      y: start.y + (target.y - start.y) * easing,
    });
    if (ratio < 1) frame = requestAnimationFrame(tick);
  };
  frame = requestAnimationFrame(tick);
}
function centerMap() {
  selection.value = undefined;
  focused.value = undefined;
  hovered.value = undefined;
  slideTo(zero, 420);
}
function resize() {
  if (!map.value) return;
  scale.value = Math.min(
    1.06,
    map.value.clientWidth / 810,
    map.value.clientHeight / 620,
  );
}
function press(event: PointerEvent) {
  if (!event.isPrimary || event.button !== 0) return;
  cancelAnimationFrame(frame);
  ignoreClickUntil = 0;
  const start = { x: event.clientX, y: event.clientY };
  gesture = {
    id: event.pointerId,
    start,
    initial: camera.value,
    sample: start,
    velocity: { ...zero },
    time: performance.now(),
  };
}
function drag(event: PointerEvent) {
  if (!gesture || gesture.id !== event.pointerId || !map.value) return;
  const dx = event.clientX - gesture.start.x;
  const dy = event.clientY - gesture.start.y;
  if (!dragging.value && Math.hypot(dx, dy) < 7) return;
  if (!dragging.value) {
    map.value.setPointerCapture(event.pointerId);
    dragging.value = true;
    hovered.value = undefined;
    focused.value = undefined;
  }
  const now = performance.now();
  const elapsed = Math.max(8, now - gesture.time);
  gesture.velocity = {
    x: (event.clientX - gesture.sample.x) / elapsed,
    y: (event.clientY - gesture.sample.y) / elapsed,
  };
  gesture.sample = { x: event.clientX, y: event.clientY };
  gesture.time = now;
  setCamera({
    x: gesture.initial.x - dx / scale.value,
    y: gesture.initial.y - dy / scale.value,
  });
}
function release(event: PointerEvent) {
  if (gesture?.id !== event.pointerId) return;
  if (dragging.value) {
    ignoreClickUntil = performance.now() + 400;
    if (event.type === "pointerup" && performance.now() - gesture.time < 95) {
      const { x, y } = gesture.velocity;
      slideTo(
        {
          x: camera.value.x - clamp(x * 92, -88, 88) / scale.value,
          y: camera.value.y - clamp(y * 92, -88, 88) / scale.value,
        },
        260,
      );
    }
  }
  gesture = undefined;
  dragging.value = false;
}
function preventDragClick(event: MouseEvent) {
  if (event.detail && performance.now() < ignoreClickUntil) {
    event.preventDefault();
    event.stopPropagation();
  }
}
function onKeys(event: KeyboardEvent) {
  if (event.key === "Escape") {
    selection.value = undefined;
    focused.value = undefined;
    hovered.value = undefined;
    return;
  }
  const step = 118 / scale.value;
  const directions: Record<string, Point> = {
    ArrowLeft: { x: -step, y: 0 },
    ArrowRight: { x: step, y: 0 },
    ArrowUp: { x: 0, y: -step },
    ArrowDown: { x: 0, y: step },
  };
  const direction = directions[event.key];
  if (!direction) return;
  event.preventDefault();
  slideTo(
    { x: camera.value.x + direction.x, y: camera.value.y + direction.y },
    150,
  );
}
function trackHover(event: PointerEvent, id: number) {
  if (event.pointerType === "mouse" && !dragging.value) hovered.value = id;
}
function showFocus(event: FocusEvent, id: number, point: Point) {
  if (!(event.currentTarget as HTMLElement).matches(":focus-visible")) return;
  focused.value = id;
  slideTo(point, 240);
}

function bridge(from: Point, to: Point) {
  const sag = Math.min(40, Math.hypot(to.x - from.x, to.y - from.y) / 7);
  const arch = (rise: number) =>
    `M ${from.x} ${from.y - rise} Q ${(from.x + to.x) / 2} ${(from.y + to.y) / 2 + sag - rise} ${to.x} ${to.y - rise}`;
  return {
    deck: arch(0),
    rope: arch(11),
    posts: `M ${from.x} ${from.y + 8}v-24 M ${to.x} ${to.y + 8}v-24`,
  };
}
const crossings = computed(() => [
  bridge({ x: -350, y: 52 }, { x: -538, y: 120 }),
  ...islands.value
    .filter(({ slot }) => slot < 6)
    .map(({ x, y, size }) => {
      const side = x >= 0 ? 1 : -1;
      return bridge(
        { x: side * (Math.abs(x) < 280 ? 165 : 338), y: 52 },
        { x: x - side * (size * 0.42), y },
      );
    }),
]);
const bridgeFrame = computed(() => ({
  x: bounds.value.left - 400,
  y: bounds.value.top - 350,
  width: bounds.value.right - bounds.value.left + 800,
  height: bounds.value.bottom - bounds.value.top + 700,
}));
const position = (point: Point) => ({
  left: point.x + "px",
  top: point.y + "px",
});
watch(islands, () => {
  for (const id of [selection, focused, hovered]) {
    if (
      id.value !== undefined &&
      !islands.value.some(({ team }) => team.id === id.value)
    )
      id.value = undefined;
  }
});
onMounted(() => {
  resize();
  window.addEventListener("resize", resize);
  window.addEventListener("pointerup", release);
});
onBeforeUnmount(() => {
  cancelAnimationFrame(frame);
  window.removeEventListener("resize", resize);
  window.removeEventListener("pointerup", release);
});
</script>

<template>
  <section class="camp-expanse camp-map" aria-labelledby="expanse-title">
    <div
      ref="map"
      class="camp-map-viewport"
      :class="{ dragging }"
      tabindex="0"
      aria-label="浮岛地图，可向任意方向拖动，也可用方向键探索"
      @keydown="onKeys"
      @pointerdown="press"
      @pointermove="drag"
      @dragstart.prevent
      @pointerup="release"
      @pointercancel="release"
      @lostpointercapture="release"
      @click.capture="preventDragClick"
    >
      <div
        class="camp-map-veil"
        aria-hidden="true"
        :style="{
          '--mist-x': camera.x * -0.08 + 'px',
          '--mist-y': camera.y * -0.08 + 'px',
        }"
      ></div>
      <div
        class="camp-world"
        :style="{
          transform: `translate3d(${-camera.x * scale}px, ${-camera.y * scale}px, 0) scale(${scale})`,
        }"
        :data-camera-x="camera.x"
        :data-camera-y="camera.y"
      >
        <svg
          class="camp-world-bridges"
          aria-hidden="true"
          :style="{
            ...position(bridgeFrame),
            width: bridgeFrame.width + 'px',
            height: bridgeFrame.height + 'px',
          }"
          :viewBox="`${bridgeFrame.x} ${bridgeFrame.y} ${bridgeFrame.width} ${bridgeFrame.height}`"
        >
          <g v-for="crossing in crossings" :key="crossing.deck">
            <path class="bridge-shadow" :d="crossing.deck" />
            <path class="bridge-planks" :d="crossing.deck" />
            <path class="bridge-rope" :d="crossing.rope" />
            <path class="bridge-posts" :d="crossing.posts" />
          </g>
        </svg>
        <img
          class="camp-rock-shelf"
          :src="campArt.outpost"
          alt=""
          draggable="false"
        />
        <CampCenterArt />
        <router-link
          v-for="landmark in landmarks"
          :key="landmark.to"
          :class="['camp-map-landmark', landmark.className]"
          :to="landmark.to"
          :style="position(landmark)"
          :aria-label="landmark.name"
          draggable="false"
          @focus="
            (e: FocusEvent) => {
              if ((e.currentTarget as HTMLElement).matches(':focus-visible'))
                slideTo(landmark, 240);
            }
          "
        >
          <component :is="landmark.icon" /><span>{{ landmark.name }}</span>
        </router-link>
        <div
          v-for="island in islands"
          :key="island.team.id"
          class="camp-outpost"
          :class="[
            `outpost-${island.variation}`,
            {
              'new-island': added.has(island.team.id),
              distant: island.slot >= 6,
              inspected: visibleId === island.team.id,
            },
          ]"
          :style="{
            ...position(island),
            width: island.size + 'px',
            '--island-flip': island.flip,
          }"
          :data-team-id="island.team.id"
          :data-slot="island.slot"
        >
          <div class="outpost-art" aria-hidden="true">
            <img
              class="outpost-base"
              :src="campArt.outpost"
              alt=""
              draggable="false"
            />
            <div class="outpost-trees"></div>
            <div class="outpost-tent"></div>
          </div>
          <button
            class="outpost-target"
            :aria-label="`查看 ${island.team.title} · ${island.team.game} · ${island.team.memberCount}/${island.team.maxPlayers} 人`"
            :aria-pressed="selection === island.team.id"
            aria-controls="camp-team-info"
            @pointerenter="trackHover($event, island.team.id)"
            @pointerleave="hovered = undefined"
            @focus="showFocus($event, island.team.id, island)"
            @blur="focused = undefined"
            @click="selection = island.team.id"
          >
            <svg viewBox="0 0 30 46" aria-hidden="true">
              <path d="M18 44V5l-4 2v37Z" fill="#272326" stroke="#535155" />
              <path
                d="M15 7Q5 4 5 14"
                stroke="#5c5a60"
                stroke-width="2"
                fill="none"
              />
              <path d="M2 17l5-5 5 5-2 12H4Z" fill="#29262b" stroke="#777278" />
              <path class="lantern-glass" d="M4 18h6l-1.3 8H5.3Z" />
              <path d="M7 17v10m-5 2h10" stroke="#474146" />
            </svg>
          </button>
          <i
            v-if="added.has(island.team.id)"
            class="outpost-reveal-fog"
            aria-hidden="true"
          ></i>
        </div>
      </div>
    </div>

    <div class="camp-map-toolbar">
      <router-link class="map-return" to="/"
        ><ArrowLeft /> 返回首页</router-link
      >
      <h1 id="expanse-title">浮岛营地</h1>
    </div>
    <button class="camp-recenter" type="button" @click="centerMap">
      <Crosshair /> 回到酒馆
    </button>
    <aside id="camp-team-info" class="camp-map-status">
      <div v-if="preview" class="camp-team-card">
        <div>
          <h2>{{ preview.team.title }}</h2>
          <p>
            {{ preview.team.game }} · {{ preview.team.memberCount }}/{{
              preview.team.maxPlayers
            }}
            人
          </p>
        </div>
        <router-link :to="'/teams/' + preview.team.id"
          >查看队伍 <ArrowUpRight
        /></router-link>
        <button
          v-if="selection !== undefined"
          type="button"
          aria-label="关闭队伍信息"
          @click="
            selection = undefined;
            hovered = undefined;
            focused = undefined;
          "
        >
          <X />
        </button>
      </div>
      <p v-else-if="loading" role="status">正在查看招募岛…</p>
      <p v-else-if="failed">
        暂时无法更新招募 <button type="button" @click="refresh">重试</button>
      </p>
      <p v-else-if="!islands.length">营地暂时没有开放的招募岛</p>
      <p v-else class="camp-map-hint">拖动探索 · 点亮招募灯查看队伍</p>
    </aside>
  </section>
</template>
