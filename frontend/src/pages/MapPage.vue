<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { toFormErrors } from '@/api/http'
import { getMapManufacturers } from '@/api/map'
import ManufacturerMap from '@/components/ManufacturerMap.vue'
import type { MapManufacturerDto } from '@/types/api'

const router = useRouter()

const manufacturers = ref<MapManufacturerDto[]>([])
const loading = ref(true)
const loadError = ref<string | null>(null)

onMounted(async () => {
  try {
    manufacturers.value = await getMapManufacturers()
  } catch (e) {
    loadError.value = toFormErrors(e, []).general
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <h1>Manufacturer headquarters</h1>

  <p v-if="loadError" role="alert" class="error">Could not load the map: {{ loadError }}</p>
  <p v-else-if="loading">Loading…</p>
  <template v-else>
    <p v-if="manufacturers.length === 0">No manufacturers yet.</p>
    <ManufacturerMap :manufacturers="manufacturers" @navigate="router.push" />
  </template>
</template>
