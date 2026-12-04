<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { deleteConsole, getConsoles } from '@/api/consoles'
import { toFormErrors } from '@/api/http'
import { getManufacturers } from '@/api/manufacturers'
import SortableHeader from '@/components/SortableHeader.vue'
import { firstQueryValue, useListQuery } from '@/composables/useListQuery'
import { useNotice } from '@/composables/useNotice'
import type { ConsoleDto, ManufacturerDto, SortDirection } from '@/types/api'

// Display only: the form keeps the exact integer. Uses the browser's locale for separators.
const unitsFormat = new Intl.NumberFormat()
const SEARCH_MAX_LENGTH = 100

const {
  items: consoles,
  loading,
  loadError,
  search,
  sort,
  dir,
  hasFilters,
  setQuery,
  toggleSort,
} = useListQuery<ConsoleDto>((query) =>
  getConsoles({
    search: firstQueryValue(query.search),
    sort: firstQueryValue(query.sort),
    dir: firstQueryValue(query.dir) as SortDirection | undefined,
    manufacturerId: firstQueryValue(query.manufacturerId),
  }),
)

// Filter options. A failure doesn't block the list; the filter says it is unavailable.
const manufacturers = ref<ManufacturerDto[]>([])
const manufacturersError = ref<string | null>(null)
onMounted(async () => {
  try {
    manufacturers.value = await getManufacturers()
  } catch (e) {
    manufacturersError.value = toFormErrors(e, []).general
  }
})

const { showNotice, clearNotice } = useNotice()
const actionError = ref<string | null>(null)
const deletingId = ref<number | null>(null)

async function remove(item: ConsoleDto) {
  if (!window.confirm(`Delete ${item.name}? This cannot be undone.`)) return

  actionError.value = null
  clearNotice()
  deletingId.value = item.id
  try {
    await deleteConsole(item.id)
    consoles.value = consoles.value.filter((c) => c.id !== item.id)
    showNotice(`Deleted ${item.name}.`)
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

  <div class="list-filters">
    <div class="field">
      <label for="search">Search by name</label>
      <input id="search" v-model="search" type="search" :maxlength="SEARCH_MAX_LENGTH" />
    </div>
    <div class="field">
      <label for="manufacturerFilter">Manufacturer</label>
      <select
        id="manufacturerFilter"
        :value="$route.query.manufacturerId ?? ''"
        :aria-describedby="manufacturersError ? 'manufacturerFilter-error' : undefined"
        @change="setQuery({ manufacturerId: ($event.target as HTMLSelectElement).value })"
      >
        <option value="">All manufacturers</option>
        <option v-for="m in manufacturers" :key="m.id" :value="String(m.id)">{{ m.name }}</option>
      </select>
      <p v-if="manufacturersError" id="manufacturerFilter-error" class="field-error">
        Filter unavailable: could not load manufacturers ({{ manufacturersError }})
      </p>
    </div>
  </div>

  <p v-if="actionError" role="alert" class="error">{{ actionError }}</p>

  <p v-if="loadError" role="alert" class="error">Could not load consoles: {{ loadError }}</p>
  <p v-else-if="loading && consoles.length === 0">Loading…</p>
  <p v-else-if="consoles.length === 0">
    {{ hasFilters ? 'No consoles match these filters.' : 'No consoles yet.' }}
  </p>
  <div v-else class="table-scroll" :aria-busy="loading">
    <table>
      <thead>
        <tr>
          <SortableHeader column="name" label="Name" :sort :dir @sort="toggleSort" />
          <SortableHeader
            column="manufacturerName"
            label="Manufacturer"
            :sort
            :dir
            @sort="toggleSort"
          />
          <SortableHeader column="releaseYear" label="Released" :sort :dir @sort="toggleSort" />
          <SortableHeader
            column="unitsSold"
            label="Units sold"
            numeric
            :sort
            :dir
            @sort="toggleSort"
          />
          <th><span class="visually-hidden">Actions</span></th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="item in consoles" :key="item.id">
          <td>{{ item.name }}</td>
          <td>
            <!-- Filters this list to the manufacturer, keeping the current search and sort. -->
            <RouterLink
              :to="{ query: { ...$route.query, manufacturerId: String(item.manufacturerId) } }"
            >
              {{ item.manufacturerName }}
            </RouterLink>
          </td>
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
