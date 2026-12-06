<script setup lang="ts">
import { ref, reactive, onMounted } from "vue";
import { useRoute, useRouter } from "vue-router";
import { api, reason, useAuth } from "../services/client";
import type { Team } from "../types";
const route = useRoute(),
  router = useRouter(),
  id = route.params.id,
  form = reactive({ title: "", game: "", description: "", maxPlayers: 5 }),
  busy = ref(false),
  ready = ref(!id),
  error = ref("");
onMounted(async () => {
  if (id)
    try {
      const { data: t } = await api.get<Team>("/teams/" + id);
      if (t.creatorId !== useAuth().user?.id) throw Error("仅队长可编辑");
      Object.assign(form, {
        title: t.title,
        game: t.game,
        description: t.description,
        maxPlayers: t.maxPlayers,
      });
      ready.value = true;
    } catch (e) {
      error.value = reason(e);
    }
});
async function save() {
  if (!ready.value || busy.value) return;
  busy.value = true;
  try {
    const { title, game, description } = form;
    if (id) await api.put("/teams/" + id, { title, game, description });
    else await api.post("/teams", form);
    await router.push("/lobby");
  } catch (e) {
    error.value = reason(e);
  } finally {
    busy.value = false;
  }
}
</script>
<template>
  <section class="panel narrow">
    <h1>{{ id ? "编辑队伍" : "创建队伍" }}</h1>
    <form @submit.prevent="save">
      <label
        >招募标题<input
          v-model.trim="form.title"
          maxlength="100"
          required /></label
      ><label
        >游戏名称<input
          v-model.trim="form.game"
          maxlength="50"
          required /></label
      ><label
        >招募描述<textarea
          v-model.trim="form.description"
          maxlength="500"
          rows="4"
        ></textarea></label
      ><label
        >最大人数<input
          v-model.number="form.maxPlayers"
          required
          type="number"
          min="2"
          max="100"
          :disabled="!!id"
      /></label>
      <p v-if="error" role="alert">{{ error }}</p>
      <button class="primary" :disabled="!ready || busy">
        {{ busy ? "正在保存…" : id ? "保存修改" : "发布招募" }}
      </button>
    </form>
  </section>
</template>
