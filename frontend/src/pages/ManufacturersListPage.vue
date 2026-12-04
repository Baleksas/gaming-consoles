<script setup lang="ts">
import { ref } from 'vue'
import { RouterLink } from 'vue-router'
import { deleteManufacturer, getManufacturers } from '@/api/manufacturers'
import SortableHeader from '@/components/SortableHeader.vue'
import { firstQueryValue, useListQuery } from '@/composables/useListQuery'
import { useNotice } from '@/composables/useNotice'
import type { ManufacturerDto, SortDirection } from '@/types/api'

const SEARCH_MAX_LENGTH = 100

const {
  items: manufacturers,
  loading,
  loadError,
  search,
  sort,
  dir,
  hasFilters,
  toggleSort,
} = useListQuery<ManufacturerDto>((query) =>
  getManufacturers({
    search: firstQueryValue(query.search),
    sort: firstQueryValue(query.sort),
    dir: firstQueryValue(query.dir) as SortDirection | undefined,
  }),
)

const { showNotice, clearNotice } = useNotice()
const actionError = ref<string | null>(null)
const deletingId = ref<number | null>(null)

async function remove(manufacturer: ManufacturerDto) {
  if (!window.confirm(`Delete ${manufacturer.name}? This cannot be undone.`)) return

  actionError.value = null
  clearNotice()
  deletingId.value = manufacturer.id
  try {
    await deleteManufacturer(manufacturer.id)
    manufacturers.value = manufacturers.value.filter((m) => m.id !== manufacturer.id)
    showNotice(`Deleted ${manufacturer.name}.`)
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

  <div class="list-filters">
    <div class="field">
      <label for="search">Search by name, country or city</label>
      <input id="search" v-model="search" type="search" :maxlength="SEARCH_MAX_LENGTH" />
    </div>
  </div>

  <p v-if="actionError" role="alert" class="error">{{ actionError }}</p>

  <p v-if="loadError" role="alert" class="error">Could not load manufacturers: {{ loadError }}</p>
  <p v-else-if="loading && manufacturers.length === 0">Loading…</p>
  <p v-else-if="manufacturers.length === 0">
    {{ hasFilters ? 'No manufacturers match this search.' : 'No manufacturers yet.' }}
  </p>
  <div v-else class="table-scroll" :aria-busy="loading">
    <table>
      <thead>
        <tr>
          <SortableHeader column="name" label="Name" :sort :dir @sort="toggleSort" />
          <SortableHeader column="headquartersCity" label="City" :sort :dir @sort="toggleSort" />
          <SortableHeader column="country" label="Country" :sort :dir @sort="toggleSort" />
          <SortableHeader column="foundedYear" label="Founded" :sort :dir @sort="toggleSort" />
          <th><span class="visually-hidden">Actions</span></th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="manufacturer in manufacturers" :key="manufacturer.id">
          <td>{{ manufacturer.name }}</td>
          <td>{{ manufacturer.headquartersCity }}</td>
          <td>{{ manufacturer.country }}</td>
          <td>{{ manufacturer.foundedYear }}</td>
          <td class="actions">
            <RouterLink :to="`/consoles?manufacturerId=${manufacturer.id}`">Consoles</RouterLink>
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
