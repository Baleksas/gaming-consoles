<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { deleteManufacturer, getManufacturers } from '@/api/manufacturers'
import type { ManufacturerDto } from '@/types/api'

const manufacturers = ref<ManufacturerDto[]>([])
const loading = ref(true)
const loadError = ref<string | null>(null)
const actionError = ref<string | null>(null)
const deletingId = ref<number | null>(null)

onMounted(async () => {
  try {
    manufacturers.value = await getManufacturers()
  } catch (e) {
    loadError.value = e instanceof Error ? e.message : 'Unexpected error'
  } finally {
    loading.value = false
  }
})

async function remove(manufacturer: ManufacturerDto) {
  if (!window.confirm(`Delete ${manufacturer.name}? This cannot be undone.`)) return

  actionError.value = null
  deletingId.value = manufacturer.id
  try {
    await deleteManufacturer(manufacturer.id)
    manufacturers.value = manufacturers.value.filter((m) => m.id !== manufacturer.id)
  } catch (e) {
    actionError.value = `Could not delete ${manufacturer.name}: ${e instanceof Error ? e.message : 'Unexpected error'}`
  } finally {
    deletingId.value = null
  }
}
</script>

<template>
  <div class="page-header">
    <h1>Manufacturers</h1>
    <RouterLink to="/manufacturers/new" class="button">New manufacturer</RouterLink>
  </div>

  <p v-if="actionError" role="alert" class="error">{{ actionError }}</p>

  <p v-if="loading">Loading…</p>
  <p v-else-if="loadError" role="alert" class="error">
    Could not load manufacturers: {{ loadError }}
  </p>
  <p v-else-if="manufacturers.length === 0">No manufacturers yet.</p>
  <div v-else class="table-scroll">
    <table>
      <thead>
        <tr>
          <th>Name</th>
          <th>Headquarters</th>
          <th>Founded</th>
          <th><span class="visually-hidden">Actions</span></th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="manufacturer in manufacturers" :key="manufacturer.id">
          <td>{{ manufacturer.name }}</td>
          <td>{{ manufacturer.headquartersCity }}, {{ manufacturer.country }}</td>
          <td>{{ manufacturer.foundedYear }}</td>
          <td class="actions">
            <RouterLink :to="`/manufacturers/${manufacturer.id}/edit`">Edit</RouterLink>
            <button
              type="button"
              class="link danger"
              :disabled="deletingId === manufacturer.id"
              @click="remove(manufacturer)"
            >
              Delete
            </button>
          </td>
        </tr>
      </tbody>
    </table>
  </div>
</template>
