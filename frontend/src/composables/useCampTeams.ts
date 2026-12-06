import { computed, onBeforeUnmount, onMounted, ref } from "vue";
import axios from "axios";
import { api } from "../services/client";
import type { Page, Team } from "../types";

const refreshDelay = 30_000;
const storageKey = "gamehub.camp-island-slots.v1";
const pageSize = 100;

function restoreSlots() {
  const slots = new Map<number, number>();
  try {
    const entries: unknown = JSON.parse(
      localStorage.getItem(storageKey) || "{}",
    );
    if (!entries || typeof entries !== "object") return slots;
    const occupied = new Set<number>();
    for (const [id, slot] of Object.entries(entries)) {
      if (
        !/^\d+$/.test(id) ||
        !Number.isSafeInteger(slot) ||
        slot < 0 ||
        occupied.has(slot)
      )
        continue;
      slots.set(Number(id), slot);
      occupied.add(slot);
    }
  } catch {
    /* 当前页面仍可保留位置。 */
  }
  return slots;
}

const firstRing = [
  { x: -570, y: -225 },
  { x: 570, y: 240 },
  { x: 590, y: -220 },
  { x: -360, y: 420 },
  { x: 80, y: -475 },
  { x: 105, y: 485 },
];

function locate(slot: number) {
  if (slot < firstRing.length) return firstRing[slot];
  // 逐圈扩展并预留固定间距，已有坐标与当前队伍数量无关。
  let ring = 2;
  let offset = slot - firstRing.length;
  while (offset >= ring * 8) {
    offset -= ring * 8;
    ring++;
  }
  const angle = (2 * Math.PI * offset) / (ring * 8) + ring * 0.27;
  const distance = 560 * ring + (offset % 3) * 27;
  return {
    x: Math.round(Math.cos(angle) * distance),
    y: Math.round(Math.sin(angle) * distance * 0.93),
  };
}

export function useCampTeams() {
  const teams = ref<Team[]>([]);
  const slots = restoreSlots();
  const added = ref(new Set<number>());
  const loading = ref(true);
  const failed = ref(false);
  let startupComplete = false;
  let stopped = false;
  let request: AbortController | undefined;
  let timer = 0;

  const islands = computed(() =>
    teams.value.map((team) => {
      const slot = slots.get(team.id)!;
      const mix = Math.imul(team.id, 2654435761) >>> 0;
      return {
        team,
        slot,
        ...locate(slot),
        size: 245 + (mix % 35),
        flip: (mix >>> 7) % 2 === 0 ? 1 : -1,
        variation: (mix >>> 11) % 3,
      };
    }),
  );

  function schedule() {
    window.clearTimeout(timer);
    if (!stopped && !document.hidden)
      timer = window.setTimeout(refresh, refreshDelay);
  }

  async function refresh() {
    if (request || stopped || document.hidden) return;
    window.clearTimeout(timer);
    const controller = new AbortController();
    request = controller;
    const { signal } = controller;
    try {
      const next = new Map<number, Team>();
      let lastPage = 1;
      for (let page = 1; page <= lastPage; page++) {
        const { data } = await api.get<Page<Team>>("/teams", {
          params: { page, pageSize },
          signal,
        });
        lastPage = data.totalPages;
        for (const team of data.items)
          if (!team.isClosed) next.set(team.id, team);
      }

      // 翻页期间新增或移除记录可能改变偏移。先确认漏掉的旧队伍状态。
      await Promise.all(
        teams.value
          .filter((team) => !next.has(team.id))
          .map(async (team) => {
            try {
              const { data } = await api.get<Team>("/teams/" + team.id, {
                signal,
              });
              if (!data.isClosed) next.set(data.id, data);
            } catch (error) {
              if (axios.isAxiosError(error) && error.response?.status === 404)
                return;
              throw error;
            }
          }),
      );
      if (signal.aborted) return;
      const occupied = new Set(slots.values());
      const oldIds = new Set(teams.value.map((team) => team.id));
      const newIds = new Set<number>();
      let candidate = 0;
      for (const id of [...next.keys()].sort((a, b) => a - b)) {
        if (!slots.has(id)) {
          while (occupied.has(candidate)) candidate++;
          slots.set(id, candidate);
          occupied.add(candidate);
        }
        if (startupComplete && !oldIds.has(id)) newIds.add(id);
      }
      added.value = newIds;
      teams.value = [...next.values()];
      startupComplete = true;
      failed.value = false;
      try {
        localStorage.setItem(
          storageKey,
          JSON.stringify(Object.fromEntries(slots)),
        );
      } catch {
        /* 浏览器拒绝持久存储时仍可浏览。 */
      }
    } catch {
      if (!signal.aborted) failed.value = true;
    } finally {
      if (request === controller) {
        request = undefined;
        if (!signal.aborted) loading.value = false;
        schedule();
      }
    }
  }

  function visibilityChanged() {
    if (document.hidden) {
      window.clearTimeout(timer);
      const current = request;
      request = undefined;
      current?.abort();
    } else void refresh();
  }

  onMounted(() => {
    document.addEventListener("visibilitychange", visibilityChanged);
    void refresh();
  });
  onBeforeUnmount(() => {
    stopped = true;
    window.clearTimeout(timer);
    request?.abort();
    document.removeEventListener("visibilitychange", visibilityChanged);
  });
  return { islands, added, loading, failed, refresh };
}
