<script lang="ts">
// 禁用持久存储时，本次页面生命周期内仍然只播放一次。
const openingDuration = 5000;
const seenKey = "gamehub.camp-opening.v1";
let visited = false;
</script>
<script setup lang="ts">
import { nextTick, onBeforeUnmount, onMounted, ref } from "vue";
import { campArt } from "../campArt";

const props = defineProps<{ lantern?: SVGCircleElement }>();
const emit = defineEmits<{ active: [playing: boolean] }>();
const dialog = ref<HTMLDialogElement>();
const spark = ref<SVGCircleElement>();
const playing = ref(false);
const present = ref(false);
const motion = window.matchMedia("(prefers-reduced-motion: reduce)");
let timeout = 0;
let pulse: Animation | undefined;

function finish() {
  window.clearTimeout(timeout);
  pulse?.cancel();
  motion.removeEventListener("change", motionChanged);
  window.removeEventListener("resize", finish);
  dialog.value?.close();
  if (present.value) emit("active", false);
  present.value = false;
  playing.value = false;
}
function motionChanged() {
  if (motion.matches) finish();
}

// SVG 洞口使用 1000 × 600 的坐标系。以实测坐标对齐字母 G 与营灯。
function alignOpening() {
  if (!dialog.value || !spark.value || !props.lantern) return;
  const panel = dialog.value.getBoundingClientRect();
  const start = spark.value.getBoundingClientRect();
  const end = props.lantern.getBoundingClientRect();
  const x = start.left + start.width / 2 - panel.left;
  const y = start.top + start.height / 2 - panel.top;
  const dx = end.left + end.width / 2 - panel.left - x;
  const dy = end.top + end.height / 2 - panel.top - y;
  const vars = {
    "--x": x,
    "--y": y,
    "--dx": dx,
    "--dy": dy,
    "--sx": (x * 1000) / panel.width,
    "--sy": (y * 600) / panel.height,
    "--mx": (dx * 1000) / panel.width,
    "--my": (dy * 600) / panel.height,
  };
  for (const [key, value] of Object.entries(vars))
    dialog.value.style.setProperty(key, value + "px");
}
onMounted(async () => {
  if (visited) return;
  visited = true;
  try {
    if (localStorage.getItem(seenKey)) return;
    localStorage.setItem(seenKey, "1");
  } catch {
    /* 浏览器仅允许本次访问记忆。 */
  }
  if (motion.matches) return;
  emit("active", true);
  present.value = true;
  await nextTick();
  if (!dialog.value) return;
  dialog.value.showModal();
  alignOpening();
  if (motion.matches) {
    finish();
    return;
  }
  playing.value = true;
  pulse = props.lantern?.animate(
    [
      { opacity: 0.45, filter: "drop-shadow(0 0 0px #ffce77)" },
      { opacity: 1, filter: "drop-shadow(0 0 5px #ffc068)", offset: 0.55 },
      { opacity: 1, filter: "drop-shadow(0 0 1px #ffce77)" },
    ],
    { delay: 3800, duration: 1150, easing: "ease-in-out" },
  );
  timeout = window.setTimeout(finish, openingDuration);
  motion.addEventListener("change", motionChanged);
  window.addEventListener("resize", finish);
});
onBeforeUnmount(finish);
</script>
<template>
  <Teleport to="body">
    <dialog
      v-if="present"
      ref="dialog"
      class="cave-opening"
      :class="{ playing }"
      aria-label="GameHub 营地开场"
      @cancel.prevent="finish"
    >
      <svg
        class="cave"
        viewBox="0 0 1000 600"
        preserveAspectRatio="none"
        aria-hidden="true"
      >
        <defs>
          <radialGradient id="cave-air" cx=".45" cy=".49" r=".74">
            <stop stop-color="#273648" />
            <stop offset=".46" stop-color="#19273b" />
            <stop offset="1" stop-color="#101725" />
          </radialGradient>
          <linearGradient id="rock-sheen" x2=".88" y2=".94">
            <stop stop-color="#273746" />
            <stop offset=".46" stop-color="#354f61" />
            <stop offset="1" stop-color="#162231" />
          </linearGradient>
          <mask
            id="passage"
            maskUnits="userSpaceOnUse"
            x="0"
            y="0"
            width="1000"
            height="600"
          >
            <rect width="1000" height="600" fill="white" />
            <g class="origin">
              <g class="drift">
                <path
                  class="aperture"
                  fill="black"
                  d="M-595 -73 Q-546 -186 -437 -225 L-352 -326 -203 -351 Q-100 -425 30 -370 L138 -391 239 -315 343 -306 Q429 -261 464 -164 L544 -88 519 -18 578 80 489 152 474 226 360 264 207 348 125 316 5 382 -117 339 -225 374 -328 294 -408 275 -465 172 -551 136 -526 69Z"
                />
              </g>
            </g>
          </mask>
          <g
            id="twigs"
            fill="none"
            stroke-linecap="round"
            stroke-linejoin="round"
          >
            <path
              d="M0 0 Q38 17 58 55 T115 103 Q139 115 170 119 M57 54 Q81 67 106 62 M85 84 Q89 106 105 126"
              stroke-width="4"
            />
            <path
              d="M24 16 Q44 16 53 22 M75 63 Q89 54 95 43 M103 64l18 -9 M116 104 Q147 97 157 84 M132 111l24 -4 M92 105l-2 14 M161 118l19 -7"
              stroke-width="1.5"
            />
          </g>
        </defs>
        <g mask="url(#passage)">
          <rect width="1000" height="600" fill="url(#cave-air)" />
          <g class="distant"><image class="opening-art-wide" :href="campArt.opening" width="1000" height="600" preserveAspectRatio="xMidYMid slice" /><image class="opening-art-mobile" :href="campArt.opening" x="-2350" width="3750" height="600" preserveAspectRatio="none" /></g><g class="near" opacity=".55">
            <g fill="#101a25" stroke="#34495a" stroke-width="1.4">
              <path
                d="M-15 -10H386l-56 29 -48 4 -36 29 -39 -2 -40 32 -45 11 -28 39 -50 14 -59 78Z"
              />
              <path
                d="M1015 -10H728l33 18 45 4 28 26 42 8 35 45 38 13 23 42 43 18Z"
              />
              <path
                d="M-15 610V337l41 36 13 43 52 34 19 39 49 12 32 36 71 16 29 27 84 30Z"
              />
              <path
                d="M1015 610V266l-37 44 -12 47 -43 32 -11 40 -58 40 -47 7 -42 39 -75 22 -32 39 -85 34Z"
              />
            </g>
            <g fill="#0b121c">
              <path
                d="M0 0h265l-59 23 -48 8 -25 25 -43 15 -36 47 -40 14L0 168ZM1000 0H820l56 20 37 32 34 9 53 58Z"
              />
              <path
                d="M0 600V396l41 68 45 21 21 45 50 20 43 50ZM1000 600V359l-30 40 -12 45 -54 34 -37 43 -74 24 -71 55Z"
              />
            </g>
            <g stroke="#101923">
              <use href="#twigs" transform="translate(104 95) rotate(-16)" />
              <use
                href="#twigs"
                transform="translate(916 79) scale(-.72 .72) rotate(-9)"
              />
              <use
                href="#twigs"
                transform="translate(897 471) rotate(177) scale(.86)"
              />
            </g>
            <path
              stroke="#557386"
              opacity=".62"
              fill="none"
              d="M50 143l45 -14 31 -40 40 -10 M776 21l26 1 24 25 M809 475l43 -9 37 -27"
            />
          </g>
        </g>
      </svg>
      <svg
        class="wordmark"
        role="img"
        aria-label="GameHub"
        viewBox="0 0 413 82"
      >
        <g
          fill="none"
          stroke="currentColor"
          stroke-width="10"
          stroke-linejoin="bevel"
        >
          <path d="M60 20 49 11H25L10 26v31l13 13h29l10 -10V46H36" />
          <path d="M112 34H91L78 46v14l10 10h15l10 -10 M113 34v37" />
          <path d="M131 71V35m0 9 11 -10h10l9 9v28m0 -27 11 -10h10l9 9v28" />
          <path d="M246 61l-10 9h-19l-10 -10V45l11 -11h18l10 10v6h-38" />
          <path d="M266 11v60m41 -60v60m-40 -30h40" />
          <path d="M326 34v25l10 11h14l12 -12m0 -24v37" />
          <path d="M379 10v60h19l10 -11V45l-11 -11h-8l-10 9" />
        </g>
        <circle ref="spark" cx="28" cy="53" r="1.6" fill="#ffe5a8" />
      </svg>
      <span class="ember" aria-hidden="true"></span>
      <button
        type="button"
        class="skip-opening"
        autofocus
        @keydown.enter.prevent="finish"
        @click="finish"
      >
        跳过
      </button>
    </dialog>
  </Teleport>
