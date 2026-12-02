<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { deleteConsole, getConsoles } from '@/api/consoles'
import type { ConsoleDto } from '@/types/api'

// Display only: the form keeps the exact integer. Uses the browser's locale for separators.
const unitsFormat = new Intl.NumberFormat()

const consoles = ref<ConsoleDto[]>([])
const loading = ref(true)
const loadError = ref<string | null>(null)
const actionError = ref<string | null>(null)
const deletingId = ref<number | null>(null)

onMounted(async () => {
  try {
    consoles.value = await getConsoles()
  } catch (e) {
    loadError.value = e instanceof Error ? e.message : 'Unexpected error'
  } finally {
    loading.value = false
  }
})

async function remove(item: ConsoleDto) {
  if (!window.confirm(`Delete ${item.name}? This cannot be undone.`)) return

  actionError.value = null
  deletingId.value = item.id
  try {
    await deleteConsole(item.id)
    consoles.value = consoles.value.filter((c) => c.id !== item.id)
  } catch (e) {
    actionError.value = `Could not delete ${item.name}: ${e instanceof Error ? e.message : 'Unexpected error'}`
  } finally {
    deletingId.value = null
  }
}
</script>

<template>
  <div class="page-header">
    <h1>Consoles</h1>
    <RouterLink to="/consoles/new" class="button">New console</RouterLink>
  </div>

  <p v-if="actionError" role="alert" class="error">{{ actionError }}</p>

  <p v-if="loading">Loading…</p>
  <p v-else-if="loadError" role="alert" class="error">Could not load consoles: {{ loadError }}</p>
  <p v-else-if="consoles.length === 0">No consoles yet.</p>
  <div v-else class="table-scroll">
    <table>
      <thead>
        <tr>
          <th>Name</th>
          <th>Manufacturer</th>
          <th>Released</th>
          <th class="numeric">Units sold</th>
          <th><span class="visually-hidden">Actions</span></th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="item in consoles" :key="item.id">
          <td>{{ item.name }}</td>
          <td>{{ item.manufacturerName }}</td>
          <td>{{ item.releaseYear }}</td>
          <td class="numeric">{{ unitsFormat.format(item.unitsSold) }}</td>
          <td class="actions">
            <RouterLink :to="`/consoles/${item.id}/edit`">Edit</RouterLink>
            <button
              type="button"
              class="link danger"
              :disabled="deletingId === item.id"
              @click="remove(item)"
            >
              Delete
            </button>
          </td>
        </tr>
      </tbody>
    </table>
  </div>
</template>
