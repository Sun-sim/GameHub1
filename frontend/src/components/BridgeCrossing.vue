<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref } from "vue";
import CampCenterArt from "./CampCenterArt.vue";
import { bridgeLights, campArt, campLantern, islandViewBox } from "../campArt";

const props = defineProps<{ origin: DOMRect }>();
const emit = defineEmits<{ reached: [] }>();
const dialog = ref<HTMLDialogElement>();
let timer = 0;
function arrive() {
  window.clearTimeout(timer);
  emit("reached");
}
onMounted(() => {
  dialog.value?.showModal();
  timer = window.setTimeout(arrive, 1350);
});
onBeforeUnmount(() => window.clearTimeout(timer));
</script>

<template>
  <Teleport to="body">
    <dialog
      ref="dialog"
      class="bridge-crossing"
      aria-label="正在经过吊桥"
      :style="{
        '--bridge-x': origin.x + origin.width * 0.98 + 'px',
        '--bridge-y': origin.y + origin.height * 0.56 + 'px',
      }"
      @cancel.prevent="arrive"
    >
      <div class="crossing-source" aria-hidden="true">
        <svg
          class="crossing-sky"
          viewBox="0 0 640 260"
          preserveAspectRatio="none"
        >
          <image
            :href="campArt.distance"
            width="640"
            height="260"
            preserveAspectRatio="xMinYMid slice"
          />
        </svg>
        <svg
          class="crossing-islands"
          :style="{
            left: origin.x + 'px',
            top: origin.y + 'px',
            width: origin.width + 'px',
            height: origin.height + 'px',
          }"
          :viewBox="islandViewBox"
        >
          <image :href="campArt.islands" width="1774" height="887" />
          <g fill="#ffe1a0">
            <circle :cx="campLantern.x" :cy="campLantern.y" r="6" />
            <circle
              v-for="light in bridgeLights"
              :key="light.x"
              :cx="light.x"
              :cy="light.y"
              r="7"
            />
          </g>
        </svg>
      </div>
      <div class="crossing-arrival" aria-hidden="true">
        <div class="camp-arrival-vista">
          <div class="camp-map-veil"></div>
          <CampCenterArt />
        </div>
      </div>
    </dialog>
  </Teleport>
</template>

<style scoped>
.bridge-crossing {
  position: fixed;
  inset: 0;
  overflow: hidden;
  margin: 0;
  padding: 0;
  border: 0;
  width: 100%;
  height: 100%;
  max-width: none;
  max-height: none;
  background: transparent;
}
.bridge-crossing::backdrop {
  background: transparent;
}
.crossing-source,
.crossing-arrival {
  position: absolute;
  inset: 0;
  overflow: hidden;
}
.crossing-source {
  transform-origin: var(--bridge-x) var(--bridge-y);
  animation: bridge-push 1350ms cubic-bezier(0.4, 0.02, 0.3, 1) both;
}
.crossing-sky {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  opacity: 0;
  animation: bridge-sky 320ms ease-out forwards;
}
.crossing-islands {
  position: absolute;
  max-width: none;
  filter: drop-shadow(0 16px 28px #0f2036);
}
.crossing-arrival {
  background: #172639;
  animation: bridge-arrive 1350ms ease-in-out both;
  transform-origin: 60% 58%;
}
@keyframes bridge-sky {
  to {
    opacity: 1;
  }
}
@keyframes bridge-push {
  from {
    transform: scale(1);
  }
  to {
    transform: scale(3.15);
  }
}
@keyframes bridge-arrive {
  0%,
  30% {
    opacity: 0;
    transform: scale(0.94);
  }
  100% {
    opacity: 1;
    transform: none;
  }
}
</style>
