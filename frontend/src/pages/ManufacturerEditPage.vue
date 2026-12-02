<script setup lang="ts">
import { ref, watch } from 'vue'
import { RouterLink, useRouter } from 'vue-router'
import { toFormErrors, type FormErrors } from '@/api/http'
import {
  createManufacturer,
  getManufacturer,
  manufacturerFields,
  updateManufacturer,
} from '@/api/manufacturers'
import ManufacturerForm from '@/components/ManufacturerForm.vue'
import type { ManufacturerRequest } from '@/types/api'

// Handles both /manufacturers/new (no id) and /manufacturers/:id/edit.
const props = defineProps<{ id?: number }>()
const router = useRouter()

const initialValues = ref<ManufacturerRequest | null>(null)
const loadError = ref<string | null>(null)
const errors = ref<FormErrors>({ fields: {}, general: null })
const submitting = ref(false)

watch(
  () => props.id,
  async (id, _, onCleanup) => {
    let isCurrent = true
    onCleanup(() => {
      isCurrent = false
    })

    initialValues.value = null
    loadError.value = null
    errors.value = { fields: {}, general: null }

    if (id === undefined) {
      initialValues.value = {
        name: '',
        country: '',
        headquartersCity: '',
        foundedYear: null,
        latitude: null,
        longitude: null,
      }
      return
    }

    try {
      const manufacturer = await getManufacturer(id)
      if (!isCurrent) return

      initialValues.value = {
        name: manufacturer.name,
        country: manufacturer.country,
        headquartersCity: manufacturer.headquartersCity,
        foundedYear: manufacturer.foundedYear,
        latitude: manufacturer.latitude,
        longitude: manufacturer.longitude,
      }
    } catch (e) {
      if (isCurrent) loadError.value = e instanceof Error ? e.message : 'Unexpected error'
    }
  },
  { immediate: true },
)

async function save(values: ManufacturerRequest) {
  submitting.value = true
  errors.value = { fields: {}, general: null }
  try {
    if (props.id === undefined) {
      await createManufacturer(values)
    } else {
      await updateManufacturer(props.id, values)
    }
    await router.push('/manufacturers')
  } catch (e) {
    errors.value = toFormErrors(e, manufacturerFields)
  } finally {
    submitting.value = false
  }
}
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
    <!-- The form copies initialValues once; the key remounts it when the route id changes. -->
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
