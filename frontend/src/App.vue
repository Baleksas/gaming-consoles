<script setup lang="ts">
import { RouterLink, RouterView } from 'vue-router'
import { useNotice } from '@/composables/useNotice'

const { notice } = useNotice()
</script>

<template>
  <header>
    <strong>Retro Consoles</strong>
    <nav>
      <RouterLink to="/consoles">Consoles</RouterLink>
      <RouterLink to="/manufacturers">Manufacturers</RouterLink>
      <RouterLink to="/map">Map</RouterLink>
    </nav>
  </header>

  <main>
    <!-- The live region is always rendered so screen readers announce new messages. -->
    <div role="status">
      <p v-if="notice" class="notice">{{ notice }}</p>
    </div>
    <RouterView />
  </main>
</template>
