<script setup lang="ts">
import { RouterLink } from 'vue-router'
</script>

<template>
  <h1>Page not found</h1>
  <p>
    There is no page at this address. Go to <RouterLink to="/consoles">Consoles</RouterLink> or
    <RouterLink to="/manufacturers">Manufacturers</RouterLink>.
  </p>
</template>
