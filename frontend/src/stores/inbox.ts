import { defineStore } from "pinia";
import { ref, computed } from "vue";
import { api, hub, release, reason, useAuth } from "../services/client";
import type { Conversation, Message } from "../types";
export const useInbox = defineStore("inbox", () => {
  const list = ref<Conversation[]>([]),
    messages = ref<Message[]>([]),
    status = ref("离线"),
    error = ref(""),
    revision = ref(0);
  let conn: ReturnType<typeof hub> | undefined,
    generation = 0,
    request = 0;
  const unread = computed(() =>
    list.value.reduce((s, c) => s + c.unreadCount, 0),
  );
  function merge(incoming: Message[]) {
    const byId = new Map(messages.value.map((m) => [m.id, m]));
    for (const m of incoming)
      byId.set(m.id, { ...m, isRead: m.isRead || !!byId.get(m.id)?.isRead });
    messages.value = [...byId.values()].sort((a, b) => a.id - b.id);
  }
  async function refresh() {
    const n = ++request,
      g = generation;
    try {
      const r = await api.get<Conversation[]>("/private-chat/conversations");
      if (n === request && g === generation) {
        list.value = r.data;
        error.value = "";
      }
    } catch (e) {
      if (g === generation) error.value = reason(e);
    }
  }
  async function start() {
    clear();
    if (!useAuth().user) return;
    const g = generation,
      h = (conn = hub("private-chat"));
    status.value = "连接中";
    h.on("ReceivePrivateMessage", (m: Message) => {
      if (g === generation) {
        merge([m]);
        void refresh();
      }
    });
    h.on(
      "MessagesRead",
      (r: {
        conversationId: number;
        readerId: number;
        lastReadMessageId: number;
      }) => {
        if (g === generation)
          for (const m of messages.value)
            if (
              m.conversationId === r.conversationId &&
              m.receiverId === r.readerId &&
              m.id <= r.lastReadMessageId
            )
              m.isRead = true;
        if (g === generation && r.readerId === useAuth().user?.id)
          void refresh();
      },
    );
    h.onreconnecting(() => {
      if (g === generation) status.value = "重连中";
    });
    h.onreconnected(() => {
      if (g === generation) {
        status.value = "已连接";
        revision.value++;
        void refresh();
      }
    });
    h.onclose(() => {
      if (g === generation) status.value = "离线";
    });
    void refresh();
    try {
      await h.start();
      if (g === generation) {
        status.value = "已连接";
        revision.value++;
        await refresh();
      }
    } catch (e) {
      if (g === generation) {
        error.value = reason(e);
        status.value = "离线";
      }
    }
  }
  function clear() {
    generation++;
    if (conn) void release(conn);
    conn = undefined;
    list.value = [];
    messages.value = [];
    error.value = "";
    status.value = "离线";
  }
  async function send(peer: number, body: string) {
    if (!conn || status.value !== "已连接") throw Error("请先重新连接私聊");
    await conn.invoke("SendPrivateMessage", peer, body);
  }
  return {
    list,
    messages,
    status,
    error,
    unread,
    revision,
    merge,
    refresh,
    start,
    clear,
    send,
  };
});
