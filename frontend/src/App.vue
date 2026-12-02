<script setup lang="ts">
import { RouterLink, RouterView } from 'vue-router'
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
    <RouterView />
  </main>
</template>
