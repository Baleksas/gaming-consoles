<script setup lang="ts">
import { RouterLink } from 'vue-router'
import {
  createManufacturer,
  getManufacturer,
  manufacturerFields,
  updateManufacturer,
} from '@/api/manufacturers'
import ManufacturerForm from '@/components/ManufacturerForm.vue'
import { useEditPage } from '@/composables/useEditPage'
import type { ManufacturerRequest } from '@/types/api'

const props = defineProps<{ id?: number }>()

const { initialValues, loadError, errors, submitting, save } = useEditPage<ManufacturerRequest>({
  id: () => props.id,
  empty: () => ({
    name: '',
    country: '',
    headquartersCity: '',
    foundedYear: null,
    latitude: null,
    longitude: null,
  }),
  load: async (id) => {
    const manufacturer = await getManufacturer(id)
    return {
      name: manufacturer.name,
      country: manufacturer.country,
      headquartersCity: manufacturer.headquartersCity,
      foundedYear: manufacturer.foundedYear,
      latitude: manufacturer.latitude,
      longitude: manufacturer.longitude,
    }
  },
  create: createManufacturer,
  update: updateManufacturer,
  fields: manufacturerFields,
  listPath: '/manufacturers',
})
</script>

<template>
  <h1>{{ id === undefined ? 'New manufacturer' : 'Edit manufacturer' }}</h1>

  <template v-if="loadError">
    <p role="alert" class="error">Could not load the manufacturer: {{ loadError }}</p>
    <RouterLink to="/manufacturers">Back to manufacturers</RouterLink>
  </template>

  <p v-else-if="!initialValues">Loading…</p>

  <template v-else>
    <p v-if="errors.general" role="alert" class="error">{{ errors.general }}</p>
    <!-- Remount so the form reinitializes when the route ID changes. -->
    <ManufacturerForm
      :key="id ?? 'new'"
      :initial-values="initialValues"
      :field-errors="errors.fields"
      :submitting="submitting"
      :submit-label="id === undefined ? 'Create' : 'Save'"
      @submit="save"
    />
  </template>
</template>