</template>
<style scoped>
/* 原生模态框负责隔离焦点。透明遮罩下面始终是真实首页。 */
.cave-opening {
  position: fixed;
  inset: 0;
  margin: 0;
  padding: 0;
  width: 100%;
  height: 100%;
  max-width: none;
  max-height: none;
  border: 0;
  background: transparent;
  overflow: hidden;
  color: #eee9db;
}
.cave-opening::backdrop {
  background: transparent;
}
:global(html:has(.cave-opening[open])) {
  overflow: hidden;
  scrollbar-gutter: stable;
}
.cave {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
}
.wordmark {
  position: absolute;
  left: 50%;
  top: 50%;
  width: 34vw;
  height: auto;
  translate: -50% -50%;
  transform-origin: 6.8% 64.6%;
  filter: drop-shadow(0 3px 8px #080f1b66);
}
.origin {
  transform: translate(var(--sx), var(--sy));
}
.aperture {
  transform: scale(0);
}
.near,
.distant {
  transform-origin: var(--sx) var(--sy);
}
.ember {
  position: absolute;
  pointer-events: none;
  left: var(--x);
  top: var(--y);
  width: 5px;
  height: 5px;
  translate: -50% -50%;
  border-radius: 50%;
  background: #ffe5ad;
  box-shadow:
    0 0 7px 2px #ffca84aa,
    0 0 19px 6px #ef995145;
}
.skip-opening {
  position: absolute;
  right: max(22px, env(safe-area-inset-right));
  top: max(16px, env(safe-area-inset-top));
  min-width: 60px;
  min-height: 44px;
  background: #121c28d9;
  color: #d2dce0;
  border: 1px solid #45576a;
  border-radius: 6px;
}
.skip-opening:focus-visible {
  outline: 2px solid #bed8df;
  outline-offset: 3px;
}
.playing .aperture {
  animation: open-passage 2600ms 1200ms cubic-bezier(0.58, 0.02, 0.48, 1)
    forwards;
}
.playing .drift,
.playing .ember {
  animation: find-camp 2600ms 1200ms cubic-bezier(0.48, 0.03, 0.39, 1) forwards;
}
.playing .ember {
  animation-name: carry-ember;
  animation-duration: 2800ms;
}
.playing .wordmark {
  animation: leave-name 1700ms 1200ms ease-in-out forwards;
}
.playing .near {
  animation: pass-near 2600ms 1200ms cubic-bezier(0.48, 0.03, 0.39, 1) forwards;
}
.playing .distant {
  animation: pass-far 2600ms 1200ms cubic-bezier(0.48, 0.03, 0.39, 1) forwards;
}
@keyframes open-passage {
  to {
    transform: scale(3.4);
  }
}
@keyframes find-camp {
  to {
    transform: translate(var(--mx), var(--my));
  }
}
@keyframes carry-ember {
  0% {
    transform: translate(0, 0);
    opacity: 1;
  }
  92.86% {
    transform: translate(var(--dx), var(--dy));
    opacity: 0.9;
  }
  100% {
    transform: translate(var(--dx), var(--dy));
    opacity: 0;
  }
}
@keyframes leave-name {
  to {
    transform: scale(1.055);
    opacity: 0;
  }
}
@keyframes pass-near {
  to {
    transform: scale(1.66);
  }
}
@keyframes pass-far {
  to {
    transform: scale(1.035);
  }
}
@media (max-width: 700px) {
  .wordmark {
    width: 54vw;
  }
  .skip-opening {
    right: 14px;
    top: 12px;
  }
}
@media (prefers-reduced-motion: reduce) {
  .cave-opening[open] {
    visibility: hidden;
  }
}
.opening-art-mobile { display: none; }
@media (max-width: 600px) {
  .opening-art-wide { display: none; }
  .opening-art-mobile { display: inline; }
}
</style>
