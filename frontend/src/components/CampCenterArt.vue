<script setup lang="ts">
import { campArt } from "../campArt";
import "../views/camp-map.css";
</script>

<template>
  <div class="camp-center-art" aria-hidden="true">
    <img :src="campArt.tavern" alt="" draggable="false" />
    <i class="camp-center-glow"></i>
  </div>
</template>
