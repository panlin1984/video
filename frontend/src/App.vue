<template>
  <el-config-provider :locale="zhCn">
    <div class="app-root">
      <router-view />
    </div>
  </el-config-provider>
</template>

<script setup lang="ts">
import zhCn from 'element-plus/dist/locale/zh-cn.mjs'
</script>

<style>
html, body, #app {
  margin: 0;
  padding: 0;
  height: 100%;
  width: 100%;
}

.app-root {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
}
</style>
