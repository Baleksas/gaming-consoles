<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { getManufacturers } from '@/api/manufacturers'
import type { ManufacturerDto } from '@/types/api'

const manufacturers = ref<ManufacturerDto[]>([])
const loading = ref(true)
const error = ref<string | null>(null)

onMounted(async () => {
  try {
    manufacturers.value = await getManufacturers()
  } catch (e) {
    error.value = e instanceof Error ? e.message : 'Unexpected error'
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <h1>Manufacturers</h1>

  <p v-if="loading">Loading…</p>
  <p v-else-if="error" role="alert" class="error">Could not load manufacturers: {{ error }}</p>
  <p v-else-if="manufacturers.length === 0">No manufacturers yet.</p>
  <table v-else>
    <thead>
      <tr>
        <th>Name</th>
      </tr>
    </thead>
    <tbody>
      <tr v-for="manufacturer in manufacturers" :key="manufacturer.id">
        <td>{{ manufacturer.name }}</td>
      </tr>
    </tbody>
  </table>
</template>
