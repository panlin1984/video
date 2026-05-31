<template>
  <div class="page-placeholder">
    <div class="placeholder-content">
      <div class="placeholder-icon">
        <svg width="48" height="48" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.2" stroke-linecap="round" stroke-linejoin="round">
          <path d="M22 19a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h5l2 3h9a2 2 0 0 1 2 2z" />
        </svg>
      </div>
      <h2 class="placeholder-title">存储管理</h2>
      <p class="placeholder-desc">存储管理功能开发中，敬请期待</p>
    </div>
  </div>
</template>

<script setup lang="ts">
</script>

<style scoped>
.page-placeholder {
  display: flex;
  align-items: center;
  justify-content: center;
  min-height: 400px;
}

.placeholder-content {
  text-align: center;
}

.placeholder-icon {
  color: var(--color-text-tertiary);
  opacity: 0.3;
  margin-bottom: var(--space-lg);
}

.placeholder-title {
  font-family: var(--font-display);
  font-size: 20px;
  font-weight: 600;
  color: var(--color-text-secondary);
  margin: 0 0 var(--space-sm);
}

.placeholder-desc {
  color: var(--color-text-tertiary);
  font-size: 14px;
  margin: 0;
}
</style>
